// What the page of a bug report, that of a group and that of a question have in common: what is said about it, what there is to decide, and what else waits
import { brief, doneAt, idOf, messagesOf, waitingOf } from './counting.js';
import { Trouble } from './asking.js';
import { dated, html, show } from './html.js';
import { icon } from './icons.js';
import { waitingFor } from './inbox.js';
import { bare, notes } from './markdown.js';
import { isDone, moreOfOne, nameOfOne, picOf, stateOf, to, toOne } from './parts.js';
import { highlight, putBelow } from './remarks.js';
import { answerTo, faceOf, nameOf, next as comesNext, opening, say, Steady, suggested, takeBack, words } from './talk.js';

// What somebody is about to say about each, so that it is still there when they come back
const drafts = new Map();
function draftOf(game, its) {
	const key = `${game.name}/${idOf(its)}`;
	if (!drafts.has(key)) drafts.set(key, { answers: new Map(), comments: [], writing: null });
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

// What comes of what has been chosen so far
function goes(game, its, { answers, comments }) {
	const along = comments.length ? comments.length === 1 ? ' Your comment goes along.' : ` Your ${comments.length} comments go along.` : '', waiting = game.isRun ? waitingOf(its) : [];
	if (!waiting.length) return `Triage answers here, and that comes to your inbox.${along}`;
	const all = [...answers.values()];
	return (!all.length ? 'It goes back to triage, and comes to your inbox with an answer.' : all.some(one => one.says === 'talk') ? 'What you want to discuss goes back to triage.' : all.length < waiting.length ? 'The rest goes on waiting for you.' : 'That is all that there is to decide.') + along;
}

// What there is to decide, which stays in sight
function decide(game, its, draft, after, more) {
	const waiting = waitingOf(its), onward = after && html`<a class="btn go wide" href="${to(game, ...after.split('/'))}">On to the next one</a>`;
	if (!waiting.length) {
		const last = messagesOf(its).at(-1), said = last?.by === game.me.name && (its.isHeard === false && !its.closed || its.closed?.when === last.when);
		return (said || more) && html`<section class="top decide" data-part="decide">${said ? html`<div class="in"><p class="st done">Sent</p><p>${comesNext(its, last.answers?.some(one => one.says === 'talk') || !last.answers ? 'talk' : last.answers.every(one => one.says === 'no') ? 'no' : 'yes')}</p>${onward}</div>` : html`<div class="in">${more}</div>`}</section>`;
	}
	const isOne = waiting.length === 1, choice = (one, says, label) => html`<button class="btn ${says} ${draft.answers.get(one.number)?.says === says && 'on'}" data-do="${isOne && says !== 'talk' ? 'now' : 'choose'}" data-id="${idOf(its)}" data-suggestion="${one.number}" data-says="${says}" ${!isOne && html`aria-pressed="${draft.answers.get(one.number)?.says === says}"`}>${icon(says)}${label}</button>`;
	return html`<section class="top decide" data-part="decide" aria-label="What there is to decide"><header><h2>${game.isRun ? 'What do you say?' : 'To be decided'}</h2></header><div class="in">
		${!isOne && game.isRun && html`<button class="btn main wide" data-do="yesAll">${icon('yes')}Yes to ${waiting.length === 2 ? 'both' : `all ${waiting.length}`}</button><p class="q s">Or one at a time</p>`}
		${waiting.map(one => { const chosen = draft.answers.get(one.number); return html`<div class="ask">${suggested(game, its, one, game.isRun && 'other', opening(game, its, one))}${chosen?.text && html`<p class="s"><span class="st done">Another way</span> ${chosen.text}</p>`}${game.isRun && html`<div class="three">${choice(one, 'yes', 'Yes')}${choice(one, 'no', 'No')}${choice(one, 'talk', 'Discuss')}</div>`}</div>`; })}
		${!isOne && game.isRun && draft.answers.size > 0 && html`<button class="btn go wide" data-do="send">Send ${draft.answers.size === 1 ? 'that answer' : `${draft.answers.size} answers`}</button>`}
		${game.isRun ? html`<p class="q s">${its.isQuestion ? isOne ? 'Yes settles it like that. No leaves it as it is.' : 'It is settled once you have said something to each of them.' : its.numbers ? 'It goes for the whole group.' : isOne ? 'Yes is what triage suggests. No leaves the game as it is.' : ''} What you write below goes along.</p>` : html`<p class="q s">Whoever runs the game decides.</p>`}${more}</div></section>`;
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
	const waiting = waitingFor(game), all = [...waiting.replies, ...waiting.decide], id = idOf(its);
	// How it was when somebody came here, so that it doesn't change as they read and answer
	if (!memory.order) {
		const isWaiting = all.includes(its);
		Object.assign(memory, { isWaiting, order: (isWaiting ? all : besides(game, its)).map(idOf), fresh: new Set() });
	}
	const unread = game.unread(its), draft = draftOf(game, its), { order, isWaiting } = memory, at = order.indexOf(id);
	for (const one of unread) memory.fresh.add(one.id);
	const stillThere = other => { const one = game.find(other); return one && (!isWaiting || all.includes(one)); };
	// One that isn't among those that somebody goes through, such as a duplicate, has none beside it
	const [before, after] = at < 0 ? [] : [order.slice(0, Math.max(0, at)).findLast(stillThere), order.slice(at + 1).find(stillThere)];
	const last = messagesOf(its).at(-1), steady = memory.steady ??= new Steady(), waits = waitingOf(its), onTo = other => to(game, ...other.split('/'));
	const isLast = one => one.id === last.id && one.by === game.me.name && !its.isHeard && !its.suggestions?.some(other => other.at > one.when);
	const step = (other, name, arrow) => other ? html`<a class="btn" href="${onTo(other)}" aria-label="${name}" data-stays>${arrow}</a>` : html`<span class="btn off" aria-hidden="true">${arrow}</span>`;
	steady.show(its, waits);
	// What somebody chose was for what they saw then
	for (const [of, { version }] of draft.answers) if (!waits.some(one => one.number === of && one.version === version)) draft.answers.delete(of);
	const choose = (of, answer) => draft.answers.set(of, { ...answer, version: waits.find(one => one.number === of).version });

	/** Send all that is ready to be said, with the answers to what was suggested. */
	const send = async (text, answers) => {
		const { comments } = draft;
		if (draft.isSending) return;
		if (draft.writing && document.querySelector('[data-kept=remark]')?.value.trim()) throw new Trouble('You are still writing a comment. Add that one first, or leave it.');
		// Nothing chosen, but something to say about it: that is a talk about all of it
		const chosen = answers ?? [...draft.answers].map(([of, { says, text: way }]) => [waits.find(one => one.number === of), says, way]).filter(([one]) => one);
		const said = (chosen.length || !game.isRun ? chosen : waits.map(one => [one, 'talk'])).map(one => answerTo(...one));
		if (!text && !comments.length && !chosen.length) return;
		if (said.length) steady.check(its);
		draft.isSending = true;
		try { await say(game, its, { text, ...comments.length && { comments: comments.map(({ on, quote, text: what }) => ({ quote, text: what, ...on && { on } })) }, ...said.length && { answers: said } }); } finally { draft.isSending = false; }
		drafts.delete(`${game.name}/${id}`);
		memory.forget('say');
	};
	const written = () => document.getElementById('say')?.value.trim() ?? '';
	const does = {
		now: ({ suggestion, says }) => send(written(), [[waits.find(one => one.number === +suggestion), says]]),
		yesAll: () => send(written(), waits.map(one => [one, 'yes'])),
		choose: ({ suggestion, says }) => {
			const was = draft.answers.get(+suggestion)?.says;
			if (was === says) draft.answers.delete(+suggestion); else choose(+suggestion, { says });
			if (says === 'talk' && was !== says) memory.focus = 'say';
		},
		other: ({ suggestion, text }) => waits.length === 1 ? send(written(), [[waits[0], 'words', text]]) : void choose(+suggestion, { says: 'words', text }),
		send: ({ text }) => send(text?.trim() ?? written()),
		takeBack: ({ id: message }) => takeBack(game, its, message),
		comment: ({ on, quote }) => { Object.assign(draft, { writing: { on: on || null, quote } }); memory.focus = 'remark'; },
		remark: ({ text }) => { draft.comments.push({ ...draft.writing, text: text.trim() }); draft.writing = null; memory.forget('remark'); },
		leave: () => { draft.writing = null; memory.forget('remark'); },
		forget: () => { memory.forget('say'); },
		dropRemark: ({ at: i }) => { draft.comments.splice(+i, 1); },
	};
	const canSay = game.isSorted && !isDone(its), left = !canSay && memory.textIn('say');
	return {
		does, after, isWaiting, canSay,
		keys: ({ key }) => {
			const k = key.toLowerCase(), canAnswer = game.isRun && waits.length > 0;
			if (k === 'j' && after) return () => onTo(after);
			if (k === 'k' && before) return () => onTo(before);
			if (canAnswer && k === 'y') return does.yesAll;
			if (canAnswer && k === 'n' && waits.length === 1) return () => does.now({ suggestion: waits[0].number, says: 'no' });
			if (k === 'd' && canSay) return () => { memory.focus = 'say'; };
			return null;
		},
		/** Put the comments that aren't sent yet below the words that they are about. */
		ready: panel => {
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
		decide: more => decide(game, its, draft, after, more),
		say: canSay ? html`<form class="msg write" data-submit="send" data-part="say">${faceOf({ by: game.me.name })}<div><textarea id="say" name="text" rows="3" maxlength="20000" data-kept="say" placeholder="Answer triage, or ask something" aria-label="What you have to say"></textarea><p class="does"><button class="btn go">Send</button><span class="q s">${goes(game, its, draft)}</span></p></div></form>`
			// Somebody was still writing when it was done with
			: left && html`<article class="msg write" data-part="say">${faceOf({ by: game.me.name })}<div><p class="b">You hadn't sent this yet when it was done with</p><p class="long">${left}</p><p><button class="link ac s" data-do="forget">Throw it away</button></p></div></article>`,
	};
}
