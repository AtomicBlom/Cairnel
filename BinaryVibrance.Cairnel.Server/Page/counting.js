// Works out what was played. Nothing in here touches the page or asks the server, so that it can be tested by itself

const keyOf = (kind, name) => `${kind}/${name}`;

/** The greatest and the least of however many there are, as Math.max and Math.min only take so many. */
export const greatest = (numbers, from = 0) => numbers.reduce((a, b) => b > a ? b : a, from);
export const least = (numbers, from = 0) => numbers.reduce((a, b) => b < a ? b : a, from);

/** What a version says that there is: its pieces, its things and what its events hold. */
export class Known {
	constructor(name, version, things, maps) {
		this.name = name;
		this.version = { events: {}, traits: {}, kinds: {}, leaveOut: {}, reports: [], ...version };
		this.pieces = new Map();
		this.floors = [];
		for (const { name: map, title, pieces } of maps) {
			const levels = [...new Set(pieces.map(piece => piece.level ?? 0))].sort((a, b) => b - a);
			for (const level of levels) {
				const floor = { key: `${map}/${level}`, title: levels.length > 1 ? `${title}, level ${level}` : title, pieces: [] };
				this.floors.push(floor);
				for (const piece of pieces)
					if ((piece.level ?? 0) === level) {
						const known = { ...piece, floor };
						floor.pieces.push(known);
						this.pieces.set(piece.name, known);
					}
			}
		}
		this.kinds = this.version.kinds;
		const hasKinds = Object.keys(this.kinds).length > 0;
		this.things = things.map(thing => {
			const piece = this.pieces.get(thing.piece);
			const isGoal = !hasKinds || thing.kind in this.kinds;
			return { ...thing, key: keyOf(thing.kind, thing.name), isGoal, at: piece && thing.x != null ? [piece.x + thing.x, piece.y + thing.y] : null };
		});
		this.byKey = new Map(this.things.map(thing => [thing.key, thing]));
		this.byOldKey = new Map(this.things.filter(thing => thing.was).map(thing => [keyOf(thing.kind, thing.was), thing]));
		this.groups = [...new Set([...this.pieces.values(), ...this.things].map(one => one.group).filter(Boolean))];
	}

	/** A thing, by what it is called or was called before. */
	find(kind, name) { return this.byKey.get(keyOf(kind, name)) ?? this.byOldKey.get(keyOf(kind, name)); }

	nameOfPiece(name) { return this.pieces.get(name)?.title || name; }

	nameOfKind(kind) { return this.kinds[kind] ?? kind; }

	/** What a field of an event holds, such as "time" or { thing: "foe" }. */
	holds(event, field) { return this.version.events[event]?.fields?.[field] ?? this.version.traits[field]; }

	/** A place on the map, or null if it isn't on any. */
	placeOf(piece, x, y) {
		const there = this.pieces.get(piece);
		return there && x != null && y != null ? [there.x + x, there.y + y] : null;
	}
}

/**
 * Makes sessions of the lines that the server has. An event is counted if it still means what it meant then, and if what it speaks of
 * is still the same thing.
 */
export function read(text, known) {
	const versions = new Map(), sessions = [], runs = new Map();
	let session, traits, run;

	for (const line of text.split('\n')) {
		if (!line) continue;
		let said;
		// One that can't be read costs nobody the rest
		try { said = JSON.parse(line); } catch { continue; }
		if ('event' in said) add(said);
		else if ('session' in said) begin(said);
		else versions.set(said.version, { isKnown: said.isKnown, lacks: new Set(said.lacks), otherwise: new Set(said.otherwise) });
	}
	return { versions, sessions };

	function begin(said) {
		const version = versions.get(said.version);
		traits = said.traits ?? {};
		run = null;
		session = { number: said.session, id: said.id, player: said.player, version: said.version, isKnown: version.isKnown, lacks: version.lacks, otherwise: version.otherwise, last: new Date(said.last), isOurs: said.isOurs, aside: said.aside, traits, seconds: 0, stopped: null, events: [] };
		session.isLeftOut = Object.entries(known.version.leaveOut).some(([name, value]) => traits[name] === value);
		sessions.push(session);
	}

	function add(said) {
		const { event: name, time } = said;
		session.seconds = Math.max(session.seconds, time);
		if (said.piece) session.stopped = said.piece;
		if (name === 'traits') traits = { ...traits, ...said.traits };
		if (name === 'began') {
			// A game can say how long a run had been going, as what came before may never have been sent
			const before = said.played ?? runs.get(said.run) ?? 0;
			run = { id: said.run, from: before - time };
		}
		const into = run && said.before !== true ? run.from + time : null;
		if (into != null) runs.set(run.id, into);
		if (session.otherwise.has(name)) return;
		const fields = { ...said };
		for (const [field, holds] of name === 'reached' ? [['thing', { thing: said.kind }]] : Object.entries(known.version.events[name]?.fields ?? {})) {
			if (holds?.thing === undefined || said[field] == null) continue;
			const thing = known.find(holds.thing, said[field]);
			if (!thing) continue;
			if (session.lacks.has(thing.key)) return;
			fields[field] = thing.name;
		}
		const player = said.player > 1 ? `${session.player} ${said.player}` : session.player;
		session.events.push({
			name, time, into, session, player, piece: said.piece, x: said.x, y: said.y,
			fields: { group: known.pieces.get(said.piece)?.group, session: session.number, run: run?.id, ...traits, ...fields, player },
		});
	}
}

export const middle = numbers => {
	const sorted = numbers.filter(n => n != null).sort((a, b) => a - b);
	return sorted.length ? (sorted[(sorted.length - 1) >> 1] + sorted[sorted.length >> 1]) / 2 : null;
};

const fits = (value, wanted) => wanted !== null && typeof wanted === 'object'
	? value != null && (wanted.over === undefined || value > wanted.over) && (wanted.under === undefined || value < wanted.under)
	: value === wanted;

// A list is any of them, and the fields of one are all of them
const meets = (event, where) => !where || (Array.isArray(where) ? where.some(one => meets(event, one)) : Object.entries(where).every(([field, wanted]) => fits(event.fields[field], wanted)));

const counted = (events, of) => of === 'events' ? events.length : new Set(events.map(e => e.fields[of.slice(0, -1)])).size;

function measure(column, all) {
	const events = all.filter(e => meets(e, column.where));
	if (column.count) return counted(events, column.count);
	if (column.share) return counted(events, column.share) / counted(all, column.share);
	const how = ['middle', 'mean', 'sum', 'least', 'most'].find(name => column[name]);
	const numbers = events.map(e => e.fields[column[how]]).filter(n => n != null);
	if (!numbers.length) return null;
	const sum = numbers.reduce((a, b) => a + b, 0);
	return how === 'middle' ? middle(numbers) : how === 'sum' ? sum : how === 'mean' ? sum / numbers.length : numbers.reduce((a, b) => how === 'least' ? Math.min(a, b) : Math.max(a, b));
}

function groupsOf(events, by) {
	const found = new Map();
	for (const e of events) {
		const names = by.map(field => e.fields[field] ?? '');
		const key = JSON.stringify(names);
		if (!found.has(key)) found.set(key, { names, events: [] });
		found.get(key).events.push(e);
	}
	return [...found.values()];
}

/** The rows of a report that has columns. */
export function table(report, events) {
	// The last of somebody's is the last that says what is asked
	const says = e => report.by.every(field => e.fields[field] != null && e.fields[field] !== '');
	let asked = events.filter(e => (report.of === '*' || e.name === report.of) && says(e) && meets(e, report.where));
	if (report.last) asked = groupsOf(asked, report.last).map(group => group.events.at(-1));
	const at = title => report.columns.findIndex(column => column.title === title);
	let rows = groupsOf(asked, report.by).map(group => ({
		names: group.names,
		values: report.columns.map(column => measure(column, group.events)),
		split: report.split ? groupsOf(group.events, [report.split]).map(part => [part.names[0], part.events.length]).sort((a, b) => b[1] - a[1]) : [],
	}));
	if (report.only) rows = rows.filter(row => row.values[at(report.only)]);
	if (report.sort) rows.sort((a, b) => b.values[at(report.sort)] - a.values[at(report.sort)]);
	return rows;
}

const isLike = (thing, like) => Object.entries(like).every(([field, wanted]) => thing[field] === wanted);

/** How many players got to each step, those that most got to first. */
export function funnel(report, got) {
	const steps = report.steps.flatMap(({ title, any, each }) => {
		const things = got.filter(thing => isLike(thing, any ?? each));
		return each ? things.map(thing => ({ title: title.replaceAll('{title}', thing.title), things: [thing] })) : [{ title, things, like: any }];
	});
	return steps.map(step => {
		const who = new Map();
		for (const thing of step.things)
			for (const [player, when] of thing.who)
				who.set(player, earliest(who.get(player), when));
		return { ...step, players: who.size, when: middle([...who.values()]) };
	}).filter(step => step.players).sort((a, b) => b.players - a.players || (a.when ?? 0) - (b.when ?? 0));
}

const earliest = (a, b) => a == null ? b : b == null ? a : Math.min(a, b);

/**
 * Everything that can be said of some sessions.
 * @param who "all", "players" or "ours"
 * @param version only those that were played on this one, or null for all
 */
export function count(known, sessions, who = 'all', version = null) {
	const some = sessions.filter(session => session.isKnown && !session.isLeftOut && (who === 'all' || session.isOurs === (who === 'ours')) && (!version || session.version === version));
	const events = some.flatMap(session => session.events);

	const reached = new Map(), visits = new Map();
	for (const e of events) {
		if (e.name === 'reached') {
			const key = keyOf(e.fields.kind, e.fields.thing);
			if (!reached.has(key)) reached.set(key, new Map());
			reached.get(key).set(e.player, earliest(reached.get(key).get(e.player), e.into));
		}
		if (e.piece) {
			if (!visits.has(e.piece)) visits.set(e.piece, new Map());
			const there = visits.get(e.piece);
			if (!there.has(e.player)) there.set(e.player, new Set());
			there.get(e.player).add(e.session);
		}
	}
	// Somebody walked past a thing if it was there when they were
	const passed = thing => [...visits.get(thing.piece)?.values() ?? []].filter(theirs => [...theirs].some(session => !session.lacks.has(thing.key))).length;
	const got = known.things.filter(thing => thing.isGoal).map(thing => ({ ...thing, who: reached.get(thing.key) ?? new Map(), passed: passed(thing) }));
	const reports = known.version.reports;
	return {
		some, events, got,
		byKey: new Map(got.map(thing => [thing.key, thing])),
		// A map that was made up as somebody played has pieces that are on none of these
		visits: new Map([...visits].filter(([piece]) => known.pieces.has(piece)).map(([piece, players]) => [piece, players.size])),
		players: new Set(some.map(session => session.player)).size,
		seconds: some.reduce((sum, session) => sum + session.seconds, 0),
		missed: got.filter(thing => !thing.who.size).sort((a, b) => b.passed - a.passed),
		tables: new Map(reports.filter(report => report.columns).map(report => [report.id, table(report, events)])),
		funnels: new Map(reports.filter(report => report.steps).map(report => [report.id, funnel(report, got)])),
	};
}

/** Seconds as somebody would say them. */
export const time = s => s == null ? '–' : s < 90 ? `${Math.round(s)} s` : s < 5400 ? `${Math.round(s / 60)} min` : `${(s / 3600).toFixed(1)} h`;

/** What a value of a field is called. */
export function called(known, event, field, value) {
	if (field === 'piece') return known.nameOfPiece(value);
	const { thing } = known.holds(event, field) ?? {};
	return thing !== undefined ? known.find(thing, value)?.title ?? value : typeof value === 'boolean' ? (value ? 'yes' : 'no') : `${value}`;
}

/** What the value of a column looks like. */
export function shown(known, report, column, value) {
	if (value == null) return '–';
	if (column.share) return `${Math.round(value * 100)}%`;
	const field = column.middle ?? column.mean ?? column.sum ?? column.least ?? column.most;
	return field && known.holds(report.of, field) === 'time' ? time(value) : Number.isInteger(value) ? `${value}` : value.toFixed(1);
}

/** A title in the middle of a sentence. */
export const brief = (text, most = 60) => (text.length > most ? `${text.slice(0, most - 2).replace(/\s+\S*$/, '')}…` : text).replace(/[.\s]+$/, '');

const fill = (say, words) => say.replace(/\{([^{}]+)\}/g, (all, word) => word in words ? words[word] : all);

/** A sentence for what stands out in each report, as its notice says that it is to be said, and what it is about. */
export function notices(known, now) {
	return known.version.reports.filter(report => report.notice).flatMap(report => {
		const { say, by, of, least, from = {}, kinds } = report.notice;
		if (report.show === 'missed') {
			const top = now.missed.find(thing => (!kinds || kinds.includes(thing.kind)) && thing.passed >= (from.passed ?? 1));
			return top ? [{ report, thing: top, text: fill(say, { passed: top.passed, piece: known.nameOfPiece(top.piece), title: brief(top.title) }) }] : [];
		}
		if (report.show === 'funnel') {
			const steps = now.funnels.get(report.id);
			let worst;
			for (let i = 1; i < steps.length; i++)
				if (steps[i].players < steps[i - 1].players && steps[i - 1].players >= (from.players ?? 1) && (!worst || steps[i].players / steps[i - 1].players < worst.after.players / worst.before.players))
					worst = { before: steps[i - 1], after: steps[i] };
			return worst ? [{ report, text: fill(say, { before: worst.before.title, had: worst.before.players, after: worst.after.title, have: worst.after.players }) }] : [];
		}
		const at = title => report.columns.findIndex(column => column.title === title);
		const value = row => of ? row.values[at(by)] / row.values[at(of)] : row.values[at(by)];
		const [top] = now.tables.get(report.id).filter(row => value(row) != null && Object.entries(from).every(([title, n]) => row.values[at(title)] >= n)).sort((a, b) => least ? value(a) - value(b) : value(b) - value(a));
		// Nothing stands out if even the least is all that there could be
		if (!top || (least && of && value(top) >= 1)) return [];
		const words = Object.fromEntries(report.columns.map((column, i) => [column.title, shown(known, report, column, top.values[i])]));
		return [{ report, row: top, text: fill(say, { ...words, row: brief(called(known, report.of, report.by[0], top.names[0])), split: top.split[0]?.[0] ?? '' }) }];
	});
}

/** What an event says for the list of what happened in a session, or null if it isn't in that. */
export function told(known, e) {
	if (e.name === 'reached') {
		const thing = known.find(e.fields.kind, e.fields.thing);
		return thing?.isGoal && e.into != null ? { text: thing.title, more: known.nameOfKind(thing.kind) } : null;
	}
	const { say } = known.version.events[e.name] ?? {};
	if (!say) return null;
	return { text: fill(say, Object.fromEntries(Object.entries(e.fields).map(([field, value]) => [field, called(known, e.name, field, value)]))), more: '' };
}

/** The way that somebody went, each step as its time and its place on the map. */
export const wayOf = (known, session) => session.events.map(e => [e.time, known.placeOf(e.piece, e.x, e.y), known.pieces.get(e.piece)?.floor]).filter(([, place]) => place).map(([at, [x, y], floor]) => ({ time: at, x, y, floor }));

/** The last time that somebody showed how a bug report was put right, unless it has been said since that it isn't right yet. */
export const fixOf = bug => { const fix = bug.evidence?.findLast(one => one.finding.outcome === 'fixed'), no = bug.objections?.at(-1); return fix && !(no && no.when > fix.when) ? fix : null; };

/** When a bug report was last said to be done with. */
export const doneAt = bug => bug.closed?.when ?? fixOf(bug)?.when ?? (bug.first ? doneAt(bug.first) : bug.came);

// By is whoever it is from, and as is only what a program calls itself. What came with the key of whoever makes the game may be anybody's who has that
const from = ({ at, who, isPerson, isOwners, ...one }) => ({ ...one, when: at, isKeys: isOwners && !isPerson, ...isPerson ? { by: who } : isOwners ? { by: 'Whoever makes the game' } : { as: who } });
export const messagesOf = bug => (bug.thread ?? []).map(from);
export const suggestionsOf = bug => (bug.suggestions ?? []).map(from);

/** All that was said about a bug report, a group or a question and that became of it since it came, the oldest first. */
export const threadOf = bug => [...(bug.evidence ?? []).map((one, i) => ({ ...one, is: 'evidence', number: i + 1 })), ...(bug.objections ?? []).map(one => ({ ...one, is: 'objection' })), ...messagesOf(bug).map(one => ({ ...one, is: 'message' })), ...bug.closed ? [{ ...bug.closed, is: 'closed' }] : []].sort((a, b) => a.when < b.when ? -1 : a.when > b.when ? 1 : 0);

/** What a bug report or a group of them goes by in the page, which is where it is in there too. */
export const idOf = its => its.isPlan ? `plan/${its.name}` : its.numbers ? `group/${its.name}` : `${its.isQuestion ? 'question' : 'bug'}/${its.number}`;
/** Where it is on the server, below the game. */
export const pathOf = its => idOf(its).replace('/', 's/');
/** What it is called when something is said about it. */
export const calledOf = its => its.title ?? `Report ${its.number}`;

/** The suggestions about something that wait for somebody to decide. */
export const waitingOf = bug => suggestionsOf(bug).filter(one => one.isWaiting);

/** What can be said to anything that is to be settled, as some of it has to be seen first. */
const tryIt = 'Try it first';

/** The ways to answer what was suggested: as it says, each other way, or not at all. */
export const waysOf = ({ one }) => [{ says: 'yes', title: one.title, text: one.text, settles: one.settles }, ...(one.others ?? []).map(title => ({ says: 'words', title, text: one.otherSettles?.[title]?.why, settles: one.otherSettles?.[title] })), ...one.settles ? [{ says: 'words', title: tryIt }] : [], { says: 'no', title: 'Leave it as it is' }];

// It is open, something was said to it, it is talked about, it comes after another, or it has to be made again, as something else was said to that one
function howFar(one, all) {
	if (one.isWaiting) return 'open';
	if (one.answer) return one.answer.says === 'talk' ? 'talking' : 'said';
	const first = (one.after ?? []).map(number => all.find(other => other.number === number)).filter(other => other?.isOpen);
	return first.some(other => !other.answer || other.answer.says === 'talk') ? 'after' : first.some(other => other.answer.says !== 'yes' && other.answer.at > one.when) ? 'again' : 'talking';
}

// Each thing that there is to decide about a bug report, a group or a question by itself. A question that nobody has suggested anything about is one too
function asksAbout(its) {
	const all = suggestionsOf(its), some = all.filter(one => its.isQuestion && its.closed ? one.answer && one.answer.says !== 'talk' : one.isOpen), isLater = its.state === 'later';
	if (!some.length && its.isQuestion && !its.closed) return [{ id: `${idOf(its)}/0`, its, one: null, title: its.title, how: its.isHeard === false ? 'talking' : isLater ? 'after' : 'bare' }];
	const asks = some.map(one => { const how = howFar(one, all); return { id: `${idOf(its)}/${one.number}`, its, one, title: one.asks ?? (its.isQuestion ? its.title : null), quote: one.quote, how: isLater && how === 'open' ? 'after' : how }; });
	// It is being tried first, and there is something to say about it meanwhile
	return its.isQuestion && its.state === 'discuss' ? [...asks, { id: `${idOf(its)}/0`, its, one: null, title: its.title, how: 'bare' }] : asks;
}

/**
 * What there is to decide about something, each thing by itself: what was suggested, and the questions that came from it if it is a bug report. Each has a
 * number, and those that come after others have the numbers of those as first.
 */
export function asksOf(its) {
	if (its.first) return [];
	const questions = (its.questions ?? []).filter(one => !one.closed || one.suggestions?.some(other => other.answer));
	let last = 0;
	// The parts of a plan have the numbers that they have there, as long as no two have the same
	const all = [its, ...questions].flatMap(asksAbout).map(ask => ({ ...ask, n: last = Math.max(last + 1, its.isPlan ? ask.its.nth : 0), quote: ask.quote ?? ask.its.quotes?.[its.number] }));
	const isBefore = (one, other) => one.its === other.its ? one.one?.after?.includes(other.one?.number) : one.its.waitsFor?.includes(other.its.isQuestion && other.its.number);
	return all.map(ask => ({ ...ask, first: all.filter(other => isBefore(ask, other)).map(other => other.n) }));
}

/** The same, or nothing if all of it has been answered and something has come of that. */
export const openAsksOf = its => { const all = asksOf(its); return all.some(ask => ask.how !== 'said' || ask.its.isHeard === false) ? all : []; };

/** What a question is asked along with: the plan that it is about a part of, or the only bug report that it came from, or null if it stands by itself. */
export const homeOf = its => { if (its.isQuestion && its.plan) return its.plan; const [bug, ...others] = its.isQuestion ? its.bugs : []; return bug && !others.length && its.reports.length === 1 && !bug.first && !bug.closed ? bug : null; };

const isSpace = letter => /\s/.test(letter);

/**
 * Some text in pieces, of which those that somebody quoted have its number as n. It doesn't matter what spaces and lines are between the words.
 * @param quotes each with its n and its quote
 */
export function quotedIn(text, quotes) {
	const at = [...Array(text.length).keys()].filter(i => !isSpace(text[i])), all = at.map(i => text[i]).join('');
	const found = quotes.map(({ n, quote }) => { const words = (quote ?? '').replace(/\s+/g, ''), from = words ? all.indexOf(words) : -1; return from < 0 ? null : { n, from: at[from], to: at[from + words.length - 1] + 1 }; }).filter(Boolean).sort((a, b) => a.from - b.from);
	const pieces = [];
	let until = 0;
	for (const { n, from, to } of found) {
		// Of two that are about the same words, the first has them
		if (from < until) continue;
		if (from > until) pieces.push({ text: text.slice(until, from) });
		pieces.push({ text: text.slice(from, to), n });
		until = to;
	}
	if (until < text.length) pieces.push({ text: text.slice(until) });
	return pieces;
}

const mostCompared = 4e6;

/** What is different between two texts, word by word, as pieces that stay, go or come. Null if they are too long to compare, or have next to nothing in common. */
export function changesIn(was, now) {
	const a = was.match(/\s+|[^\s]+/g) ?? [], b = now.match(/\s+|[^\s]+/g) ?? [];
	if (a.length * b.length > mostCompared) return null;
	const most = Array.from({ length: a.length + 1 }, () => new Uint16Array(b.length + 1));
	for (let i = a.length - 1; i >= 0; i--) for (let j = b.length - 1; j >= 0; j--) most[i][j] = a[i] === b[j] ? most[i + 1][j + 1] + 1 : Math.max(most[i + 1][j], most[i][j + 1]);
	const all = [], add = (is, text) => { if (all.at(-1)?.is === is) all.at(-1).text += text; else all.push({ is, text }); };
	for (let i = 0, j = 0; i < a.length || j < b.length;) {
		if (i < a.length && a[i] === b[j]) { add('stays', a[i++]); j++; }
		else if (j >= b.length || (i < a.length && most[i + 1][j] >= most[i][j + 1])) add('goes', a[i++]);
		else add('comes', b[j++]);
	}
	// A word or two that stayed between two changes only make it harder to read
	const made = [], last = all.length - 1;
	let [gone, come] = ['', ''];
	const flush = () => { if (gone) made.push({ is: 'goes', text: gone }); if (come) made.push({ is: 'comes', text: come }); gone = come = ''; };
	all.forEach(({ is, text }, i) => {
		if (is === 'goes') gone += text; else if (is === 'comes') come += text;
		else if (i > 0 && i < last && text.trim().split(/\s+/).length < 4) { gone += text; come += text; }
		else { flush(); made.push({ is, text }); }
	});
	flush();
	const stays = made.filter(one => one.is === 'stays').reduce((n, one) => n + one.text.trim().length, 0);
	return stays * 4 < Math.min(was.trim().length, now.trim().length) ? null : made;
}

/**
 * What others have said about a bug report or a group since somebody last read it, of whom it knows what they are called and whether they run the game. Whoever
 * doesn't run it only hears of what they have said something about themselves.
 */
export function unreadOf(bug, until, { name, isRun }) {
	const all = messagesOf(bug);
	return isRun || all.some(one => one.by === name) ? all.filter(one => one.by !== name && !(isRun && one.isKeys) && !(until && one.when <= until)) : [];
}

// The name of a file is no title
const titled = name => { const words = name.includes(' ') ? name : name.replaceAll('-', ' '); return words.charAt(0).toUpperCase() + words.slice(1); };

/** The first word of how far a group is. */
export const wordOf = state => /^\s*([a-z]+)/i.exec(state ?? '')?.[1].toLowerCase();

// The lines that stand together with how far a group is. Further down, somebody may have begun a sentence with the same word
const headOf = text => text.split(/\n[ \t]*\n|\n(?=#)/).find(part => /^State:/im.test(part)) ?? '';
const pieceLine = /^(Parts|After|Needs|Alone):.*$/gim;

const numbered = ({ bugs, questions, decisions }) => [...bugs.map(its => ({ is: 'bug', its })), ...questions.map(its => ({ is: 'question', its })), ...decisions.map(its => ({ is: 'decision', its }))];

/**
 * The bug reports, questions and decisions whose number begins like that, the newest first and the one that it is before all others. Nobody has to know
 * which of those it is, as they are counted together.
 * @param text what somebody typed, which may be a suggestion, as in 1001/2
 */
export function byNumber(game, text) {
	const wanted = /^\s*#?(\d+)(\/\d*)?\s*$/.exec(text)?.[1];
	return wanted ? numbered(game).filter(({ its }) => `${its.number}`.startsWith(wanted)).sort((a, b) => (`${b.its.number}` === wanted) - (`${a.its.number}` === wanted) || b.its.number - a.its.number) : [];
}

/** Where something is that an address looks for among the wrong ones, or only by its number: the way there, or null if it is right as it is. */
export function elsewhere(game, view, [number]) {
	const its = /^\d+$/.test(view) ? view : ['bug', 'question', 'decision'].includes(view) ? number : null;
	const all = its ? numbered(game).filter(one => `${one.its.number}` === its) : [];
	return !all.length || all.some(one => one.is === view) ? null : [all[0].is, its];
}

/** The text of a group once it is as far as something else. */
export const stateBecomes = (text, state) => text.replace(/^State:[^\r\n]*/im, `State: ${state}`);

/** Whether a piece of work is in, so that what comes after it can begin. One that isn't there any more was done with long ago. */
export const isIn = group => !group || !!group.closed || group.word === 'fixed';

/**
 * What the page looks for in the groups: what each is called, how far it is, which bug reports are in it, and which parts of plans it builds. What else its
 * text says is its note. One that waits for somebody is no further than that, whatever its text says.
 * @param pieces what the server says of each that isn't closed, as a piece of work, which it gets as its piece
 */
export const readGroups = (groups, pieces = []) => groups.map(({ text, ...its }) => {
	const all = text.replace(/\r\n?/g, '\n'), lineOf = name => new RegExp(`^${name}:(.*)$`, 'im').exec(all)?.[1] ?? '', word = wordOf(lineOf('State'));
	const state = its.closed ? 'closed' : waitingOf(its).length ? 'decide' : its.isHeard === false ? 'talking' : { taken: 'fixing', fixed: 'fixed' }[word] ?? 'sorted';
	const head = headOf(all), note = [/^#\s.*\n?/m, /^State:.*\n?/im, /^Reports:.*\n?/im].reduce((left, line) => left.replace(line, ''), all.replace(head, () => head.replace(pieceLine, '').replace(/\n{2,}/g, '\n'))).trim();
	const parts = (/^Parts:(.*)$/im.exec(head)?.[1] ?? '').split(/[,\s]+/).filter(Boolean);
	return { ...its, text, parts, piece: pieces.find(one => one.name === its.name) ?? null, word, state, note, title: titled(/^#[ \t]+(\S.*)$/m.exec(all)?.[1].trim() || its.name), numbers: new Set((lineOf('Reports').match(/\d+/g) ?? []).map(Number)), bugs: [] };
});

/** A note, a part for each heading in it. A heading with nothing below it is left out, as somebody may still fill that in. */
export function partsOf(note) {
	const parts = [{ title: '', level: 0, lines: [] }];
	let isCode = false;
	for (const line of note.split('\n')) {
		if (/^\s*```/.test(line)) isCode = !isCode;
		const [, marks, title] = !isCode && /^(#{1,6})\s+(\S.*)$/.exec(line.trimEnd()) || [];
		if (marks) parts.push({ title, level: marks.length, lines: [] }); else parts.at(-1).lines.push(line);
	}
	// What is below a heading goes on until the next that isn't deeper. So it is gone through from the end, with the levels in mind that have had something
	const made = [], isFull = Array(7).fill(false);
	for (const { title, level, lines } of parts.reverse()) {
		const text = lines.join('\n').trim(), isIt = !!text || (level > 0 && isFull.includes(true, level + 1));
		isFull.fill(false, level + 1);
		isFull[level] ||= isIt;
		if (isIt) made.push({ title, level, text });
	}
	return made.reverse();
}

/** Whether a part of what is written about a group only says again what its bug reports say, which are shown beside it. */
export function isRepeated({ bugs }, { title, text }) {
	const items = title ? text.split(/\n(?=[-*+] )/) : [], bare = said => said.replace(/[^\p{L}\p{N}]/gu, '');
	return items.length > 0 && items.every(item => { const its = bugs.find(one => one.number === +/^[-*+]\s+\**(\d+)/.exec(item)?.[1]), said = its && bare(its.bug.text || its.bug.marks?.[0]?.text || ''); return said && bare(item).includes(said.slice(0, 60)); });
}

/**
 * How far each bug report is, and which are fixed together, as whoever sorted them wrote it in the groups. One that is the same as another has that one as
 * first, and is as far as it is. Every other has those that are the same as it, as same. Each group gets those that are in it, as its bugs.
 * @param groups from readGroups
 * @param questions from readQuestions, each of which gets the bug reports that it came from, as its bugs
 */
export function sorted(bugs, groups, questions = []) {
	const all = bugs.map(bug => {
		const isIn = groups.filter(group => group.numbers.has(bug.number)), its = isIn.filter(group => !group.closed);
		const asked = questions.filter(question => question.reports?.includes(bug.number));
		// While its group waits for somebody or for a program, so does it. One that a question came from waits for that, whoever sent it
		const state = bug.closed ? 'closed' : waitingOf(bug).length ? 'decide' : bug.isHeard === false ? 'talking' : asked.some(question => !question.closed) ? 'asked' : bug.sorting?.isToDiscuss ? 'discuss' : !bug.isVouchedFor ? (bug.evidence?.length || bug.sender?.isProgram ? 'waiting' : 'untried') : its.some(group => group.state === 'decide') ? 'along' : its.some(group => group.state === 'talking') ? 'talking' : its.some(group => group.word === 'taken') ? 'fixing' : bug.objections?.length && !fixOf(bug) ? 'again' : !its.length ? 'new' : its.every(group => group.word === 'fixed') ? 'fixed' : 'sorted';
		return { ...bug, state, groups: isIn, questions: asked, first: null, same: [] };
	}).sort((a, b) => b.number - a.number);
	const byNumber = new Map(all.map(bug => [bug.number, bug]));
	for (const bug of all) {
		const first = byNumber.get(bug.sameAs);
		if (!first) continue;
		Object.assign(bug, { first, groups: first.groups, state: bug.closed ? 'closed' : first.state });
		first.same.push(bug);
	}
	for (const group of groups) group.bugs = [...group.numbers].map(number => byNumber.get(number)).filter(Boolean);
	for (const question of questions) question.bugs = (question.reports ?? []).map(number => byNumber.get(number)).filter(Boolean);
	return all;
}

/**
 * How far each question is. One that has to wait for another or for a day is later, whatever was suggested, unless somebody has just said something about
 * it. Those that the most wait for come first.
 * @param today as it is written in an until
 * @param isThere whether a piece of work is in, by its name
 */
export function readQuestions(questions, today, isThere = () => true) {
	const open = new Set(questions.filter(one => !one.closed).map(one => one.number));
	const all = questions.map(its => {
		const waitsFor = (its.after ?? []).filter(number => open.has(number));
		const toBuild = (its.pieces ?? []).filter(name => !isThere(name));
		const isPutOff = waitsFor.length > 0 || toBuild.length > 0 || its.until > today, state = its.closed ? 'closed' : !isPutOff && waitingOf(its).length ? 'decide' : its.isHeard === false ? 'talking' : isPutOff ? 'later' : 'discuss';
		return { ...its, isQuestion: true, state, waitsFor, toBuild, holds: questions.filter(one => !one.closed && one.after?.includes(its.number)).map(one => one.number), bugs: [] };
	});
	return all.sort((a, b) => b.holds.length - a.holds.length || (b.reports?.length ?? 0) - (a.reports?.length ?? 0) || a.number - b.number);
}

// The pages that a question is about: those that what was suggested would change, and those that whoever asked it named
const pagesOf = its => [...new Set([...(its.suggestions ?? []).filter(one => one.isOpen || its.closed).flatMap(one => [one.settles, ...Object.values(one.otherSettles ?? {})]).flatMap(one => one?.pages.map(page => page.name) ?? []), ...its.pages ?? []])];

/**
 * The plans, each with the open questions that are about a part of it, in the order of those parts. Each of those questions gets its plan, and which part it
 * is about, counted from 1.
 * @param questions from readQuestions
 */
export function readPlans(plans, questions) {
	const all = plans.map(plan => ({ ...plan, isPlan: true, state: plan.closed ? 'closed' : 'open', questions: [], bugs: [] }));
	for (const question of questions) {
		for (const name of pagesOf(question)) {
			const plan = all.find(one => !one.closed && one.parts.some(part => part.name === name));
			if (!plan) continue;
			Object.assign(question, { plan, nth: plan.parts.findIndex(part => part.name === name) + 1 });
			if (!question.closed) plan.questions.push(question);
			break;
		}
	}
	for (const plan of all) plan.questions.sort((a, b) => a.nth - b.nth || a.number - b.number);
	return all;
}

const longest = 4 * 3600e3;
/** Whether nothing was heard for some hours of whoever builds something, who may have stopped halfway. */
export const isQuiet = ({ heard }, now) => now - new Date(heard) > longest;

/** What can be begun, in the order that the server hands it out in, and what waits for something, with what the most others wait for first. */
export function nextUp(groups) {
	// A time comes after none at all, and an earlier one before a later
	const all = groups.filter(one => one.piece && one.word === 'ready' && !one.piece.built).sort((a, b) => b.piece.holds - a.piece.holds || (a.piece.state < b.piece.state ? -1 : a.piece.state > b.piece.state ? 1 : 0));
	const isUrgent = one => one.piece.state.toLowerCase() === 'ready now';
	return { next: [...all.filter(isUrgent), ...all.filter(one => !isUrgent(one))].filter(one => !one.piece.waits), waits: all.filter(one => one.piece.waits) };
}

/** The lines of the log that have to do with a plan, a computer or a piece of work, or all of them. */
export function linesOf(log, { by, what } = {}) {
	return !by ? log : log.filter(line => by === 'plan' ? line.plans?.includes(what) : by === 'on' ? line.computer?.toLowerCase() === what.toLowerCase() : line.piece === what);
}

/** How many of the parts of a plan are agreed, and how many are in the game. A change to one that was agreed leaves it agreed until there is a yes to that. */
export const sumOfPlan = ({ parts }) => ({ all: parts.length, agreed: parts.filter(part => part.page?.parts.length).length, built: parts.filter(part => part.step === 'built').length });

/** What is different about a page, as the places where it is, each with the sentence before it and the one after. */
export function placesOf(parts) {
	const isOther = part => part && part.is !== 'stays', near = parts.filter((part, i) => isOther(part) || isOther(parts[i - 1]) || isOther(parts[i + 1]) ), kept = new Set(near), places = [];
	parts.forEach((part, i) => {
		if (!kept.has(part)) return;
		if (!kept.has(parts[i - 1])) places.push([]);
		// An empty one stands for more than is known here
		if (part.text) places.at(-1).push(part); else if (places.at(-1).length && i < parts.length - 1) places.push([]);
	});
	return places.filter(place => place.length);
}

/** The decisions that took away something that one of them had decided. */
export const overturnedBy = (decisions, number) => decisions.filter(one => one.overturns?.includes(number)).map(one => one.number);

/** The decisions that aren't in the game yet and that haven't been overturned whole, the oldest first. */
export function toBuild({ pages, plans = [], decisions }) {
	const stands = new Set([...pages, ...plans.flatMap(plan => plan.parts.map(part => part.page)).filter(Boolean)].flatMap(page => page.parts.map(part => part.decision)));
	return decisions.filter(one => !one.built && !one.isSlip && (stands.has(one.number) || !overturnedBy(decisions, one.number).length));
}

/** What a page says, as its parts say it. */
export const textOfParts = parts => parts.filter(part => part.is !== 'goes').map(part => part.text).join('').trim();

/** The groups that none of the bug reports are in any more, which are only found by themselves. */
export const emptyOf = ({ groups }) => groups.filter(group => !group.bugs.length);

/** Whether all of some words are in a text. */
export const isAll = (text, words) => { const all = text.toLowerCase(); return words.toLowerCase().split(/\s+/).every(word => all.includes(word)); };

/** Whether a bug report has to do with all of some words, whoever used them: whoever sent it, or whoever sorted it. */
export function isAbout(known, bug, words) {
	const all = [bug.number, bug.bug.text, ...(bug.bug.marks ?? []).map(mark => mark.text), bug.piece, bug.piece && known.nameOfPiece(bug.piece), bug.sorting?.note, ...bug.sorting?.tags ?? [], ...[...bug.suggestions ?? [], ...bug.thread ?? []].map(one => one.text), ...Object.values(bug.bug.about ?? {}), ...bug.groups.flatMap(group => [group.name, group.title])].join('\n');
	return isAll(all, words);
}

/** Where a bug report was made. A game that doesn't say may still have sent the name of a piece along. */
export function whereOf(known, bug) {
	if (bug.piece != null) return { piece: bug.piece, place: known.placeOf(bug.piece, bug.x, bug.y) };
	for (const line of Object.values(bug.about ?? {}).flatMap(text => text.split('\n'))) {
		const word = line.replace(/^[^:]*:\s*/, '').split(/\s/, 1)[0];
		if (known.pieces.has(word)) return { piece: word, place: null };
	}
	return { piece: null, place: null };
}
