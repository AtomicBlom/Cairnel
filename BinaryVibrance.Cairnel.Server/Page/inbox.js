// What waits for whoever looks: what others have answered them, and what there is to decide
import { accepted, acceptAll, answer, askRow, carry, checkWritten, choiceOf, doesOf, leftover, lostOf, openOf, showChange, sumOf, takingBack, writtenIn } from './asks.js';
import { asksOf, brief, emptyOf, homeOf, idOf, waitingOf } from './counting.js';
import { $, ago, html, plural } from './html.js';
import { icon } from './icons.js';
import { bare } from './markdown.js';
import { bugsOf, fromOf, isDone, kindOf, moreOfOne, nameOfOne, picOf, placeOf, to, toOne } from './parts.js';
import { faceOf, nameOf, Steady, takeBack, words } from './talk.js';

const toDecide = new Set(['decide', 'discuss', 'waiting']);
const mostAtOnce = 3, mostTags = 8, mostFound = 320, mostShown = 50;

/**
 * The questions, the groups and the bug reports that wait for whoever looks. One with an answer that they haven't read is only among those, and a question
 * that came from one report waits along with that.
 */
export function waitingFor(game) {
	const all = [...game.questions, ...game.groups, ...game.bugs.filter(bug => !bug.first)], replies = all.filter(one => game.unread(one).length).sort((a, b) => lastOf(game, a).when < lastOf(game, b).when ? 1 : -1);
	const homes = new Set(game.questions.filter(one => isToDecide(game, one)).map(homeOf));
	return { replies, decide: game.isRun ? all.filter(one => !game.unread(one).length && (homes.has(one) || (isToDecide(game, one) && !homeOf(one)))) : [] };
}

const isToDecide = (game, its) => toDecide.has(its.state) && !game.unread(its).length;

const lastOf = (game, bug) => game.unread(bug).at(-1);

// What somebody is at in the inbox of each game, so that it is still so when they come back from a report. Each goes by what idOf says
const seats = new Map();
function seatOf(game) {
	if (!seats.has(game.name)) seats.set(game.name, { about: null, at: null, near: 0, ticked: new Map(), said: new Map(), isMoved: false, isFocused: false, most: mostShown });
	return seats.get(game.name);
}

// A group is whatever its reports are. It is ours only if all of them are, and nobody can tell that of those that are gone
const isTheirs = its => bugsOf(its).some(bug => !bug.sender?.isTrusted);
export const isOurs = its => !isTheirs(its) && (!its.numbers || (its.bugs.length > 0 && its.bugs.length === its.numbers.size));
const isFromPlayers = its => bugsOf(its).some(bug => !bug.sender?.isTrusted && !bug.sender?.isProgram), isFound = its => bugsOf(its).some(bug => bug.sender?.isProgram);
const isAbout = (its, about) => !about || (about === 'from us' ? isOurs(its) : about === 'from players' ? isFromPlayers(its) : about === 'from programs' ? isFound(its) : tagsIn(its).includes(about.slice(6)));
const tagsIn = its => [...new Set([...its.tags ?? [], ...bugsOf(its).flatMap(bug => bug.sorting?.tags ?? [])])];

/** How often each of some tags is there, the most usual first. */
const tagsOf = all => [...all.flatMap(tagsIn).reduce((all, tag) => all.set(tag, (all.get(tag) ?? 0) + 1), new Map())].filter(([, n]) => n > 1).sort((a, b) => b[1] - a[1]).slice(0, mostTags);

function replyCard(game, its) {
	const last = lastOf(game, its), n = game.unread(its).length;
	return html`<a class="card rep" href="${toOne(game, its)}"><span class="of">${picOf(game, its)}<span><span class="s b ac fresh">${n > 1 ? `${n} new` : 'New'}, ${ago(last.when)}</span><span class="cl b">${nameOfOne(its)}</span></span></span>
		<span class="bubble ${last.by && 'man'}">${faceOf(last, 'tiny')}<span class="cl long"><span class="b">${nameOf(last)}:</span> ${bare(last.text || last.comments?.[0]?.text) || last.answers?.map(({ says, asked }, i) => `${i ? '; ' : ''}${words[says]}: ${brief(bare(asked), 160)}`)}</span></span>
		<span class="q s">${its.title ? moreOfOne(game, its) : html`${its.number} &middot; ${fromOf(its)}`} &middot; ${plural(its.thread.length, 'message')}</span></a>`;
}

// What somebody ticked, so that it isn't ticked any more once it is something else
const signOf = asks => asks.map(ask => `${ask.id}.${ask.one.version}`).join();

// What is in its card along with it
const topicsIn = its => [its, ...(its.questions ?? []).filter(one => homeOf(one) === its)];

/**
 * What there is to decide about one of them, each by itself. If nothing is suggested, there is still that to say something about.
 * @param written the ids of those that somebody is writing about, which stay until they are done
 */
function asksIn(game, its, written) {
	const topics = topicsIn(its), all = asksOf(its).filter(ask => topics.includes(ask.its) && (!game.unread(ask.its).length || written.has(ask.id)));
	for (const about of topics) {
		const id = `${idOf(about)}/0`, isOpen = openOf(all).some(ask => about === its || ask.its === about);
		if (all.some(ask => ask.id === id) || isDone(about) || !(written.has(id) || (!isOpen && isToDecide(game, about)))) continue;
		all.push({ id, n: (all.at(-1)?.n ?? 0) + 1, its: about, one: null, title: about === its ? null : about.title, how: 'bare', first: [] });
	}
	return all;
}

// What triage found out, in short
function foundOf(its) {
	const note = (its.isQuestion ? its.text : its.numbers ? its.note : its.sorting?.note)?.split(/\n\s*\n/).find(part => part.trim() && !/^\s*#/.test(part));
	return note && html`<p class="found1">${faceOf({}, 'tiny')}<span class="cl">${bare(note).length > mostFound ? brief(bare(note), mostFound) : bare(note)}</span></p>`;
}

function card(game, seat, { its, asks, open, lost, isSaid }) {
	const id = idOf(its), isAlone = asks.length === 1, many = open.filter(ask => ask.one).length, isTicked = seat.ticked.has(id), name = its.title ?? `report ${its.number}`;
	const saidTo = ask => seat.said.get(ask.id), about = [...seat.said.values()].filter(one => one.card === id && one.message), last = about.at(-1)?.ask;
	const undo = ask => ask.id === last?.id && about.filter(one => one.message === about.at(-1).message).length;
	if (isSaid) return html`<p class="flat done" id="${id}" data-anchor><span class="st done">${its.title ?? its.number}</span><span class="q">${sumOf(asks.map(saidTo).filter(Boolean))}</span>${last && html`<button class="link ac" data-do="undo" data-id="${last.id}">${takingBack(undo(last))}</button>`}</p>`;
	return html`<article class="card dec ${isTicked && 'on'}" id="${id}" data-anchor>
		<div class="rhead"><label class="tk">${many > 0 && html`<input type="checkbox" data-change="tick" data-id="${id}" ${isTicked && html`checked`} aria-label="Tick ${name}">`}</label>
			<a class="see ${its.bugs?.length > 1 && 'pile'}" href="${toOne(game, its)}" aria-label="Open ${name}">${picOf(game, its)}</a>
			<div class="what"><h3><a href="${toOne(game, its)}">${nameOfOne(its)}</a></h3><p class="q s">${its.title ? moreOfOne(game, its) : html`${its.number} &middot; ${placeOf(game, its)}`}${its.title ? isTheirs(its) && html` <span class="st you">some from ${isFromPlayers(its) ? 'players' : 'programs'}</span>` : isOurs(its) ? 'from us' : html`<span class="st you">${fromOf(its)}</span>`}</p></div>
			${many > 1 && html`<button class="btn main" data-do="takeAll" data-id="${id}">${icon('yes')}${acceptAll(asks.filter(ask => !saidTo(ask)))}</button>`}</div>
		${foundOf(its)}${its.state === 'waiting' && html`<p class="found1"><span></span><span class="q s">${kindOf(its)?.waits ?? 'It was tried, and needs your word.'}</span></p>`}
		${asks.map(ask => askRow(game, its, ask, { said: saidTo(ask), undo: undo(ask), isAlone, isAt: seat.at === ask.id }))}${leftover(lost)}</article>`;
}

/** @param memory has again, which shows it all once more, and is another each time that somebody comes here */
export function inbox(game, _, memory) {
	const seat = seatOf(game), waits = waitingFor(game), { decide } = waits;
	const isNew = !memory.steady;
	if (isNew) {
		memory.steady = new Steady();
		seat.said.clear();
		seat.ticked.clear();
		seat.isMoved = seat.at != null;
		seat.most = mostShown;
	}
	const { steady } = memory, { replies } = waits;
	if (seat.about && !decide.some(one => isAbout(one, seat.about)) && !seat.said.size) seat.about = null;
	// What somebody answered here stays where it is, and so does what they write about, even if it waits for somebody else by now
	for (const id of writtenIn(game)) { const its = id.endsWith('/0') && game.find(id.slice(0, -2)); if (its) carry(game, memory, asksOf(its)); }
	const among = new Set(decide), written = writtenIn(game), isBusy = ask => seat.said.has(ask.id) || written.has(ask.id);
	const all = [...game.questions, ...game.groups, ...game.bugs].filter(its => !homeOf(its)).map(its => { const asks = asksIn(game, its, written); return { its, asks, lost: written.size ? lostOf(game, memory, topicsIn(its), asks, written) : [] }; })
		.filter(({ its, asks, lost }) => (among.has(its) && isAbout(its, seat.about)) || lost.length || asks.some(isBusy));
	// Triage may have come back with an answer or with something else in the meantime
	for (const [id, { message, ask }] of seat.said) if (message && game.unread(game.find(idOf(ask.its)) ?? ask.its).length) seat.said.delete(id);
	for (const { asks } of all) for (const ask of openOf(asks)) if (seat.said.get(ask.id)?.message) seat.said.delete(ask.id);
	// What was closed by an answer has nothing to decide any more, and can still be taken back
	for (const { card: id, ask } of seat.said.values()) if (!all.some(one => one.asks.some(other => other.id === ask.id))) {
		const its = game.find(id), there = all.find(one => one.its === its);
		if (there) there.asks = [...there.asks.filter(other => other.one || other.id !== `${idOf(ask.its)}/0`), ask].sort((a, b) => a.n - b.n); else if (its) all.push({ its, asks: [ask], lost: [] });
	}
	const order = new Map([...game.questions, ...game.groups, ...game.bugs].map((its, i) => [its, i]));
	all.sort((a, b) => order.get(a.its) - order.get(b.its));
	for (const one of all) { one.open = openOf(one.asks).filter(ask => !seat.said.has(ask.id)); one.isSaid = !one.open.length && one.asks.some(ask => seat.said.has(ask.id)) && !one.lost.length && !one.asks.some(ask => choiceOf(game, ask).mode); }
	if (isNew) seat.most = Math.max(seat.most, all.findIndex(one => one.asks.some(ask => ask.id === seat.at)) + 10);
	const rows = all.slice(0, seat.most), left = rows.flatMap(one => one.open);
	// What is answered is what is shown, and not what may have come since
	const shown = new Map(rows.flatMap(one => one.asks.map(ask => [ask.id, { ...ask, card: one }]))), byCard = new Map(rows.map(one => [idOf(one.its), one]));
	for (const its of [...game.questions, ...game.groups, ...game.bugs]) steady.show(its, waitingOf(its));
	steady.drawn();
	const can = rows.filter(one => one.open.some(ask => ask.one)), ours = can.filter(one => isOurs(one.its) && one.open.every(ask => !ask.its.isQuestion)).map(one => idOf(one.its));
	const canTake = id => byCard.get(id)?.open.filter(ask => ask.one) ?? [];
	const i = left.findIndex(ask => ask.id === seat.at), idAt = n => left[n]?.id;
	if (i >= 0) seat.near = i;
	// If it went by itself, nothing is picked out until somebody does that, as they may be about to press a key. One that comes after what was just answered is still to open
	else if (isNew || (seat.at !== null && shown.get(seat.at)?.how !== 'after')) seat.at = isNew ? idAt(Math.min(seat.near, left.length - 1)) ?? null : null;
	for (const [id, sign] of seat.ticked) if (sign !== signOf(canTake(id))) seat.ticked.delete(id);
	const isAllTicked = ours.length > 0 && ours.every(id => seat.ticked.has(id)), many = seat.ticked.size;
	const byState = state => [...game.questions, ...emptyOf(game), ...game.bugs.filter(bug => !bug.first)].filter(one => one.state === state).length;
	const filter = (about, name, n) => html`<button class="it ${seat.about === about && 'on'}" data-do="pick" data-about="${about ?? ''}" aria-pressed="${seat.about === about}"><span>${name}</span><span class="q s num">${n}</span></button>`;
	const others = [['talking', 'With triage'], ['new', 'Not looked at yet'], ['untried', 'To be tried'], ['sorted', 'To be fixed'], ['fixing', 'Being fixed'], ['again', 'To be fixed again'], ['later', 'Questions put off']].map(([state, name]) => [state, name, byState(state)]).filter(([, , n]) => n);

	const goTo = id => Object.assign(seat, { at: id, isMoved: true, isFocused: !!document.activeElement?.closest?.('.dec') });
	/** Be at the one after some that are done with: one that came after them, if it can be answered now, or else the next. */
	const moveOn = done => {
		if (!done.includes(seat.at)) return;
		const there = shown.get(seat.at)?.card.asks ?? [], yes = there.filter(ask => (seat.said.get(ask.id) ?? ask.one?.answer)?.says === 'yes');
		const opens = there.find(ask => ask.how === 'after' && yes.some(other => done.includes(other.id) && ask.first.includes(other.n)) && ask.first.every(n => yes.some(other => other.n === n)));
		const from = left.findIndex(ask => ask.id === seat.at), after = [...left.slice(from + 1), ...left.slice(0, Math.max(0, from))].map(ask => ask.id).find(id => !done.includes(id));
		goTo(opens?.id ?? after ?? null);
	};
	// Nothing is answered by a key that somebody can't see just now
	const isInSight = id => { const box = $(`ask-${id}`)?.getBoundingClientRect(); return !box || (box.bottom > 90 && box.top < innerHeight); };
	const mark = () => { for (const row of document.querySelectorAll('.qrow')) row.classList.toggle('at', row.dataset.id === seat.at); };
	const tick = id => seat.ticked.set(id, signOf(canTake(id)));
	/** Say something to each of some. It looks said at once, and comes back if it couldn't be. */
	const send = async (asks, of, text) => {
		const some = asks.map(ask => shown.get(ask.id)).filter(ask => ask && !seat.said.has(ask.id));
		if (!some.length) return;
		for (const its of new Set(some.map(ask => ask.its))) steady.check(its);
		const modes = new Map();
		for (const ask of some) {
			const { says, text: way } = of(ask), choice = choiceOf(game, ask);
			seat.said.set(ask.id, { says, text: way ?? text, card: idOf(ask.card.its), ask });
			modes.set(ask.id, choice.mode);
			choice.mode = null;
		}
		// Whatever was pressed, the next is the one after that
		if (!some.some(ask => ask.id === seat.at)) seat.at = some.at(-1).id;
		moveOn(some.map(ask => ask.id));
		await memory.again();
		let trouble;
		const groups = [...Map.groupBy(some, ask => ask.its).values()];
		await Promise.all(Array.from({ length: mostAtOnce }, async () => {
			for (let one; (one = groups.shift());) {
				// Only the last of them can be taken back, and the rest go with it
				try { const ids = await answer(game, memory, one, of, text ? { text } : {}); for (const ask of one) Object.assign(seat.said.get(ask.id) ?? {}, { message: ids.get(idOf(ask.its)) }); } catch (e) {
					trouble = e;
					// Whoever was writing is back at what they wrote, unless they write something else by now
					for (const ask of one) {
						const mode = modes.get(ask.id);
						if (mode) choiceOf(game, ask).mode = mode;
						if (mode && !document.activeElement?.matches?.('textarea')) [seat.at, memory.focus] = [ask.id, `${mode}-${ask.id}`];
						seat.said.delete(ask.id);
					}
				}
			}
		}));
		if (!trouble) return;
		await memory.again();
		throw trouble;
	};
	const take = asks => { checkWritten(game, asks); return send(asks, ask => accepted(game, ask)); };
	// What somebody does something with is what the keys are for from then on
	const at = does => (what, of, ...more) => { const id = what.id ?? of?.id; if (shown.has(id)) seat.at = id; return does(what, of, ...more); };
	const does = {
		...Object.fromEntries(Object.entries(doesOf(game, memory, id => shown.get(id), (ask, what, text) => send([ask], () => what, text))).map(([name, one]) => [name, at(one)])),
		here: ({ id }) => { seat.at = id; },
		pick: ({ about }) => {
			Object.assign(seat, { about: about || null, most: mostShown });
			const first = decide.find(one => isAbout(one, seat.about));
			seat.at = first ? openOf(asksIn(game, first, written))[0]?.id ?? null : null;
			seat.ticked.clear();
		},
		more: () => { seat.most += mostShown; },
		tick: ({ id }) => { if (!seat.ticked.delete(id)) tick(id); seat.at = canTake(id)[0]?.id ?? seat.at; },
		tickAll: () => { if (isAllTicked) seat.ticked.clear(); else ours.forEach(tick); },
		untick: () => seat.ticked.clear(),
		takeAll: ({ id }) => take(canTake(id)),
		takeTicked: () => take([...seat.ticked.keys()].flatMap(canTake)),
		undo: async ({ id }) => {
			const { message, ask } = seat.said.get(id);
			await takeBack(game, ask.its, message);
			for (const [other, one] of seat.said) if (one.message === message) seat.said.delete(other);
			goTo(id);
		},
		readAll: () => Promise.all(replies.map(one => game.haveRead(one))),
	};
	const keys = ({ key, target }) => {
		// A key is for the one that somebody is in, if they go through it with the keyboard
		const row = target.closest?.('.qrow'), within = target.closest?.('.dec'), id = row ? row.dataset.id : within ? byCard.get(within.id)?.open[0]?.id : seat.at, i = left.findIndex(ask => ask.id === id), k = key.toLowerCase(), by = { arrowdown: 1, j: 1, arrowup: -1, k: -1 }[k];
		if (by) return () => {
			const beyond = i >= 0 && i + by >= left.length && all[rows.length]?.open[0];
			if (beyond) seat.most += mostShown;
			goTo((beyond ? beyond.id : idAt(Math.max(0, Math.min(left.length - 1, i < 0 ? seat.near : i + by)))) ?? null);
		};
		if (k === 'escape') return row ? () => does.fold({ id }) : null;
		if (i < 0) return null;
		seat.at = id;
		const ask = left[i], card = idOf(shown.get(id).card.its);
		if (k === 'd') return () => does.discuss({ id });
		if (k === 'enter') return () => toOne(game, shown.get(id).card.its);
		if (!ask.one) return null;
		if (/^[yn]$/.test(k) && !isInSight(id)) return () => goTo(id);
		return { y: () => take([ask]), n: () => { checkWritten(game, [ask]); return send([ask], () => ({ says: 'no' })); }, x: () => does.tick({ id: card }) }[k] ?? null;
	};
	return {
		title: 'Inbox', does, keys, mark,
		/** Somebody is in there now, so that is what the keys are for, even if it goes. What is being pressed mustn't move, so it only looks like it after that. */
		isIn: on => { const id = on.closest('.qrow')?.dataset.id; if (shown.has(id)) { seat.at = id; if (!on.matches(':active')) mark(); } },
		ready: panel => {
			for (const area of panel.querySelectorAll('[data-was]')) showChange(area);
			mark();
			const row = $(`ask-${seat.at}`), on = row?.querySelector('.acts :is(button, a)');
			if (seat.isMoved) row?.scrollIntoView({ block: 'nearest' });
			// It may only have something to press once the one before it was said, and by then somebody may be elsewhere
			if (seat.isFocused && !memory.focus && on && (seat.isMoved || document.activeElement === document.body)) { on.focus({ preventScroll: true }); seat.isFocused = false; }
			seat.isMoved = false;
		},
		made: html`<div class="two">
			<aside class="plane filt" aria-label="Which of them" data-part="filters">
				<p class="h">Waiting for you</p><button class="it" data-go="replies"><span>New replies</span><span class="q s num">${replies.length}</span></button><button class="it" data-go="decide"><span>To decide</span><span class="q s num">${decide.length}</span></button>
				${others.length > 0 && html`<p class="h">Waiting for others</p>${others.map(([state, name, n]) => html`<a class="it q" href="${to(game, ...state === 'later' ? ['settled'] : ['bugs', state])}"><span>${name}</span><span class="s num">${n}</span></a>`)}`}
				${decide.length > 1 && html`<p class="h">Show</p>${filter(null, 'Everything', decide.length)}
					<p class="h">From</p>${filter('from us', 'Us', decide.filter(isOurs).length)}${filter('from players', 'Players', decide.filter(isFromPlayers).length)}${decide.some(isFound) && filter('from programs', 'Programs', decide.filter(isFound).length)}
					${tagsOf(decide).length > 0 && html`<p class="h">About</p>${tagsOf(decide).map(([tag, n]) => filter(`about ${tag}`, tag, n))}`}`}
			</aside>
			<div class="main"><div class="middle">
				<h1 class="h1" data-part="head">Inbox</h1>
				<section data-part="replies" id="replies">${replies.length > 0 && html`<div class="over-list"><h2>New replies</h2>${replies.length > 1 && html`<button class="btn" data-do="readAll">I have read them</button>`}</div><div class="reps">${replies.map(one => replyCard(game, one))}</div>`}</section>
				<section data-part="decide" id="decide"><div class="over-list"><h2>To decide ${seat.about && html`<span class="q">${seat.about}</span>`}</h2>${can.length > 0 && html`<p class="q s keys"><span><kbd>Y</kbd><kbd>N</kbd><kbd>D</kbd>answer, and on to the next</span><span><kbd>X</kbd>tick</span><span><kbd>↑</kbd><kbd>↓</kbd>move</span></p>`}${ours.length > 1 && html`<button class="btn" data-do="tickAll">${isAllTicked ? 'Untick all' : all.length > rows.length ? `Tick these ${ours.length}` : 'Tick all'}</button>`}</div>
					${can.length > 0 && html`<p class="q s">Accept takes what is picked, which is what triage suggests until you pick something else.${can.some(one => one.open.some(ask => ask.its.isQuestion)) && ' What is to be settled for good is never ticked along with the rest.'}${can.some(one => isTheirs(one.its)) && ' Nothing is changed for what a player sent or a program found until you accept something.'}</p>`}
					${rows.map(one => card(game, seat, one))}
					${all.length > rows.length && html`<button class="btn" data-do="more">Show ${Math.min(mostShown, all.length - rows.length)} more</button>`}
					${!left.length && html`<div class="flat empty">${icon('inbox')}<p>${game.isRun ? seat.about && decide.length ? html`There is nothing else ${seat.about}. <button class="link ac" data-do="pick" data-about="">Show everything</button>` : replies.length ? 'There is nothing else to decide.' : 'Nothing is waiting for you.' : 'Whoever runs the game decides, so there is nothing for you to decide here.'}</p></div>`}
					${many > 0 && html`<div class="top many"><span class="b">${many} ticked</span>${can.some(one => isTheirs(one.its) && !seat.ticked.has(idOf(one.its))) && html`<span class="q s">What a player sent or a program found isn’t ticked along with the rest.</span>`}<span class="does"><button class="btn" data-do="untick">Untick</button><button class="btn main" data-do="takeTicked">${many === 1 ? 'Accept it' : many === 2 ? 'Accept both' : `Accept all ${many}`}</button></span></div>`}</section>
			</div></div></div>`,
	};
}
