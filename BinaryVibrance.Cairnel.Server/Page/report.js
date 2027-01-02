// One bug report: what was seen, what is known about it, what is said about it, and what there is to decide
import { change, Trouble } from './asking.js';
import { brief, doneAt, fixOf, messagesOf, threadOf, time, waitingOf } from './counting.js';
import { dated, html, plural, show, size } from './html.js';
import { icon } from './icons.js';
import { waitingFor } from './inbox.js';
import { bare, notes } from './markdown.js';
import { drawOver } from './marks.js';
import { fileOf, fromOf, isPicture, pictureOf, placeOf, stateOf, textOf, to } from './parts.js';
import { highlight, putBelow } from './remarks.js';
import { answerTo, faceOf, nameOf, next as comesNext, opening, say, Steady, suggested, takeBack, words } from './talk.js';

const outcomes = { seen: 'It happened again', notSeen: "It didn't happen", unclear: "That can't be told by trying it", fixed: 'Fixed' };
const isFilm = file => /\.(mp4|m4v|webm)$/i.test(file.name), isSound = file => /\.(mp3|ogg|oga|opus|wav|flac|m4a)$/i.test(file.name);
const isDone = bug => bug.state === 'fixed' || bug.state === 'closed';
const mostLetters = 140, mostBeside = 6;
const same = (one, other) => one.replace(/\r\n?/g, '\n').trim() === other.replace(/\r\n?/g, '\n').trim();

// Whether what was drawn on pictures is shown over them
let isMarked = true;

// What somebody is about to say about each report, so that it is still there when they come back
const drafts = new Map();
function draftOf(game, number) {
	const key = `${game.name}/${number}`;
	if (!drafts.has(key)) drafts.set(key, { answers: new Map(), comments: [], writing: null });
	return drafts.get(key);
}

const shownAt = (game, bug, number, i) => `${game.path}/bugs/${bug.number}/evidence/${number}/files/${i + 1}`;

// What somebody showed along with it: pictures, films and sounds are there to be looked at and played, and anything else to be saved
const shown = (file, at) => isPicture(file) ? html`<button class="shot" data-do="big" data-at="${at}"><img src="${at}" alt="${file.name}" loading="lazy"></button>`
	: isFilm(file) ? html`<video src="${at}" controls loop playsinline preload="metadata" aria-label="${file.name}"></video>`
	: isSound(file) ? html`<figure><figcaption class="q s">${file.name}</figcaption><audio src="${at}" controls preload="metadata" aria-label="${file.name}"></audio></figure>`
	: html`<a class="btn" href="${at}" download>${file.name}, ${size(file.length)}</a>`;

// What it looks like since it was fixed, if somebody took a picture of that
function afterOf(game, bug) {
	const fix = fixOf(bug), i = fix?.files.findIndex(isPicture) ?? -1;
	return i < 0 ? null : shownAt(game, bug, bug.evidence.indexOf(fix) + 1, i);
}

function hero(game, bug) {
	const before = pictureOf(game, bug), after = afterOf(game, bug), { text } = bug.bug, marks = bug.bug.marks ?? [], isOnlyMarked = !text && marks.length > 0;
	const shot = (at, name, isBefore) => html`<figure>${after && html`<figcaption class="q s">${name}</figcaption>`}<button class="shot" data-do="big" data-at="${at}" ${isBefore && html`data-marked`} aria-label="Show the picture big"><img src="${at}" alt="What was on the screen">${isBefore && html`<svg class="drawn" aria-hidden="true"></svg>`}</button></figure>`;
	const title = text || (isOnlyMarked ? marks[0].text : '') || textOf(bug);
	return html`<header class="hero ${after && 'two-shots'} ${!before && 'bare'}" data-part="hero">${before && html`<div class="shots">${shot(before, 'Before', true)}${after && shot(after, 'After')}${marks.length > 0 && html`<button class="link ac s" data-do="marks">${isMarked ? 'Hide the marks' : 'Show the marks'}</button>`}</div>`}
		<div><p class="q s">Report ${bug.number} &middot; ${fromOf(bug)} &middot; ${dated(bug.bug.made ?? bug.came)}</p><h1 class="${title.length > mostLetters ? 'long-title' : 'h1'}">${title}</h1>
			${marks.length > (isOnlyMarked ? 1 : 0) && html`<ol class="marks" aria-label="What was drawn on the picture">${marks.map(mark => html`<li>${mark.text || html`<span class="q s">Nothing was written here</span>`}</li>`)}</ol>`}
			<p class="tags">${(bug.sorting?.tags ?? []).map(tag => html`<a class="chip" href="${to(game, 'bugs', 'all', tag)}">${tag}</a>`)}</p></div></header>`;
}

// What whoever sorts them wrote about it, which everything that is said after that is about
function noteOf(game, bug) {
	const { tags = [], note, when, by, isToDiscuss } = bug.sorting ?? {};
	const edit = game.isSorted && html`<details class="more-of" data-is="edit"><summary>${note || tags.length ? 'Change the tags and the note' : 'Add tags or a note'}</summary><form data-submit="sort"><input name="tags" maxlength="2400" value="${tags.join(', ')}" placeholder="Tags, with commas between them" aria-label="Tags, with commas between them" autocomplete="off" data-kept="tags"><textarea name="note" rows="8" maxlength="50000" placeholder="What is known about it" aria-label="Note" data-kept="note">${note}</textarea><p class="does"><button class="btn go">Save</button>${!isDone(bug) && !waitingOf(bug).length && html`<button class="btn" type="button" data-do="discuss">${isToDiscuss ? 'It has been talked over' : 'It has to be talked over'}</button>`}</p></form></details>`;
	return html`<article class="card inv" data-part="note"><header>${faceOf(by ? { by } : {})}<h2>Investigation</h2><span class="q s">${when ? `${by ?? 'triage'}, ${dated(when)}` : note ? 'by triage' : ''}</span>${note && game.isSorted && !isDone(bug) && html`<span class="q s hint">Select any words to comment on them</span>`}</header><div class="in">${note ? html`<div class="read" data-on="">${notes(note)}</div>` : html`<p class="q">Nobody has written down what is known about it yet.</p>`}${edit}</div></article>`;
}

function entryOf(game, bug, one, isNew, canTakeBack) {
	const head = (who, title) => html`<p><span class="b">${title ?? nameOf(who)}</span> <span class="q s">${title ? `${nameOf(who)}, ` : ''}${dated(one.when)}</span>${isNew && html` <span class="st fixing">New</span>`}</p>`;
	const said = (who, inside, c = '') => html`<article class="card msg ${who.by === game.me.name && 'mine'} ${c}">${faceOf(who)}<div>${inside}</div></article>`;
	if (one.is === 'closed') return said({ by: one.by, as: 'Triage' }, html`${head({ by: one.by, as: 'Triage' }, 'Closed')}<div class="read">${notes(one.why)}</div><p class="q s">It is kept here for a month after that.</p>`, 'turn');
	if (one.is === 'objection') return said(one, html`${head(one, 'Not right yet')}<p class="long">${one.text}</p>`, 'turn');
	if (one.is === 'evidence') {
		const { finding, files, number, by } = one, who = { by, as: finding.outcome === 'fixed' ? 'Fixer' : 'Triage' };
		return said(who, html`${head(who, outcomes[finding.outcome])}<div class="read">${notes(finding.text)}</div>${finding.version && html`<p class="q s">In version <code>${finding.version}</code></p>`}${files.map((file, i) => shown(file, shownAt(game, bug, number, i)))}`, finding.outcome === 'fixed' ? 'right' : '');
	}
	return said(one, html`${head(one)}${one.answers?.map(({ suggestion, says, asked, text }) => html`<p class="answer"><span class="st ${says === 'talk' ? 'bot' : says === 'no' ? '' : 'done'}">${words[says]}</span> <span class="q">${brief(bare(asked), 160)}</span>${text && html`<span class="b long">${text}</span>`}${bug.suggestions?.filter(other => other.number === suggestion && other.isOpen).map(other => opening(game, bug, other))}</p>`)}
		${one.comments?.map(({ quote, text }) => html`<div class="remark"><p class="q s">On &ldquo;${brief(quote, 160)}&rdquo;</p><p class="long">${text}</p></div>`)}
		${one.text && html`<div class="read" data-on="${one.id}">${notes(one.text)}</div>`}${canTakeBack && html`<button class="link ac s" data-do="takeBack" data-id="${one.id}">Take it back</button>`}`);
}

// Nobody has to say that a fix is right
function endOf(game, bug, draft) {
	if (!game.isSorted) return null;
	if (isDone(bug)) return game.isRun && !bug.first && html`<form class="msg write" data-submit="object" data-part="say">${faceOf({ by: game.me.name })}<div><textarea name="text" rows="2" maxlength="20000" required data-kept="object" placeholder="If it isn't right yet, say what is still wrong" aria-label="What is still wrong"></textarea><p class="does"><button class="btn">It isn't right yet</button></p></div></form>`;
	return html`<form class="msg write" data-submit="send" data-part="say">${faceOf({ by: game.me.name })}<div><textarea id="say" name="text" rows="3" maxlength="20000" data-kept="say" placeholder="Answer triage, or ask something" aria-label="What you have to say"></textarea><p class="does"><button class="btn go">Send</button><span class="q s">${goes(game, bug, draft)}</span></p></div></form>`;
}

// What comes of what has been chosen so far
function goes(game, bug, { answers, comments }) {
	const along = comments.length ? comments.length === 1 ? ' Your comment goes along.' : ` Your ${comments.length} comments go along.` : '', waiting = game.isRun ? waitingOf(bug) : [];
	if (!waiting.length) return `Triage answers here, and that comes to your inbox.${along}`;
	const all = [...answers.values()];
	return (!all.length ? 'It goes back to triage, and comes to your inbox with an answer.' : all.some(one => one.says === 'talk') ? 'What you want to discuss goes back to triage.' : all.length < waiting.length ? 'The rest goes on waiting for you.' : 'That is all that there is to decide.') + along;
}

// What there is to decide, which stays in sight
function decide(game, bug, draft, after) {
	const waiting = waitingOf(bug), { number } = bug;
	const onward = after && html`<a class="btn go wide" href="${to(game, 'bug', after)}">On to the next one</a>`;
	const theirs = !bug.isVouchedFor && !bug.first && !isDone(bug) && html`<div class="theirs"><p class="q s">${bug.sender?.isProgram ? `A program${bug.bug.as ? ` that calls itself ${bug.bug.as}` : ''} found this. ` : bug.sender ? 'A player sent this. ' : 'It came before reports said whose they are. '}Nothing is changed for it until ${game.isRun ? 'you say yes' : 'whoever runs the game says yes'}.</p>${game.isSorted && html`<p class="does">${game.isRun && !waiting.length && html`<button class="btn main" data-do="confirm">Have it put right</button>`}<button class="btn" data-do="drop" data-sure="Yes, throw ${bug.same.length ? `all ${bug.same.length + 1}` : 'it'} away">Throw it away</button></p>`}</div>`;
	if (!waiting.length) {
		const last = messagesOf(bug).at(-1), said = last?.by === game.me.name && (bug.state === 'talking' || bug.closed?.when === last.when);
		return (said || theirs) && html`<section class="top decide" data-part="decide">${said ? html`<div class="in"><p class="st done">Sent</p><p>${comesNext(bug, last.answers?.some(one => one.says === 'talk') || !last.answers ? 'talk' : last.answers.every(one => one.says === 'no') ? 'no' : 'yes')}</p>${onward}</div>` : html`<div class="in">${theirs}</div>`}</section>`;
	}
	const isOne = waiting.length === 1, choice = (one, says, label) => html`<button class="btn ${says} ${draft.answers.get(one.number)?.says === says && 'on'}" data-do="${isOne && says !== 'talk' ? 'now' : 'choose'}" data-number="${number}" data-suggestion="${one.number}" data-says="${says}" ${!isOne && html`aria-pressed="${draft.answers.get(one.number)?.says === says}"`}>${icon(says)}${label}</button>`;
	return html`<section class="top decide" data-part="decide" aria-label="What there is to decide"><header><h2>${game.isRun ? 'What do you say?' : 'To be decided'}</h2></header><div class="in">
		${!isOne && game.isRun && html`<button class="btn main wide" data-do="yesAll">${icon('yes')}Yes to ${waiting.length === 2 ? 'both' : `all ${waiting.length}`}</button><p class="q s">Or one at a time</p>`}
		${waiting.map(one => { const chosen = draft.answers.get(one.number); return html`<div class="ask">${suggested(bug, one, game.isRun && 'other', opening(game, bug, one))}${chosen?.text && html`<p class="s"><span class="st done">Another way</span> ${chosen.text}</p>`}${game.isRun && html`<div class="three">${choice(one, 'yes', 'Yes')}${choice(one, 'no', 'No')}${choice(one, 'talk', 'Discuss')}</div>`}</div>`; })}
		${!isOne && game.isRun && draft.answers.size > 0 && html`<button class="btn go wide" data-do="send">Send ${draft.answers.size === 1 ? 'that answer' : `${draft.answers.size} answers`}</button>`}
		${game.isRun ? html`<p class="q s">${isOne ? 'Yes is what triage suggests. No leaves the game as it is.' : ''} What you write below goes along.</p>` : html`<p class="q s">Whoever runs the game decides.</p>`}${theirs}</div></section>`;
}

const small = (game, bug) => { const at = pictureOf(game, bug); return html`<a class="rel" href="${to(game, 'bug', bug.number)}">${at ? html`<img class="pic" src="${at}" alt="" loading="lazy">` : html`<span class="pic"></span>`}<span><span class="cl">${textOf(bug)}</span><span class="q s">${bug.number} &middot; ${placeOf(game, bug)}${fromOf(bug)}</span></span></a>`; };

function relations(game, bug) {
	const first = bug.first ?? bug, groups = game.groups.filter(group => group.numbers.has(first.number));
	const beside = group => game.bugs.filter(one => one !== first && !one.first && group.numbers.has(one.number));
	return html`<section class="flat pn" data-part="relations"><h2 class="h">Relationships</h2>
		${groups.map(group => { const all = beside(group); return html`<p class="q s">${all.length ? 'Grouped together with' : 'In a group by itself'}</p><p class="b">${group.title}</p>${all.slice(0, mostBeside).map(one => small(game, one))}${all.length > mostBeside && html`<p class="q s">and ${all.length - mostBeside} more</p>`}`; })}
		${!groups.length && html`<p class="fact"><span class="q">Grouped together with</span><span>Nothing</span></p>`}
		${bug.first ? html`<p class="fact"><span class="q">Duplicate of</span></p>${small(game, bug.first)}<p class="q s">That one stands for both. What becomes of it goes for this one too.</p>` : html`<p class="fact"><span class="q">Duplicate of</span><span>Nothing</span></p>`}
		${bug.same.length > 0 ? html`<p class="fact"><span class="q">Duplicated by</span><span class="num">${bug.same.length}</span></p>${bug.same.map(one => small(game, one))}` : !bug.first && html`<p class="fact"><span class="q">Duplicated by</span><span>Nothing</span></p>`}
		${game.isSorted && (bug.first ? html`<p class="does"><button class="btn" data-do="part">It isn't a duplicate</button></p>` : html`<details class="more-of"><summary>It's a duplicate</summary><form data-submit="join"><input name="other" inputmode="numeric" pattern="\\s*[0-9]+\\s*" required placeholder="The number of the other report" aria-label="The number of the other report" autocomplete="off" data-kept="other"><button class="btn">Let that one stand for both</button></form></details>`)}</section>`;
}

// Where it was made, and the way there
function cameFrom(game, { number, piece, place, in: session, bug: { version, session: id, time: at } }) {
	return html`<section class="flat pn" data-part="where"><h2 class="h">Where and when</h2>
		<p class="fact"><span>${piece ? game.known.nameOfPiece(piece) : "It doesn't say where"}</span>${(place || piece) && html`<a class="ac" href="${to(game, 'where', number)}">On the map</a>`}</p>
		<p class="fact">${session ? html`<span>${at == null ? `In session ${session.number}` : `${time(at)} into session ${session.number}`}</span><a class="ac" href="${to(game, 'session', session.number, ...at == null ? [] : [at])}">What led to it</a>`
			: html`<span class="q">${id ? "Its session isn't here. It may still be on its way, or it was deleted." : 'Nothing was recorded as it was played.'}</span>`}</p>
		<p class="fact"><span class="q">Version</span><code>${version}</code></p></section>`;
}

function steps(bug) {
	const looked = bug.sorting?.note || bug.evidence?.length, asked = bug.suggestions?.some(one => one.isOpen || one.answer), isOver = isDone(bug);
	const list = [['done', 'Reported', bug.came], [looked ? 'done' : isOver ? 'done' : 'bot', 'Triage looked into it', bug.sorting?.when]];
	if (asked || ['discuss', 'waiting', 'talking'].includes(bug.state)) list.push([['decide', 'discuss', 'waiting'].includes(bug.state) ? 'you' : bug.state === 'talking' ? 'bot' : 'done', bug.state === 'talking' ? 'Triage has your answer' : ['decide', 'discuss', 'waiting'].includes(bug.state) ? 'To be decided' : 'Decided']);
	list.push([isOver ? 'done' : bug.state === 'fixing' ? 'fixing' : '', isOver ? bug.state === 'closed' && !fixOf(bug) ? 'Closed' : 'Fixed' : bug.state === 'fixing' ? 'Being fixed' : bug.state === 'again' ? 'To be fixed again' : 'To be fixed', isOver && doneAt(bug)]);
	return html`<section class="flat pn" data-part="steps"><h2 class="h">What has happened</h2>${list.map(([c, text, when]) => html`<p class="step"><span class="ball ${c}" aria-hidden="true"></span><span class="${!c && 'q'}">${text}${when && html` <span class="q s">${dated(when)}</span>`}</span></p>`)}</section>`;
}

function rest(game, bug) {
	const about = Object.entries(bug.bug.about ?? {}), files = bug.files.map((file, i) => [file, i]).filter(([file]) => file.length > 0);
	return (about.length > 0 || files.length > 0) && html`<section class="flat pn" data-part="rest"><details class="more-of"><summary>What came with it</summary>${about.length > 0 && html`<dl>${about.map(([name, value]) => html`<div><dt>${name}</dt><dd class="long">${value || '–'}</dd></div>`)}</dl>`}${files.map(([file, i]) => html`<p><a class="ac s" href="${fileOf(game, bug, i)}" download="${bug.number}-${file.name}">${file.name}, ${size(file.length)}</a></p>`)}</details></section>`;
}

const waitingRow = (game, bug, on) => { const at = pictureOf(game, bug); return html`<a class="gr ${bug === on && 'on'}" href="${to(game, 'bug', bug.number)}" ${bug === on && html`aria-current="true"`}>${at ? html`<img class="pic" src="${at}" alt="" loading="lazy">` : html`<span class="pic"></span>`}<span><span class="cl b">${textOf(bug)}</span><span class="q s">${bug.number} &middot; ${fromOf(bug)}</span></span></a>`; };

// What else waits, beside the one that is open
function queue(game, bug, { replies, decide }) {
	const i = decide.indexOf(bug), from = Math.max(0, Math.min(i - 2, decide.length - 7)), some = decide.slice(from, from + 7);
	return html`<aside class="plane que" aria-label="What else is waiting" data-part="queue">${replies.length > 0 && html`<p class="h"><span>New replies</span><span>${replies.length}</span></p>${replies.slice(0, 4).map(one => waitingRow(game, one, bug))}`}
		${some.length > 0 && html`<p class="h"><span>To decide</span><span>${decide.length}</span></p>${some.map(one => waitingRow(game, one, bug))}`}<p class="rest"><a class="ac s" href="${to(game)}">All that is in the inbox</a></p></aside>`;
}

/** @param memory has again, which shows it all once more, and is another each time that somebody comes here */
export function bug(game, [number], memory) {
	const its = game.bugs.find(one => one.number === +number);
	if (!its) return { title: `Report ${number}`, made: html`<div class="main"><h1 class="h1">Report ${number} isn't here any more</h1><p class="q">It was dealt with more than a month ago, or thrown away.</p></div>` };
	const waiting = waitingFor(game), all = [...waiting.replies, ...waiting.decide];
	// How it was when somebody came here, so that it doesn't change as they read and answer
	if (!memory.order) {
		const isWaiting = all.includes(its);
		Object.assign(memory, { isWaiting, order: (isWaiting ? all : isDone(its) ? game.bugs.filter(isDone).toSorted((a, b) => doneAt(a) < doneAt(b) ? 1 : -1) : game.bugs.filter(one => !isDone(one) && !one.first)).map(one => one.number), fresh: new Set() });
	}
	const unread = game.unread(its), draft = draftOf(game, its.number), { order, isWaiting } = memory, at = order.indexOf(its.number);
	for (const one of unread) memory.fresh.add(one.id);
	const stillThere = one => game.bugs.some(other => other.number === one) && (!isWaiting || all.some(other => other.number === one));
	// One that isn't among those that somebody goes through, such as a duplicate, has none beside it
	const [before, after] = at < 0 ? [] : [order.slice(0, Math.max(0, at)).findLast(stillThere), order.slice(at + 1).find(stillThere)];
	const thread = threadOf(its), last = messagesOf(its).at(-1), steady = memory.steady ??= new Steady();
	const isLast = one => one.id === last.id && one.by === game.me.name && !its.isHeard && !its.suggestions?.some(other => other.at > one.when);
	const step = (to_, name, arrow) => to_ ? html`<a class="btn" href="${to(game, 'bug', to_)}" aria-label="${name}" data-stays>${arrow}</a>` : html`<span class="btn off" aria-hidden="true">${arrow}</span>`;
	const loaded = (way, path, what) => async () => { await change(way, `${game.path}/bugs/${number}${path}`, what); await game.loadBugs(); };
	const waits = waitingOf(its);
	steady.show(its.number, waits);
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
		if (said.length) steady.check(its.number);
		draft.isSending = true;
		try { await say(game, its.number, { text, ...comments.length && { comments: comments.map(({ on, quote, text: what }) => ({ quote, text: what, ...on && { on } })) }, ...said.length && { answers: said } }); } finally { draft.isSending = false; }
		drafts.delete(`${game.name}/${its.number}`);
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
		takeBack: ({ id }) => takeBack(game, its.number, id),
		comment: ({ on, quote }) => { Object.assign(draft, { writing: { on: on || null, quote } }); memory.focus = 'remark'; },
		remark: ({ text }) => { draft.comments.push({ ...draft.writing, text: text.trim() }); draft.writing = null; memory.forget('remark'); },
		leave: () => { draft.writing = null; memory.forget('remark'); },
		dropRemark: ({ at: i }) => { draft.comments.splice(+i, 1); },
		marks: () => { isMarked = !isMarked; },
		big: ({ at: picture }, on) => memory.big(picture, 'marked' in on.dataset && isMarked ? its.bug.marks : []),
		// Only what they changed, and not if somebody else did meanwhile
		sort: async typed => {
			const now = { tags: (its.sorting?.tags ?? []).join(', '), note: its.sorting?.note ?? '' }, changed = Object.keys(now).filter(name => !same(typed[name], now[name]));
			for (const name of changed) {
				const was = memory.wasIn(name);
				if (was == null || same(was, now[name])) continue;
				memory.restart(name, now[name]);
				throw new Trouble(`Somebody has changed the ${name} since you began. Yours ${name === 'note' ? 'is' : 'are'} still here. Look at theirs, and save again if yours should take the place of that.`);
			}
			if (changed.length) await loaded('PATCH', '/sorting', { ...changed.includes('tags') && { tags: typed.tags.split(',').map(tag => tag.trim()).filter(Boolean) }, ...changed.includes('note') && { note: typed.note } })();
			for (const name of Object.keys(now)) memory.forget(name);
		},
		discuss: loaded('PATCH', '/sorting', { isToDiscuss: !its.sorting?.isToDiscuss }),
		object: ({ text }) => loaded('POST', '/objections', { text })().then(() => memory.forget('object')),
		join: ({ other }) => loaded('PUT', `/same-as/${+other}`)().then(() => memory.forget('other')),
		part: loaded('DELETE', '/same-as'),
		confirm: loaded('PUT', '/confirmed'),
		drop: async () => { for (const one of [...its.same, its]) await change('DELETE', `${game.path}/bugs/${one.number}`); await game.loadBugs(); return after ? to(game, 'bug', after) : to(game, ...isWaiting ? [] : ['bugs']); },
	};
	const keys = ({ key }) => {
		const k = key.toLowerCase(), canAnswer = game.isRun && waits.length > 0;
		if (k === 'j' && after) return () => to(game, 'bug', after);
		if (k === 'k' && before) return () => to(game, 'bug', before);
		if (canAnswer && k === 'y') return does.yesAll;
		if (canAnswer && k === 'n' && waits.length === 1) return () => does.now({ suggestion: waits[0].number, says: 'no' });
		if (k === 'd' && game.isSorted && !isDone(its)) return () => { memory.focus = 'say'; };
		return null;
	};
	return {
		title: `Report ${number}`, tab: isWaiting ? 'inbox' : 'bugs', does, keys, canRemark: game.isSorted && !isDone(its),
		ready: panel => {
			for (const shot of panel.querySelectorAll('[data-marked]')) {
				const [picture, svg] = [shot.querySelector('img'), shot.querySelector('svg')], draw = () => drawOver(svg, picture, isMarked ? its.bug.marks ?? [] : []);
				draw();
				if (shot.dataset.marked === 'watched') continue;
				shot.dataset.marked = 'watched';
				picture.addEventListener('load', draw);
				new ResizeObserver(draw).observe(picture);
			}
			for (const one of panel.querySelectorAll('.remark.mine')) one.remove();
			const put = (comment, made) => { const element = document.createElement('div'); element.className = 'remark mine'; show(element, made); putBelow(panel, comment, element); };
			draft.comments.forEach((comment, i) => put(comment, html`<p class="q s">You, on &ldquo;${brief(comment.quote, 160)}&rdquo;</p><p class="long">${comment.text}</p><p class="s"><span class="q">It goes along when you send.</span> <button class="link ac" data-do="dropRemark" data-at="${i}">Take it out</button></p>`));
			if (draft.writing) put(draft.writing, html`<form data-submit="remark"><p class="q s">On &ldquo;${brief(draft.writing.quote, 160)}&rdquo;</p><textarea name="text" rows="2" maxlength="5000" required data-kept="remark" aria-label="Your comment" placeholder="What about it?"></textarea><p class="does"><button class="btn go">Comment</button><button class="btn" type="button" data-do="leave">Leave it</button></p></form>`);
			highlight(panel, [...(its.thread ?? []).flatMap(one => one.comments ?? []), ...draft.comments, ...draft.writing ? [draft.writing] : []]);
		},
		seen: () => game.haveRead(its),
		made: html`<div class="two">${isWaiting && queue(game, its, waiting)}
			<div class="main"><div class="middle">
				<div class="way" data-part="way"><a class="ac" href="${to(game, ...isWaiting ? [] : ['bugs'])}">&larr; ${isWaiting ? 'Inbox' : 'Reports'}</a>${stateOf(its)}<span class="does">${at >= 0 && html`<span class="q s num">${at + 1} of ${order.length}</span>`}${step(before, 'The one before', '↑')}${step(after, 'The next one', '↓')}</span></div>
				${hero(game, its)}
				<div class="g3"><div class="thread">
					${noteOf(game, its)}
					<div data-part="thread">${thread.map(one => entryOf(game, its, one, one.is === 'message' && memory.fresh.has(one.id), one.is === 'message' && isLast(one)))}</div>
					${endOf(game, its, draft)}
				</div>
				<aside class="rt" aria-label="What there is to decide, and what belongs to it">${decide(game, its, draft, after)}${relations(game, its)}${cameFrom(game, its)}${steps(its)}${rest(game, its)}</aside></div>
			</div></div></div>`,
	};
}
