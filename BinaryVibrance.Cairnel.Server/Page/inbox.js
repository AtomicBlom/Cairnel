// What waits for whoever looks: what others have answered them, and what there is to decide
import { brief, waitingOf } from './counting.js';
import { ago, html, plural } from './html.js';
import { icon } from './icons.js';
import { bare, notes } from './markdown.js';
import { fromOf, pictureOf, placeOf, textOf, to } from './parts.js';
import { answerTo, faceOf, nameOf, next, opening, say, Steady, suggested, takeBack, words } from './talk.js';

const toDecide = new Set(['decide', 'discuss', 'waiting']);
const mostAtOnce = 3, mostTags = 8, mostLetters = 900, mostShown = 50;

/** The bug reports that wait for whoever looks. One with an answer that they haven't read is only among those. */
export function waitingFor(game) {
	const all = game.bugs.filter(bug => !bug.first), replies = all.filter(bug => game.unread(bug).length).sort((a, b) => lastOf(game, a).when < lastOf(game, b).when ? 1 : -1);
	return { replies, decide: game.isRun ? all.filter(bug => toDecide.has(bug.state) && !replies.includes(bug)) : [] };
}

const lastOf = (game, bug) => game.unread(bug).at(-1);

// What somebody is at in the inbox of each game, so that it is still so when they come back from a report
const seats = new Map();
function seatOf(game) {
	if (!seats.has(game.name)) seats.set(game.name, { about: null, at: null, near: 0, talking: null, ticked: new Map(), said: new Map(), busy: new Set(), isMoved: false, isFocused: false, most: mostShown });
	return seats.get(game.name);
}

const isOurs = bug => !!bug.sender?.isTrusted, isFound = bug => !!bug.sender?.isProgram;
const isAbout = (bug, about) => !about || (about === 'from us' ? isOurs(bug) : about === 'from programs' ? isFound(bug) : about === 'from players' ? !isOurs(bug) && !isFound(bug) : bug.sorting?.tags.includes(about.slice(6)));

/** How often each of some tags is there, the most usual first. */
const tagsOf = bugs => [...bugs.flatMap(bug => bug.sorting?.tags ?? []).reduce((all, tag) => all.set(tag, (all.get(tag) ?? 0) + 1), new Map())].filter(([, n]) => n > 1).sort((a, b) => b[1] - a[1]).slice(0, mostTags);

const picture = (game, bug) => { const at = pictureOf(game, bug); return at ? html`<img class="pic" src="${at}" alt="" loading="lazy">` : html`<span class="pic"></span>`; };

function replyCard(game, bug) {
	const last = lastOf(game, bug), n = game.unread(bug).length;
	return html`<a class="card rep" href="${to(game, 'bug', bug.number)}"><span class="of">${picture(game, bug)}<span><span class="s b ac fresh">${n > 1 ? `${n} new` : 'New'}, ${ago(last.when)}</span><span class="cl b">${textOf(bug)}</span></span></span>
		<span class="bubble ${last.by && 'man'}">${faceOf(last, 'tiny')}<span class="cl long"><span class="b">${nameOf(last)}:</span> ${bare(last.text || last.comments?.[0]?.text) || last.answers?.map(({ says, asked }, i) => `${i ? '; ' : ''}${words[says]}: ${brief(bare(asked), 160)}`)}</span></span>
		<span class="q s">${bug.number} &middot; ${fromOf(bug)} &middot; ${plural(bug.thread.length, 'message')}</span></a>`;
}

// What somebody ticked, so that it isn't ticked any more once it is something else
const signOf = waiting => waiting.map(one => `${one.number}.${one.version}`).join();

const act = (bug, what, label) => html`<button class="btn ${what}" data-do="${what}" data-number="${bug.number}">${icon(what)}${label}<kbd>${label[0]}</kbd></button>`;

// What there is to decide about one: what was suggested, or what is known of it if nothing was
function asked(game, bug, waiting) {
	const suggestions = waiting.length ? waiting.map(one => suggested(bug, one, 'other')) : null;
	const isLong = waiting.reduce((n, one) => n + one.text.length, 0) > mostLetters;
	const onward = [(isLong || !suggestions) && html`<a class="ac" href="${to(game, 'bug', bug.number)}">Read all of it</a>`, ...waiting.map(one => opening(game, bug, one, waiting.length > 1))].filter(Boolean);
	const note = bug.sorting?.note?.split(/\n\s*\n/).find(part => part.trim() && !/^\s*#/.test(part)) ?? 'Nobody has written anything about it yet.';
	return html`<div class="bubble">${faceOf(waiting[0] ?? {}, 'tiny')}<div><p class="b">${waiting.length ? `${nameOf(waiting[0])} suggests${waiting.length > 1 ? ` ${waiting.length} things` : ''}:` : bug.state === 'waiting' ? `${isFound(bug) ? 'A program found it' : 'It was tried'}, and needs your word. Nothing is suggested yet.` : 'To be talked over. Nothing is suggested yet.'}</p><div class="${isLong && 'cut'}">${suggestions ?? notes(note.length > 300 ? brief(note, 300) : note)}</div>${onward.length > 0 && html`<p class="s onward">${onward}</p>`}</div></div>`;
}

function decision(game, seat, bug) {
	const said = seat.said.get(bug.number), { number } = bug;
	if (said) return html`<p class="flat done" id="r${number}" data-anchor><span class="st ${said.says === 'talk' ? 'bot' : 'done'}">${words[said.says]}</span><span class="q">${number}: ${next(bug, said.says)}</span>${said.id && html`<button class="link ac" data-do="undo" data-number="${number}">Take it back</button>`}</p>`;
	const waiting = waitingOf(bug), isAt = seat.at === number, isTicked = seat.ticked.has(number);
	return html`<article class="card dec ${isAt && 'at'} ${isTicked && 'on'}" id="r${number}" data-anchor data-do="here" data-number="${number}">
		<label class="tk">${waiting.length > 0 && html`<input type="checkbox" data-change="tick" data-number="${number}" ${isTicked && html`checked`} aria-label="Tick report ${number}">`}</label>
		<a class="see" href="${to(game, 'bug', number)}" aria-label="Report ${number}">${picture(game, bug)}</a>
		<div class="what"><h3><a href="${to(game, 'bug', number)}">${textOf(bug)}</a></h3><p class="q s">${number} &middot; ${placeOf(game, bug)}${isOurs(bug) ? 'from us' : html`<span class="st you">${fromOf(bug)}</span>`}</p>${asked(game, bug, waiting)}
			${seat.talking === number && html`<form class="say" data-submit="talk" data-number="${number}"><textarea name="text" rows="3" maxlength="20000" required data-kept="talk-${number}" aria-label="What about it?" placeholder="What about it? Triage answers in its thread."></textarea><p class="does"><button class="btn go">Send</button><button class="btn" type="button" data-do="leave">Leave it</button></p></form>`}</div>
		<div class="ways">${waiting.length ? html`${act(bug, 'yes', 'Yes')}${act(bug, 'no', 'No')}${act(bug, 'talk', 'Discuss')}` : html`<a class="btn" href="${to(game, 'bug', number)}">Open it</a>${act(bug, 'talk', 'Discuss')}`}</div></article>`;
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
	const replies = waits.replies.filter(bug => bug.number !== seat.talking);
	if (seat.about && !decide.some(bug => isAbout(bug, seat.about)) && !seat.said.size) seat.about = null;
	const among = new Set(decide), all = game.bugs.filter(bug => bug.number === seat.talking || ((among.has(bug) || seat.said.has(bug.number)) && isAbout(bug, seat.about)));
	if (isNew) seat.most = Math.max(seat.most, all.findIndex(bug => bug.number === seat.at) + 10);
	const rows = all.slice(0, seat.most), left = rows.filter(bug => !seat.said.has(bug.number));
	// What is answered is what is shown, and not what may have come since
	const shown = new Map(left.map(bug => [bug.number, waitingOf(bug)]));
	for (const [number, waiting] of shown) steady.show(number, waiting);
	const can = left.filter(bug => shown.get(bug.number).length), ours = can.filter(isOurs).map(bug => bug.number);
	const i = left.findIndex(bug => bug.number === seat.at);
	if (i >= 0) seat.near = i;
	// If it went by itself, nothing is picked out until somebody does that, as they may be about to press a key
	else if (isNew || seat.at !== null) seat.at = isNew ? left[Math.min(seat.near, left.length - 1)]?.number ?? null : null;
	for (const [number, sign] of seat.ticked) if (sign !== signOf(shown.get(number) ?? [])) seat.ticked.delete(number);
	const isAllTicked = ours.length > 0 && ours.every(number => seat.ticked.has(number)), many = seat.ticked.size;
	const byState = state => game.bugs.filter(bug => !bug.first && bug.state === state).length;
	const filter = (about, name, n) => html`<button class="it ${seat.about === about && 'on'}" data-do="pick" data-about="${about ?? ''}" aria-pressed="${seat.about === about}"><span>${name}</span><span class="q s num">${n}</span></button>`;
	const others = [['talking', 'With triage'], ['new', 'Not looked at yet'], ['untried', 'To be tried'], ['sorted', 'To be fixed'], ['fixing', 'Being fixed'], ['again', 'To be fixed again']].map(([state, name]) => [state, name, byState(state)]).filter(([, , n]) => n);

	/** Be at the one after some that are done with. */
	const moveOn = done => {
		const from = left.findIndex(bug => bug.number === seat.at), after = [...left.slice(from + 1), ...left.slice(0, Math.max(0, from))].find(bug => !done.includes(bug.number));
		if (done.includes(seat.at)) goTo(after?.number ?? null);
	};
	const goTo = number => Object.assign(seat, { at: number, isMoved: true, isFocused: !!document.activeElement?.closest?.('.dec') });
	const tick = number => seat.ticked.set(number, signOf(shown.get(number)));
	/** Say something to each of some. It looks said at once, and comes back if it couldn't be. */
	const answer = async (numbers, says, make) => {
		const asked = numbers.filter(number => shown.has(number) && !seat.said.has(number)).map(number => [number, shown.get(number)]).filter(([, waiting]) => waiting.length || says === 'talk');
		if (!asked.length) return;
		for (const [number] of asked) steady.check(number);
		for (const [number] of asked) seat.said.set(number, { says });
		moveOn(numbers);
		seat.talking = null;
		await memory.again();
		let trouble;
		const some = [...asked];
		await Promise.all(Array.from({ length: mostAtOnce }, async () => {
			for (let one; (one = some.shift());) {
				const [number, waiting] = one;
				try { const id = await say(game, number, make(waiting)); Object.assign(seat.said.get(number) ?? {}, { id }); memory.forget(`talk-${number}`); } catch (e) { seat.said.delete(number); trouble = e; }
			}
		}));
		if (!trouble) return;
		await memory.again();
		throw trouble;
	};
	const does = {
		here: ({ number }) => { seat.at = +number; },
		pick: ({ about }) => {
			Object.assign(seat, { about: about || null, most: mostShown });
			seat.at = decide.find(bug => isAbout(bug, seat.about))?.number ?? null;
			seat.ticked.clear();
		},
		more: () => { seat.most += mostShown; },
		tick: ({ number }) => { if (!seat.ticked.delete(+number)) tick(+number); seat.at = +number; },
		tickAll: () => { if (isAllTicked) seat.ticked.clear(); else ours.forEach(tick); },
		untick: () => seat.ticked.clear(),
		yes: ({ number }) => answer([+number], 'yes', waiting => ({ answers: waiting.map(one => answerTo(one, 'yes')) })),
		no: ({ number }) => answer([+number], 'no', waiting => ({ answers: waiting.map(one => answerTo(one, 'no')) })),
		// Only the suggestion that it is another way for is answered, and the rest goes on waiting
		other: async ({ number, suggestion, text }) => {
			const waiting = shown.get(+number) ?? [], one = waiting.find(one => one.number === +suggestion), make = () => ({ answers: [answerTo(one, 'words', text)] });
			if (!one || seat.busy.has(+number)) return;
			if (waiting.length === 1) return answer([+number], 'words', make);
			steady.check(+number);
			seat.busy.add(+number);
			try { await say(game, +number, make()); } finally { seat.busy.delete(+number); }
		},
		talk: ({ number, text }, its) => {
			if (!its?.number || text == null) { goTo(+number); seat.talking = +number; return; }
			return answer([+its.number], 'talk', waiting => ({ text, answers: waiting.map(one => answerTo(one, 'talk')) }));
		},
		leave: () => { seat.talking = null; },
		yesAll: () => answer([...seat.ticked.keys()], 'yes', waiting => ({ answers: waiting.map(one => answerTo(one, 'yes')) })),
		undo: async ({ number }) => { await takeBack(game, +number, seat.said.get(+number).id); seat.said.delete(+number); goTo(+number); },
		readAll: () => Promise.all(replies.map(bug => game.haveRead(bug))),
	};
	const keys = ({ key, target }) => {
		// A key is for the one that somebody is in, if they go through it with the keyboard
		const number = +(target.closest?.('.dec')?.dataset.number ?? seat.at), i = left.findIndex(bug => bug.number === number), k = key.toLowerCase(), by = { arrowdown: 1, j: 1, arrowup: -1, k: -1 }[k];
		if (by) return () => {
			const beyond = i >= 0 && i + by >= left.length && all[rows.length];
			if (beyond) seat.most += mostShown;
			goTo((beyond || left[Math.max(0, Math.min(left.length - 1, i < 0 ? seat.near : i + by))])?.number ?? null);
		};
		if (k === 'escape' && seat.talking != null) return does.leave;
		if (i < 0) return null;
		seat.at = number;
		if (k === 'd') return () => does.talk({ number });
		if (k === 'enter') return () => to(game, 'bug', number);
		if (!waitingOf(left[i]).length) return null;
		return { y: () => does.yes({ number }), n: () => does.no({ number }), x: () => does.tick({ number }) }[k] ?? null;
	};
	return {
		title: 'Inbox', does, keys,
		ready: panel => {
			if (!seat.isMoved) return;
			seat.isMoved = false;
			panel.querySelector(`#r${seat.at}`)?.scrollIntoView({ block: 'nearest' });
			if (seat.talking != null) panel.querySelector(`#r${seat.talking} textarea`)?.focus();
			else if (seat.isFocused) panel.querySelector(`#r${seat.at} h3 a`)?.focus({ preventScroll: true });
		},
		made: html`<div class="two">
			<aside class="plane filt" aria-label="Which of them" data-part="filters">
				<p class="h">Waiting for you</p><button class="it" data-go="replies"><span>New replies</span><span class="q s num">${replies.length}</span></button><button class="it" data-go="decide"><span>To decide</span><span class="q s num">${decide.length}</span></button>
				${others.length > 0 && html`<p class="h">Waiting for others</p>${others.map(([state, name, n]) => html`<a class="it q" href="${to(game, 'bugs', state)}"><span>${name}</span><span class="s num">${n}</span></a>`)}`}
				${decide.length > 1 && html`<p class="h">Show</p>${filter(null, 'Everything', decide.length)}
					<p class="h">From</p>${filter('from us', 'Us', decide.filter(isOurs).length)}${filter('from players', 'Players', decide.filter(bug => isAbout(bug, 'from players')).length)}${decide.some(isFound) && filter('from programs', 'Programs', decide.filter(isFound).length)}
					${tagsOf(decide).length > 0 && html`<p class="h">About</p>${tagsOf(decide).map(([tag, n]) => filter(`about ${tag}`, tag, n))}`}`}
			</aside>
			<div class="main"><div class="middle">
				<h1 class="h1" data-part="head">Inbox</h1>
				<section data-part="replies" id="replies">${replies.length > 0 && html`<div class="over-list"><h2>New replies</h2>${replies.length > 1 && html`<button class="btn" data-do="readAll">I have read them</button>`}</div><div class="reps">${replies.map(bug => replyCard(game, bug))}</div>`}</section>
				<section data-part="decide" id="decide"><div class="over-list"><h2>To decide ${seat.about && html`<span class="q">${seat.about}</span>`}</h2>${can.length > 0 && html`<p class="q s keys"><span><kbd>Y</kbd><kbd>N</kbd><kbd>D</kbd>answer, and on to the next</span><span><kbd>X</kbd>tick</span><span><kbd>↑</kbd><kbd>↓</kbd>move</span></p>`}${ours.length > 1 && html`<button class="btn" data-do="tickAll">${isAllTicked ? 'Untick all' : all.length > rows.length ? `Tick these ${ours.length}` : 'Tick all'}</button>`}</div>
					${can.length > 0 && html`<p class="q s">Yes is what triage suggests. No leaves the game as it is.${can.some(bug => !isOurs(bug)) && ' Nothing is changed for what a player sent or a program found until you say yes.'}</p>`}
					${rows.map(bug => decision(game, seat, bug))}
					${all.length > rows.length && html`<button class="btn" data-do="more">Show ${Math.min(mostShown, all.length - rows.length)} more</button>`}
					${!left.length && html`<div class="flat empty">${icon('inbox')}<p>${game.isRun ? seat.about && decide.length ? html`There is nothing else ${seat.about}. <button class="link ac" data-do="pick" data-about="">Show everything</button>` : replies.length ? 'There is nothing else to decide.' : 'Nothing is waiting for you.' : 'Whoever runs the game decides, so there is nothing for you to decide here.'}</p></div>`}
					${many > 0 && html`<div class="top many"><span class="b">${many} ticked</span>${can.some(bug => !isOurs(bug) && !seat.ticked.has(bug.number)) && html`<span class="q s">What a player sent or a program found isn’t ticked along with the rest.</span>`}<span class="does"><button class="btn" data-do="untick">Untick</button><button class="btn main" data-do="yesAll">${many === 1 ? 'Yes to it' : many === 2 ? 'Yes to both' : `Yes to all ${many}`}</button></span></div>`}</section>
			</div></div></div>`,
	};
}
