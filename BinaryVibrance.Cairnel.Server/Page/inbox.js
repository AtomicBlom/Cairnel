// What waits for whoever looks: what others have answered them, and what there is to decide
import { brief, emptyOf, idOf, waitingOf } from './counting.js';
import { $, ago, html, plural } from './html.js';
import { icon } from './icons.js';
import { bare, notes } from './markdown.js';
import { bugsOf, fromOf, kindOf, moreOfOne, nameOfOne, picOf, placeOf, to, toOne } from './parts.js';
import { answerTo, faceOf, lengthOf, nameOf, next, opening, say, Steady, suggested, takeBack, words } from './talk.js';

const toDecide = new Set(['decide', 'discuss', 'waiting']);
const mostAtOnce = 3, mostTags = 8, mostLetters = 900, mostShown = 50;

/** The questions, the groups and the bug reports that wait for whoever looks. One with an answer that they haven't read is only among those. */
export function waitingFor(game) {
	const all = [...game.questions, ...game.groups, ...game.bugs.filter(bug => !bug.first)], replies = all.filter(one => game.unread(one).length).sort((a, b) => lastOf(game, a).when < lastOf(game, b).when ? 1 : -1);
	return { replies, decide: game.isRun ? all.filter(one => toDecide.has(one.state) && !replies.includes(one)) : [] };
}

const lastOf = (game, bug) => game.unread(bug).at(-1);

// What somebody is at in the inbox of each game, so that it is still so when they come back from a report. Each goes by what idOf says
const seats = new Map();
function seatOf(game) {
	if (!seats.has(game.name)) seats.set(game.name, { about: null, at: null, near: 0, talking: null, ticked: new Map(), said: new Map(), busy: new Set(), isMoved: false, isFocused: false, most: mostShown });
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
const signOf = waiting => waiting.map(one => `${one.number}.${one.version}`).join();

const act = (its, what, label) => html`<button class="btn ${what}" data-do="${what}" data-id="${idOf(its)}">${icon(what)}${label}<kbd>${label[0]}</kbd></button>`;

// What there is to decide about one: what was suggested, or what is known of it if nothing was
function asked(game, its, waiting) {
	const suggestions = waiting.length ? waiting.map(one => suggested(game, its, one, 'other')) : null;
	const isLong = waiting.reduce((n, one) => n + lengthOf(one), 0) > mostLetters;
	const onward = [(isLong || !suggestions) && html`<a class="ac" href="${toOne(game, its)}">Read all of it</a>`, ...waiting.map(one => opening(game, its, one, waiting.length > 1))].filter(Boolean);
	const note = (its.isQuestion ? its.text : its.sorting?.note)?.split(/\n\s*\n/).find(part => part.trim() && !/^\s*#/.test(part)) ?? 'Nobody has written anything about it yet.';
	return html`<div class="bubble">${faceOf(waiting[0] ?? {}, 'tiny')}<div><p class="b">${waiting.length ? `${nameOf(waiting[0])} suggests${waiting.length > 1 ? ` ${waiting.length} things` : ''}:` : its.state === 'closed' ? its.decisions ? 'It has been settled.' : 'It has been closed.' : its.state === 'waiting' ? `${kindOf(its)?.waits ?? 'It was tried, and needs your word.'} Nothing is suggested yet.` : 'To be talked over. Nothing is suggested yet.'}</p><div class="${isLong && 'cut'}">${suggestions ?? notes(note.length > 300 ? brief(note, 300) : note)}</div>${onward.length > 0 && html`<p class="s onward">${onward}</p>`}</div></div>`;
}

function decision(game, seat, its) {
	const id = idOf(its), said = seat.said.get(id), called = its.title ?? its.number;
	if (said) return html`<p class="flat done" id="${id}" data-anchor><span class="st ${said.says === 'talk' ? 'bot' : 'done'}">${words[said.says]}</span><span class="q">${called}: ${next(its, said.says)}</span>${said.id && html`<button class="link ac" data-do="undo" data-id="${id}">Take it back</button>`}</p>`;
	const waiting = waitingOf(its), isAt = seat.at === id, isTicked = seat.ticked.has(id), name = its.title ?? `report ${its.number}`;
	return html`<article class="card dec ${isAt && 'at'} ${isTicked && 'on'}" id="${id}" data-anchor data-do="here" data-id="${id}">
		<label class="tk">${waiting.length > 0 && html`<input type="checkbox" data-change="tick" data-id="${id}" ${isTicked && html`checked`} aria-label="Tick ${name}">`}</label>
		<a class="see ${its.bugs?.length > 1 && 'pile'}" href="${toOne(game, its)}" aria-label="Open ${name}">${picOf(game, its)}</a>
		<div class="what"><h3><a href="${toOne(game, its)}">${nameOfOne(its)}</a></h3><p class="q s">${its.title ? moreOfOne(game, its) : html`${its.number} &middot; ${placeOf(game, its)}`}${its.title ? isTheirs(its) && html` <span class="st you">some from ${isFromPlayers(its) ? 'players' : 'programs'}</span>` : isOurs(its) ? 'from us' : html`<span class="st you">${fromOf(its)}</span>`}</p>${asked(game, its, waiting)}
			${seat.talking === id && html`<form class="say" data-submit="talk" data-id="${id}"><textarea name="text" rows="3" maxlength="20000" required data-kept="talk-${id}" aria-label="What about it?" placeholder="What about it? Triage answers in its thread."></textarea><p class="does"><button class="btn go">Send</button><button class="btn" type="button" data-do="leave">Leave it</button></p></form>`}</div>
		<div class="ways">${waiting.length ? html`${act(its, 'yes', 'Yes')}${act(its, 'no', 'No')}${act(its, 'talk', 'Discuss')}` : html`<a class="btn" href="${toOne(game, its)}">Open it</a>${act(its, 'talk', 'Discuss')}`}</div></article>`;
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
	const { steady } = memory;
	// What somebody writes about stays where they write, even if it waits for somebody else by now
	const replies = waits.replies.filter(one => idOf(one) !== seat.talking);
	if (seat.about && !decide.some(one => isAbout(one, seat.about)) && !seat.said.size) seat.about = null;
	const among = new Set(decide), all = [...game.questions, ...game.groups, ...game.bugs].filter(one => idOf(one) === seat.talking || ((among.has(one) || seat.said.has(idOf(one))) && isAbout(one, seat.about)));
	if (isNew) seat.most = Math.max(seat.most, all.findIndex(one => idOf(one) === seat.at) + 10);
	const rows = all.slice(0, seat.most), left = rows.filter(one => !seat.said.has(idOf(one)));
	// What is answered is what is shown, and not what may have come since
	const shown = new Map(left.map(one => [idOf(one), waitingOf(one)])), there = new Map(all.map(one => [idOf(one), one]));
	for (const one of left) steady.show(one, shown.get(idOf(one)));
	const can = left.filter(one => shown.get(idOf(one)).length), ours = can.filter(one => isOurs(one) && !one.isQuestion).map(idOf);
	const i = left.findIndex(one => idOf(one) === seat.at), idAt = n => left[n] && idOf(left[n]);
	if (i >= 0) seat.near = i;
	// If it went by itself, nothing is picked out until somebody does that, as they may be about to press a key
	else if (isNew || seat.at !== null) seat.at = isNew ? idAt(Math.min(seat.near, left.length - 1)) ?? null : null;
	for (const [id, sign] of seat.ticked) if (sign !== signOf(shown.get(id) ?? [])) seat.ticked.delete(id);
	const isAllTicked = ours.length > 0 && ours.every(id => seat.ticked.has(id)), many = seat.ticked.size;
	const byState = state => [...game.questions, ...emptyOf(game), ...game.bugs.filter(bug => !bug.first)].filter(one => one.state === state).length;
	const filter = (about, name, n) => html`<button class="it ${seat.about === about && 'on'}" data-do="pick" data-about="${about ?? ''}" aria-pressed="${seat.about === about}"><span>${name}</span><span class="q s num">${n}</span></button>`;
	const others = [['talking', 'With triage'], ['new', 'Not looked at yet'], ['untried', 'To be tried'], ['sorted', 'To be fixed'], ['fixing', 'Being fixed'], ['again', 'To be fixed again'], ['later', 'Questions put off']].map(([state, name]) => [state, name, byState(state)]).filter(([, , n]) => n);

	/** Be at the one after some that are done with. */
	const moveOn = done => {
		const from = left.findIndex(one => idOf(one) === seat.at), after = [...left.slice(from + 1), ...left.slice(0, Math.max(0, from))].map(idOf).find(id => !done.includes(id));
		if (done.includes(seat.at)) goTo(after ?? null);
	};
	const goTo = id => Object.assign(seat, { at: id, isMoved: true, isFocused: !!document.activeElement?.closest?.('.dec') });
	const tick = id => seat.ticked.set(id, signOf(shown.get(id)));
	/** Say something to each of some. It looks said at once, and comes back if it couldn't be. */
	const answer = async (ids, says, make) => {
		const asked = ids.filter(id => shown.has(id) && !seat.said.has(id)).map(id => [id, shown.get(id)]).filter(([, waiting]) => waiting.length || says === 'talk');
		if (!asked.length) return;
		for (const [id] of asked) steady.check(there.get(id));
		for (const [id] of asked) seat.said.set(id, { says });
		moveOn(ids);
		seat.talking = null;
		await memory.again();
		let trouble;
		const some = [...asked];
		await Promise.all(Array.from({ length: mostAtOnce }, async () => {
			for (let one; (one = some.shift());) {
				const [id, waiting] = one;
				try { const message = await say(game, there.get(id), make(waiting)); Object.assign(seat.said.get(id) ?? {}, { id: message }); memory.forget(`talk-${id}`); } catch (e) {
					seat.said.delete(id);
					trouble = e;
					// What they wrote about it is still to be seen
					if (says === 'talk') Object.assign(seat, { talking: id, at: id });
				}
			}
		}));
		if (!trouble) return;
		await memory.again();
		throw trouble;
	};
	const does = {
		here: ({ id }) => { seat.at = id; },
		pick: ({ about }) => {
			Object.assign(seat, { about: about || null, most: mostShown });
			const first = decide.find(one => isAbout(one, seat.about));
			seat.at = first ? idOf(first) : null;
			seat.ticked.clear();
		},
		more: () => { seat.most += mostShown; },
		tick: ({ id }) => { if (!seat.ticked.delete(id)) tick(id); seat.at = id; },
		tickAll: () => { if (isAllTicked) seat.ticked.clear(); else ours.forEach(tick); },
		untick: () => seat.ticked.clear(),
		yes: ({ id }) => answer([id], 'yes', waiting => ({ answers: waiting.map(one => answerTo(one, 'yes')) })),
		no: ({ id }) => answer([id], 'no', waiting => ({ answers: waiting.map(one => answerTo(one, 'no')) })),
		// Only the suggestion that it is another way for is answered, and the rest goes on waiting
		other: async ({ id, suggestion, text }) => {
			const waiting = shown.get(id) ?? [], one = waiting.find(one => one.number === +suggestion), make = () => ({ answers: [answerTo(one, 'words', text)] });
			if (!one || seat.busy.has(id)) return;
			if (waiting.length === 1) return answer([id], 'words', make);
			steady.check(there.get(id));
			seat.busy.add(id);
			try { await say(game, there.get(id), make()); } finally { seat.busy.delete(id); }
		},
		talk: ({ id, text }, its) => {
			if (!its?.id || text == null) { goTo(id); seat.talking = id; return; }
			return answer([its.id], 'talk', waiting => ({ text, answers: waiting.map(one => answerTo(one, 'talk')) }));
		},
		leave: () => { seat.talking = null; },
		yesAll: () => answer([...seat.ticked.keys()], 'yes', waiting => ({ answers: waiting.map(one => answerTo(one, 'yes')) })),
		undo: async ({ id }) => { await takeBack(game, there.get(id), seat.said.get(id).id); seat.said.delete(id); goTo(id); },
		readAll: () => Promise.all(replies.map(one => game.haveRead(one))),
	};
	const keys = ({ key, target }) => {
		// A key is for the one that somebody is in, if they go through it with the keyboard
		const id = target.closest?.('.dec')?.dataset.id ?? seat.at, i = left.findIndex(one => idOf(one) === id), k = key.toLowerCase(), by = { arrowdown: 1, j: 1, arrowup: -1, k: -1 }[k];
		if (by) return () => {
			const beyond = i >= 0 && i + by >= left.length && all[rows.length];
			if (beyond) seat.most += mostShown;
			goTo((beyond ? idOf(beyond) : idAt(Math.max(0, Math.min(left.length - 1, i < 0 ? seat.near : i + by)))) ?? null);
		};
		if (k === 'escape' && seat.talking != null) return does.leave;
		if (i < 0) return null;
		seat.at = id;
		if (k === 'd') return () => does.talk({ id });
		if (k === 'enter') return () => toOne(game, left[i]);
		if (!waitingOf(left[i]).length) return null;
		return { y: () => does.yes({ id }), n: () => does.no({ id }), x: () => does.tick({ id }) }[k] ?? null;
	};
	return {
		title: 'Inbox', does, keys,
		ready: () => {
			if (!seat.isMoved) return;
			seat.isMoved = false;
			$(seat.at)?.scrollIntoView({ block: 'nearest' });
			if (seat.talking != null) $(seat.talking)?.querySelector('textarea')?.focus();
			else if (seat.isFocused) $(seat.at)?.querySelector('h3 a')?.focus({ preventScroll: true });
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
					${can.length > 0 && html`<p class="q s">Yes is what triage suggests. No leaves the game as it is.${can.some(one => one.isQuestion) && ' What is to be settled is never ticked along with the rest.'}${can.some(isTheirs) && ' Nothing is changed for what a player sent or a program found until you say yes.'}</p>`}
					${rows.map(one => decision(game, seat, one))}
					${all.length > rows.length && html`<button class="btn" data-do="more">Show ${Math.min(mostShown, all.length - rows.length)} more</button>`}
					${!left.length && html`<div class="flat empty">${icon('inbox')}<p>${game.isRun ? seat.about && decide.length ? html`There is nothing else ${seat.about}. <button class="link ac" data-do="pick" data-about="">Show everything</button>` : replies.length ? 'There is nothing else to decide.' : 'Nothing is waiting for you.' : 'Whoever runs the game decides, so there is nothing for you to decide here.'}</p></div>`}
					${many > 0 && html`<div class="top many"><span class="b">${many} ticked</span>${can.some(one => isTheirs(one) && !seat.ticked.has(idOf(one))) && html`<span class="q s">What a player sent or a program found isn’t ticked along with the rest.</span>`}<span class="does"><button class="btn" data-do="untick">Untick</button><button class="btn main" data-do="yesAll">${many === 1 ? 'Yes to it' : many === 2 ? 'Yes to both' : `Yes to all ${many}`}</button></span></div>`}</section>
			</div></div></div>`,
	};
}
