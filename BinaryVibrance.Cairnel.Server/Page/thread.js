// What the page of a bug report, that of a group and that of a question have in common: what is said about it, what there is to decide, and what else waits
import { accepted, acceptAll, answer, cards, carry, checkWritten, choiceOf, doesOf, leftOf, lostOf, onItsWay, openOf, overview, pickedOf, saidTo, showChange, sumOf } from './asks.js';
import { brief, doneAt, idOf, messagesOf, openAsksOf, waitingOf } from './counting.js';
import { Trouble } from './asking.js';
import { dated, html, show } from './html.js';
import { icon } from './icons.js';
import { isToDecide, waitingFor } from './inbox.js';
import { bare, notes } from './markdown.js';
import { isDone, moreOfOne, nameOfOne, picOf, stateOf, to, toOne } from './parts.js';
import { highlight, putBelow, sentOn } from './remarks.js';
import { answerTo, faceOf, nameOf, next as comesNext, opening, say, Steady, takeBack, words } from './talk.js';

// What somebody is about to say about each, so that it is still there when they come back
const drafts = new Map();
function draftOf(game, its) {
	const key = `${game.name}/${idOf(its)}`;
	if (!drafts.has(key)) drafts.set(key, { comments: [], writing: null });
	return drafts.get(key);
}

/** Who said something and when, or what they did if it has a title. */
export const headOf = (who, when, { title, isNew } = {}) => html`<p><span class="b">${title ?? nameOf(who)}</span> <span class="q s">${title ? `${nameOf(who)}, ` : ''}${dated(when)}</span>${isNew && html` <span class="st fixing">New</span>`}</p>`;
/** What somebody said or did, with their face beside it. */
export const boxOf = (game, who, inside, c = '') => html`<article class="card msg ${who.by === game.me.name && 'mine'} ${c}">${faceOf(who)}<div>${inside}</div></article>`;

/** That it was closed. */
export function closedOf(game, { by, when, why }, title = 'Closed', more = 'It is kept here for a month after that.') {
	const who = { by, as: 'Triage' };
	return boxOf(game, who, html`${headOf(who, when, { title })}<div class="read">${notes(why)}</div><p class="q s">${more}</p>`, 'turn');
}

function messageOf(game, its, one, isNew, canTakeBack) {
	return boxOf(game, one, html`${headOf(one, one.when, { isNew })}${one.answers?.map(({ suggestion, says, asked, text }) => html`<p class="answer"><span class="st ${says === 'talk' ? 'bot' : says === 'no' ? '' : 'done'}">${words[says]}</span> <span class="q">${brief(bare(asked), 160)}</span>${text && html`<span class="b long">${text}</span>`}${its.suggestions?.filter(other => other.number === suggestion && other.isOpen).map(other => opening(game, its, other))}</p>`)}
		${one.comments?.map(({ quote, text }) => html`<div class="remark"><p class="q s">On &ldquo;${brief(quote, 160)}&rdquo;</p><p class="long">${text}</p></div>`)}
		${one.text && html`<div class="read" data-on="${one.id}">${notes(one.text)}</div>`}${canTakeBack && html`<button class="link ac s" data-do="takeBack" data-id="${one.id}">Take it back</button>`}`);
}

// What comes of what is written at the end of the thread
function goes(game, asks, { comments }) {
	const along = comments.length ? comments.length === 1 ? ' Your comment goes along.' : ` Your ${comments.length} comments go along.` : '', open = game.isRun ? openOf(asks) : [];
	return (open.length === 1 && asks.length === 1 ? 'It goes back to triage, and comes to your inbox with an answer.' : open.length ? 'It goes to triage. What there is to decide still waits for you.' : 'Triage answers here, and that comes to your inbox.') + along;
}

// How far somebody is with what there is to decide, which stays in sight
function decide(game, its, asks, after, more) {
	const open = openOf(asks), left = leftOf(asks), can = open.filter(ask => ask.one), onward = after && html`<a class="btn go wide" href="${to(game, ...after.split('/'))}">On to the next one</a>`;
	const box = (title, inside, c = '') => html`<section class="top decide ${c}" data-part="decide" aria-label="How far you are"><header><h2>${title}</h2></header><div class="in">${inside}</div></section>`;
	if (left.length) return box(!game.isRun ? 'To be decided' : asks.length === 1 ? 'What do you say?' : left.length === asks.length ? `${asks.length} questions for you` : left.length === 1 ? '1 question left' : `${left.length} questions left`, html`${overview(game, asks)}
		${game.isRun ? html`${can.length > 0 && html`<button class="btn main wide" data-do="takeAll">${pickedOf(game, can[0]).says === 'no' && asks.length === 1 ? 'Leave it as it is' : html`${icon('yes')}${asks.length === 1 ? 'Accept it' : acceptAll(asks)}`}</button>${asks.length > 1 && html`<p class="q s">It takes what is picked in each.</p>`}`}` : html`<p class="q s">Whoever runs the game decides.</p>`}${more}`);
	const said = asks.map(ask => saidTo(ask)).filter(Boolean), last = messagesOf(its).at(-1), isSaid = last?.by === game.me.name && (its.isHeard === false && !its.closed || its.closed?.when === last.when);
	if (asks.length) return box(said.length ? asks.length === 1 ? 'That is all' : 'That is all of them' : 'With triage', html`${overview(game, asks)}${said.length > 0 && html`<p>${sumOf([...said, ...asks.filter(ask => !saidTo(ask)).map(() => ({ says: 'talk' }))])}.</p>`}${onward}${more}`, said.length && 'all');
	return (isSaid || more) && html`<section class="top decide" data-part="decide">${isSaid ? html`<div class="in"><p class="st done">Sent</p><p>${comesNext(its, last.answers?.some(one => one.says === 'talk') || !last.answers ? 'talk' : last.answers.every(one => one.says === 'no') ? 'no' : 'yes')}</p>${onward}</div>` : html`<div class="in">${more}</div>`}</section>`;
}

const waitingRow = (game, one, on) => html`<a class="gr ${one === on && 'on'}" href="${toOne(game, one)}" ${one === on && html`aria-current="true"`}>${picOf(game, one)}<span><span class="cl b">${nameOfOne(one)}</span><span class="q s">${moreOfOne(game, one)}</span></span></a>`;

// What else waits, beside the one that is open
function queue(game, its, { replies, decide }) {
	const i = decide.indexOf(its), from = Math.max(0, Math.min(i - 2, decide.length - 7)), some = decide.slice(from, from + 7);
	return html`<aside class="plane que" aria-label="What else is waiting" data-part="queue">${replies.length > 0 && html`<p class="h"><span>New replies</span><span>${replies.length}</span></p>${replies.slice(0, 4).map(one => waitingRow(game, one, its))}`}
		${some.length > 0 && html`<p class="h"><span>To decide</span><span>${decide.length}</span></p>${some.map(one => waitingRow(game, one, its))}`}<p class="rest"><a class="ac s" href="${to(game)}">All that is in the inbox</a></p></aside>`;
}

/** What has happened with something and what comes next, each as its colour, what it is and when that was. */
export const stepsOf = list => html`<section class="flat pn" data-part="steps"><h2 class="h">What has happened</h2>${list.map(([c, text, when]) => html`<p class="step"><span class="ball ${c}" aria-hidden="true"></span><span class="${!c && 'q'}">${text}${when && html` <span class="q s">${dated(when)}</span>`}</span></p>`)}</section>`;

// Those that somebody goes through from one that waits for nobody
function besides(game, its) {
	const all = its.isQuestion ? game.questions : its.numbers ? game.groups : game.bugs.filter(one => isDone(its) || !one.first), like = all.filter(one => isDone(one) === isDone(its));
	return isDone(its) && !its.title ? like.sort((a, b) => doneAt(a) < doneAt(b) ? 1 : -1) : like;
}

/**
 * All that is said about a bug report, a group or a question, for the page of it.
 * @param memory has again, which shows it all once more, and is another each time that somebody comes here
 * @returns what can be done there, and the pieces that the page is put together from
 */
export function talkOf(game, its, memory) {
	// The parts of a plan are gone through one after the other
	const found = waitingFor(game), waiting = { ...found, decide: found.decide.flatMap(one => one.isPlan ? one.questions.filter(other => isToDecide(game, other)) : [one]) }, all = [...waiting.replies, ...waiting.decide], id = idOf(its);
	// How it was when somebody came here, so that it doesn't change as they read and answer
	if (!memory.order) {
		const isWaiting = all.includes(its);
		Object.assign(memory, { isWaiting, order: (isWaiting ? all : besides(game, its)).map(idOf), fresh: new Set() });
	}
	const unread = game.unread(its), draft = draftOf(game, its), { order, isWaiting } = memory, at = order.indexOf(id);
	for (const one of unread) memory.fresh.add(one.id);
	const stillThere = other => { const one = other !== id && game.find(other); return one && (!isWaiting || all.includes(one)); };
	// One that isn't among those that somebody goes through, such as a duplicate, has none beside it
	const [before, after] = at < 0 ? [] : [order.slice(0, Math.max(0, at)).findLast(stillThere), order.slice(at + 1).find(stillThere)];
	const last = messagesOf(its).at(-1), steady = memory.steady ??= new Steady(), asks = openAsksOf(its), open = openOf(asks), can = open.filter(ask => ask.one), topics = new Set([its, ...asks.map(ask => ask.its)]), onTo = other => to(game, ...other.split('/'));
	// Whether the last that was said about something can still be taken back, by whoever said it
	const isLast = (one, about = its) => one.id === about.thread?.at(-1)?.id && one.by === game.me.name && !about.isHeard && !about.suggestions?.some(other => other.at > one.when);
	const lastAbout = about => messagesOf(about).at(-1);
	const step = (other, name, arrow) => other ? html`<a class="btn" href="${onTo(other)}" aria-label="${name}" data-stays>${arrow}</a>` : html`<span class="btn off" aria-hidden="true">${arrow}</span>`;
	for (const about of topics) steady.show(about, waitingOf(about));
	steady.drawn();
	carry(game, memory, asks);
	const find = id => asks.find(ask => ask.id === id), written = () => document.getElementById('say')?.value.trim() ?? '';
	// What is written below and the comments go along with an answer if there is only that one to give, as they are about it then
	const along = () => {
		if (draft.writing && document.querySelector('[data-kept=remark]')?.value.trim()) throw new Trouble('You are still writing a comment. Add that one first, or leave it.');
		return { text: written(), ...draft.comments.length && { comments: draft.comments.map(({ on, quote, text }) => ({ quote, text, ...sentOn(on) })) } };
	};
	/** Do something that is about some of them, unless that is being done already. Something else has to wait until it is. */
	const once = async (about, does) => {
		if (draft.sending) {
			if (about.every(one => draft.sending.includes(one))) return;
			throw new Trouble(onItsWay);
		}
		draft.sending = about;
		try { await does(); } finally { draft.sending = null; }
	};
	const isSent = () => { drafts.delete(`${game.name}/${id}`); memory.forget('say'); };
	/** Answer some of them. */
	const give = (some, of, text) => once(some.map(ask => ask.id), async () => {
		for (const ask of some) steady.check(ask.its);
		const isOnly = asks.length === 1 && asks[0].its === its, more = isOnly ? along() : {};
		await answer(game, memory, some, of, { ...more, ...text && { text: [text, more.text].filter(Boolean).join('\n\n') } });
		if (isOnly) isSent();
	});
	/** Say what is written below. If there is only one thing to decide, it is about that. */
	const send = () => once(['say'], async () => {
		const more = along(), isOnly = game.isRun && asks.length === 1 && can[0]?.its === its;
		if (!more.text && !more.comments) return;
		if (isOnly) steady.check(its);
		await say(game, its, { ...more, ...isOnly && { answers: [answerTo(can[0].one, 'talk')] } });
		isSent();
	});
	const takeOf = some => { checkWritten(game, some); return give(some, ask => accepted(game, ask)); };
	const does = {
		...doesOf(game, memory, find, (ask, what, text) => give([ask], () => what, text)),
		takeAll: () => takeOf(can),
		undo: ({ id: of }) => { const about = find(of).its; return takeBack(game, about, lastAbout(about).id); },
		send,
		takeBack: ({ id: message }) => takeBack(game, its, message),
		comment: ({ on, quote }) => { Object.assign(draft, { writing: { on: on || null, quote } }); memory.focus = 'remark'; },
		remark: ({ text }) => { draft.comments.push({ ...draft.writing, text: text.trim() }); draft.writing = null; memory.forget('remark'); },
		leave: () => { draft.writing = null; memory.forget('remark'); },
		forget: () => { memory.forget('say'); },
		dropRemark: ({ at: i }) => { draft.comments.splice(+i, 1); },
	};
	const undo = ({ its: about, one }) => { const said = lastAbout(about); return said && isLast(said, about) && (!one || said.answers?.some(answer => answer.suggestion === one.number)) && (said.answers?.length || 1); };
	const canSay = game.isSorted && !isDone(its), left = !canSay && memory.textIn('say');
	return {
		after, isWaiting, canSay,
		/** All that can be done there, with what else the page can do. Nothing of that may be called the same, as one of the two would never be done. */
		doesWith(more) {
			const twice = Object.keys(more).find(name => name in does);
			if (twice) throw new Error(`There are two things that are called ${twice}.`);
			return { ...does, ...more };
		},
		keys: ({ key, target }) => {
			// It is for the one that somebody is in, or the only one. What they don't look at isn't answered by a key
			const k = key.toLowerCase(), within = target.closest?.('.ques'), only = within ? open.find(ask => within.id === `ask-${ask.id}`) : asks.length === 1 && open[0];
			if (k === 'j' && after) return () => onTo(after);
			if (k === 'k' && before) return () => onTo(before);
			if (game.isRun && k === 'y' && only?.one) return () => takeOf([only]);
			if (game.isRun && k === 'n' && only?.one) return () => { checkWritten(game, [only]); return give([only], () => ({ says: 'no' })); };
			if (game.isRun && k === 'd' && only) return () => does.discuss({ id: only.id });
			if (k === 'escape' && within) return () => does.fold({ id: within.id.slice('ask-'.length) });
			if (k === 'd' && canSay && !within) return () => { memory.focus = 'say'; };
			return null;
		},
		/** Put the comments that aren't sent yet below the words that they are about. */
		ready: panel => {
			for (const area of panel.querySelectorAll('[data-was]')) showChange(area);
			for (const one of panel.querySelectorAll('.remark.mine')) one.remove();
			const put = (comment, made) => { const element = document.createElement('div'); element.className = 'remark mine'; show(element, made); putBelow(panel, comment, element); };
			draft.comments.forEach((comment, i) => put(comment, html`<p class="q s">You, on &ldquo;${brief(comment.quote, 160)}&rdquo;</p><p class="long">${comment.text}</p><p class="s"><span class="q">${canSay ? 'It goes along when you send.' : 'You never sent this.'}</span> <button class="link ac" data-do="dropRemark" data-at="${i}">Take it out</button></p>`));
			if (draft.writing) put(draft.writing, html`<form data-submit="remark"><p class="q s">On &ldquo;${brief(draft.writing.quote, 160)}&rdquo;</p><textarea name="text" rows="2" maxlength="5000" required data-kept="remark" aria-label="Your comment" placeholder="What about it?"></textarea><p class="does"><button class="btn go">Comment</button><button class="btn" type="button" data-do="leave">Leave it</button></p></form>`);
			highlight(panel, [...(its.thread ?? []).flatMap(one => one.comments ?? []), ...draft.comments, ...draft.writing ? [draft.writing] : []]);
		},
		seen: () => game.haveRead(its),
		queue: isWaiting && queue(game, its, waiting),
		way: html`<div class="way" data-part="way"><a class="ac" href="${to(game, ...isWaiting ? [] : [its.isQuestion ? 'settled' : 'bugs'])}">&larr; ${isWaiting ? 'Inbox' : its.isQuestion ? 'Settled' : 'Reports'}</a>${stateOf(its)}<span class="does">${at >= 0 && html`<span class="q s num">${at + 1} of ${order.length}</span>`}${step(before, 'The one before', '↑')}${step(after, 'The next one', '↓')}</span></div>`,
		messageOf: one => messageOf(game, its, one, memory.fresh.has(one.id), isLast(one)),
		/** @param more what else there is to decide about it */
		decide: more => decide(game, its, asks, after, more),
		asks: cards(game, its, asks, undo, lostOf(game, memory, [its, ...its.questions ?? []], asks)),
		say: canSay ? html`<form class="msg write" data-submit="send" data-part="say">${faceOf({ by: game.me.name })}<div><textarea id="say" name="text" rows="3" maxlength="20000" data-kept="say" placeholder="${asks.length > 1 ? "Something about all of it, or that triage didn't ask" : 'Answer triage, or ask something'}" aria-label="What you have to say"></textarea><p class="does"><button class="btn go">Send</button><span class="q s">${goes(game, asks, draft)}</span></p></div></form>`
			// Somebody was still writing when it was done with
			: left && html`<article class="msg write" data-part="say">${faceOf({ by: game.me.name })}<div><p class="b">You hadn't sent this yet when it was done with</p><p class="long">${left}</p><p><button class="link ac s" data-do="forget">Throw it away</button></p></div></article>`,
	};
}
