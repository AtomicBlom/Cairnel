// How a game is played: what its reports say, and each piece, thing and session by itself
import { pinOf } from './bugs.js';
import { brief, called, greatest, middle, notices, shown, time, told, wayOf } from './counting.js';
import { dated, html, plural } from './html.js';
import { people, row, some, to } from './parts.js';

const thingTo = (game, thing) => to(game, 'thing', thing.kind, thing.name);

// Where the value of a field is, if that is somewhere
function placeOf(game, event, field, value) {
	if (field === 'piece') return game.known.pieces.has(value) ? to(game, 'piece', value) : null;
	if (field === 'group') return to(game, 'group', value);
	const { thing } = game.known.holds(event, field) ?? {};
	const its = thing !== undefined && game.known.find(thing, value);
	return its ? thingTo(game, its) : null;
}

const nameOf = (known, report, names) => names.map((value, i) => called(known, report.of, report.by[i], value)).join(', ');

const splitOf = (known, report, row) => row.split.map(([name, n]) => `${called(known, report.of, report.split, name)} ${n}`).join(', ');

function thingRow(game, thing) {
	const n = thing.who.size;
	return row(thingTo(game, thing), html`<i class="mark ${!n && 'none'}"></i>${thing.title}`, n || '', html`${game.known.nameOfKind(thing.kind)} <code>${thing.name}</code>`);
}

const visited = game => ({ tint: game.now.visits, says: 'Players who have been there' });

const markOf = (game, thing) => ({ place: thing.at, floor: game.known.pieces.get(thing.piece).floor, title: thing.title, tip: thing.who?.size ? people(thing.who.size) : 'Nobody has got to it', isMissed: !thing.who?.size, to: `thing/${encodeURIComponent(thing.kind)}/${encodeURIComponent(thing.name)}` });

const gone = { title: 'Not here', made: html`<h2>Nothing is called that</h2><p class="sum">It may be there in another version.</p>` };

function summaryOf({ known, now }, report) {
	if (report.show === 'funnel') return `${plural(now.funnels.get(report.id).length, 'step')} reached`;
	if (report.show === 'missed') return `${now.missed.filter(thing => thing.passed).length} walked past`;
	const [first, ...rest] = now.tables.get(report.id);
	if (!first) return 'Nothing yet';
	return report.show === 'bars' ? `${nameOf(known, report, first.names)}, ${shown(known, report, report.columns[0], first.values[0])}` : `${nameOf(known, report, first.names)}${rest.length ? ` and ${rest.length} more` : ''}`;
}

export function overview(game) {
	const { known, now, sessions } = game;
	const fresh = game.bugs.filter(bug => bug.state === 'new').length, waiting = game.bugs.filter(bug => bug.state === 'waiting' || bug.state === 'untried').length, talk = game.bugs.filter(bug => bug.state === 'discuss').length;
	const unknown = sessions.filter(session => !session.isKnown).length, leftOut = sessions.filter(session => session.isLeftOut).length;
	const look = (text, where, from) => html`<a class="row" href="${where}">${text}<span class="more">${from}</span></a>`;
	const worth = [
		talk && look(`${plural(talk, 'bug report')} to talk over`, to(game, 'bugs', 'discuss'), 'Bug reports'),
		waiting && look(`${plural(waiting, 'bug report')} from players, to confirm or throw away`, to(game, 'bugs', 'waiting'), 'Bug reports'),
		fresh && look(`${plural(fresh, 'bug report')} that ${fresh === 1 ? "hasn't" : "haven't"} been sorted yet`, to(game, 'bugs'), 'Bug reports'),
		...notices(known, now).map(({ text, report, thing, row }) => look(text, (thing && thingTo(game, thing)) ?? (row && placeOf(game, report.of, report.by[0], row.names[0])) ?? to(game, 'report', report.id), report.title)),
	].filter(Boolean);
	return {
		title: 'Overview',
		layer: visited(game),
		made: html`<h2>${people(now.players)}, ${(now.seconds / 3600).toFixed(1)} hours</h2>
			<p class="sum">${plural(now.some.length, 'session')}. The bluer it is on the map, the more players have been there.</p>
			<h3>Worth a look</h3><div class="look">${worth.length ? worth : html`<p class="sum">${now.some.length ? 'Nothing stands out yet.' : 'Nobody has played it yet, or nobody has agreed to that being recorded.'}</p>`}</div>
			<h3>Everything else</h3>
			${known.version.reports.map(report => row(to(game, 'report', report.id), report.title, '', summaryOf(game, report)))}
			${row(to(game, 'sessions'), 'Sessions', '', 'The way that each one went')}
			${!known.version.reports.length && html`<p class="small">${known.name ? html`The version <code>${known.name}</code> has no reports in it.` : 'No version of the game has been uploaded.'} What a version says decides what can be asked here.</p>`}
			${unknown > 0 && html`<p class="small aside">${plural(unknown, 'session')} of a version that nobody has uploaded can't be counted.</p>`}
			${leftOut > 0 && html`<p class="small aside">${plural(leftOut, 'session')} ${leftOut === 1 ? "isn't" : "aren't"} counted, as the version asks for.</p>`}`,
	};
}

export function report(game, [id], { isWhole }) {
	const { known, now } = game, one = known.version.reports.find(report => report.id === id);
	if (!one) return gone;
	const head = html`<h2>${one.title}</h2><p class="sum">${one.note}</p>`;
	if (one.show === 'funnel') {
		const steps = now.funnels.get(id).map(({ title, players, when, things, like }) => {
			const where = things.length === 1 ? thingTo(game, things[0]) : like?.group ? to(game, 'group', like.group) : null;
			return row(where, title, players, when > 0 && `About ${time(when)} into the game`, players / now.players);
		});
		return { title: one.title, layer: visited(game), made: html`${head}<div class="rows">${some([row(null, 'Began to play', now.players, '', 1), ...steps], 14, isWhole)}</div>` };
	}
	if (one.show === 'missed') {
		const passed = now.missed.filter(thing => thing.passed);
		const groups = known.groups.map(group => [group, now.got.filter(thing => thing.group === group)]).filter(([, all]) => all.some(thing => now.visits.has(thing.piece)));
		return {
			title: one.title, layer: { marks: passed.filter(thing => thing.at).map(thing => markOf(game, thing)) },
			made: html`${head}
				<h3>Most players walked past</h3>${passed.length ? some(passed.map(thing => row(thingTo(game, thing), thing.title, thing.passed, `${known.nameOfKind(thing.kind)}, in ${known.nameOfPiece(thing.piece)}`, thing.passed / now.players, 'missed')), 8, isWhole) : html`<p class="sum">Nothing, wherever somebody has been.</p>`}
				${groups.length > 0 && html`<h3>How much of each part somebody has found</h3>${groups.map(([group, all]) => { const n = all.filter(thing => thing.who.size).length; return row(to(game, 'group', group), group, `${Math.round(n / all.length * 100)}%`, `${n} of ${all.length}`, n / all.length); })}`}`,
		};
	}
	const rows = now.tables.get(id), columns = one.columns;
	const isPlaced = one.by[0] === 'piece';
	const layer = isPlaced ? { tint: new Map(rows.map(r => [r.names[0], r.values[0]])), says: columns[0].title } : marksOf(game, one, rows);
	if (!rows.length) return { title: one.title, layer, made: html`${head}<p class="sum">Nothing yet.</p>` };
	const cell = (r, i) => shown(known, one, columns[i], r.values[i]);
	if (one.show === 'bars') {
		const most = greatest(rows.map(r => r.values[0] ?? 0));
		const more = r => [columns.slice(1).map((column, i) => column.count === 'players' ? people(r.values[i + 1]) : `${column.title} ${cell(r, i + 1)}`).join(', '), splitOf(known, one, r)].filter(Boolean).join(': ');
		return { title: one.title, layer, made: html`${head}<div class="rows">${some(rows.map(r => row(placeOf(game, one.of, one.by[0], r.names[0]), nameOf(known, one, r.names), cell(r, 0), more(r), r.values[0] / most)), 10, isWhole)}</div>` };
	}
	const body = rows.map(r => { const where = placeOf(game, one.of, one.by[0], r.names[0]), name = nameOf(known, one, r.names); return html`<tr><td>${where ? html`<a href="${where}">${name}</a>` : name}</td>${columns.map((_, i) => html`<td>${cell(r, i)}</td>`)}</tr>`; });
	return {
		title: one.title, layer,
		made: html`${head}<div class="wide"><table><thead><tr><th>${one.head}</th>${columns.map(column => html`<th>${column.title}</th>`)}</tr></thead><tbody>${body.slice(0, isWhole ? Infinity : 12)}</tbody></table></div>${!isWhole && body.length > 12 && html`<button class="plain" data-all>Show all ${body.length}</button>`}`,
	};
}

// The things that a report's rows are about, where they are
function marksOf(game, report, rows) {
	const { thing: kind } = game.known.holds(report.of, report.by[0]) ?? {};
	const things = kind === undefined ? [] : rows.slice(0, 40).map(r => game.known.find(kind, r.names[0])).filter(thing => thing?.at);
	return things.length ? { marks: things.map((thing, i) => ({ ...markOf(game, thing), isMissed: false, tip: `${report.columns[0].title}: ${shown(game.known, report, report.columns[0], rows[i].values[0])}` })), areMarksNamed: things.length <= 12 } : visited(game);
}

// What the reports say of one row
const factsOf = (game, isIt) => game.known.version.reports.filter(one => one.columns).map(one => [one, game.now.tables.get(one.id).find(r => isIt(one, r.names[0]))]).filter(([, r]) => r);

export function piece(game, [name], { isWhole }) {
	const { known, now } = game, its = known.pieces.get(name);
	if (!its) return gone;
	const here = now.got.filter(thing => thing.piece === name).sort((a, b) => b.who.size - a.who.size);
	const bugs = game.bugs.filter(bug => bug.piece === name && !['fixed', 'closed'].includes(bug.state));
	return {
		title: known.nameOfPiece(name), floor: its.floor, look: [[its.x, its.y], [its.x + its.width, its.y + its.height]],
		layer: { ...visited(game), piece: name, marks: here.filter(thing => thing.at).map(thing => markOf(game, thing)) },
		made: html`<h2>${known.nameOfPiece(name)}</h2><p class="sum">${its.group && html`<a href="${to(game, 'group', its.group)}">${its.group}</a> `}<code>${name}</code></p>
			<h3>What happened here</h3>${row(null, 'Players who have been here', now.visits.get(name) ?? 0)}
			${factsOf(game, (one, value) => one.by[0] === 'piece' && value === name).map(([one, r]) => row(to(game, 'report', one.id), one.title, shown(known, one, one.columns[0], r.values[0]), splitOf(known, one, r)))}
			${bugs.length > 0 && row(to(game, 'bugs'), 'Bug reports that are open', bugs.length)}
			<h3>What there is to find</h3>${here.length ? some(here.map(thing => thingRow(game, thing)), 14, isWhole) : html`<p class="sum">Nothing.</p>`}`,
	};
}

export function thing(game, [kind, name]) {
	const { known, now } = game, its = known.find(kind, name);
	if (!its) return gone;
	const got = now.byKey.get(its.key), n = got?.who.size;
	const { floor } = known.pieces.get(its.piece) ?? {};
	return {
		title: its.title, floor, look: its.at && [its.at], closest: 240, layer: { ...visited(game), spot: its.at, marks: got?.at ? [markOf(game, got)] : [] },
		made: html`<h2>${its.title}</h2><p class="sum">${known.nameOfKind(kind)} <code>${name}</code></p>
			${got && html`<h3>Who got to it</h3>${row(null, n ? 'Players who got to it' : 'Nobody has got to it', n || '', n ? middle([...got.who.values()]) != null && `About ${time(middle([...got.who.values()]))} into the game` : got.passed > 0 && `${people(got.passed)} ${got.passed === 1 ? 'was' : 'were'} in the same place`)}`}
			${factsOf(game, (one, value) => known.holds(one.of, one.by[0])?.thing === kind && known.find(kind, value) === its).map(([one, r]) => html`<h3>${one.title}</h3>${one.columns.map((column, i) => row(to(game, 'report', one.id), column.title, shown(known, one, column, r.values[i])))}`)}
			${(floor || its.group) && html`<h3>Where it is</h3>${floor && row(to(game, 'piece', its.piece), known.nameOfPiece(its.piece), '', known.pieces.get(its.piece).group)}${!floor && row(to(game, 'group', its.group), its.group)}`}`,
	};
}

export function group(game, [name], { isWhole }) {
	const { known, now } = game, pieces = [...known.pieces.values()].filter(piece => piece.group === name), all = now.got.filter(thing => thing.group === name);
	if (!pieces.length && !all.length) return gone;
	const rows = pieces.map(piece => [piece, now.visits.get(piece.name) ?? 0]).sort((a, b) => b[1] - a[1]);
	return {
		title: name, floor: pieces[0]?.floor, look: pieces.filter(piece => piece.floor === pieces[0].floor).flatMap(p => [[p.x, p.y], [p.x + p.width, p.y + p.height]]), layer: visited(game),
		made: html`<h2>${name}</h2><p class="sum">${all.filter(thing => thing.who.size).length} of ${plural(all.length, 'thing')} found by somebody</p>
			${rows.length > 0 && html`<h3>By how many players have been there</h3>${some(rows.map(([piece, n]) => row(to(game, 'piece', piece.name), piece.title || piece.name, n || '–', '', now.players ? n / now.players : 0)), 14, isWhole)}`}
			${!rows.length && html`<h3>What there is to find</h3>${some(all.sort((a, b) => b.who.size - a.who.size).map(one => thingRow(game, one)), 14, isWhole)}`}`,
	};
}

const whose = session => session.isOurs ? 'Us' : `Player ${session.player.slice(0, 4)}`;

export function sessions(game, _, { isWhole }) {
	const all = [...game.now.some].sort((a, b) => b.number - a.number);
	return {
		title: 'Sessions', layer: visited(game),
		made: html`<h2>Sessions</h2><p class="sum">Choose one to see the way that it went.</p><div class="rows">${some(all.map(s => row(to(game, 'session', s.number), whose(s), time(s.seconds), `Session ${s.number}, ${dated(s.last)}${s.stopped ? `, stopped in ${game.known.nameOfPiece(s.stopped)}` : ''}`)), 12, isWhole)}</div>${!all.length && html`<p class="sum">There are none.</p>`}`,
	};
}

export function session(game, [number, at], { isWhole }) {
	const { known } = game, its = game.sessions.find(one => one.number === +number);
	if (!its) return gone;
	const moments = its.events.map(e => [e, told(known, e)]).filter(([, said]) => said);
	const bugs = game.bugs.filter(bug => bug.in === its), bugRow = bug => [bug.bug.time ?? 0, row(to(game, 'bug', bug.number), `Bug report ${bug.number}`, bug.bug.time == null ? '' : time(bug.bug.time), brief(bug.bug.text || 'Nothing written'))];
	// Those that don't say when they were made come first. Whoever comes here for one moment has what was around it
	const list = [...bugs.map(bugRow), ...moments.map(([e, said]) => [e.time, row(to(game, 'session', number, e.time), said.text, time(e.time), [said.more, e.piece && known.nameOfPiece(e.piece)].filter(Boolean).join(', '))])].sort((a, b) => a[0] - b[0]);
	const way = wayOf(known, its), until = at == null ? its.seconds : +at, most = 16;
	const from = at == null ? 0 : Math.max(0, Math.min(list.findLastIndex(([when]) => when <= until) - most / 2, list.length - most));
	const last = way.findLast(step => step.time <= until);
	const traits = Object.entries(its.traits).filter(([, value]) => value !== false).map(([name, value]) => value === true ? name : `${name} ${value}`).join(', ');
	const crosses = moments.filter(([e]) => e.name !== 'reached').map(([e]) => ({ time: e.time, place: known.placeOf(e.piece, e.x, e.y), floor: known.pieces.get(e.piece)?.floor })).filter(cross => cross.place);
	return {
		title: `Session ${number}`, floor: last?.floor ?? way[0]?.floor, seconds: its.seconds, until, way, crosses,
		look: at == null ? way.map(step => [step.x, step.y]) : last && [[last.x, last.y]], closest: 240,
		layer: { pins: bugs.filter(bug => bug.place).map(bug => pinOf(bug)) },
		made: html`<h2>${whose(its)}, ${time(its.seconds)}</h2><p class="sum">Session ${number}, ${dated(its.last)}, version <code>${its.version}</code>${traits && html`<br>${traits}`}</p>
			<h3>What happened</h3>${list.length ? some(list.map(([, made]) => made), most, isWhole, from) : html`<p class="sum">${its.isKnown ? 'Nothing that the version has words for.' : "Nobody has uploaded its version, so what is in it can't be told."}</p>`}
			${its.aside > 0 && html`<p class="small aside">${plural(its.aside, 'line')} of it ${its.aside === 1 ? "doesn't" : "don't"} fit the version, and ${its.aside === 1 ? "isn't" : "aren't"} counted.</p>`}`,
	};
}

/** What is called something like that, to go to. */
export function find(game, wanted) {
	const isLike = (...words) => words.some(word => word?.toLowerCase().includes(wanted));
	const { known, now } = game;
	return [
		...[...known.pieces.values()].filter(p => isLike(p.name, p.title)).slice(0, 4).map(p => row(to(game, 'piece', p.name), p.title || p.name, '', html`${p.group} <code>${p.name}</code>`)),
		...now.got.filter(t => !(known.pieces.has(t.name) && t.piece === t.name) && isLike(t.name, t.title)).slice(0, 7).map(t => thingRow(game, t)),
	];
}
