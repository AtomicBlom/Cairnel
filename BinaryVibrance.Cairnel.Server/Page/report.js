// One bug report: what was seen, what is known about it, what is said about it, and what there is to decide
import { change, Trouble } from './asking.js';
import { asksOf, doneAt, fixOf, quotedIn, threadOf, time, waitingOf } from './counting.js';
import { dated, html, plural, size } from './html.js';
import { notes } from './markdown.js';
import { drawOver } from './marks.js';
import { fileOf, fromOf, isDone, isPicture, kindOf, moreOfOne, pictureOf, picOf, stateOf, textOf, to, toOne } from './parts.js';
import { faceOf } from './talk.js';
import { boxOf, closedOf, headOf, stepsOf, talkOf } from './thread.js';

const outcomes = { seen: 'It happened again', notSeen: "It didn't happen", unclear: "That can't be told by trying it", fixed: 'Fixed' };
const isFilm = file => /\.(mp4|m4v|webm)$/i.test(file.name), isSound = file => /\.(mp3|ogg|oga|opus|wav|flac|m4a)$/i.test(file.name);
const mostLetters = 140, mostBeside = 6;
const same = (one, other) => one.replace(/\r\n?/g, '\n').trim() === other.replace(/\r\n?/g, '\n').trim();

// Whether what was drawn on pictures is shown over them
let isMarked = true;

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
	// The words that something to be decided came from go there
	const quotes = asksOf(bug).filter(ask => ask.quote), isOne = asksOf(bug).length < 2, marked = text => quotedIn(text, quotes).map(({ text: words, n }) => n ? html`<mark>${words}</mark>${!isOne && html`<button class="qn tiny" data-go="ask-${quotes.find(ask => ask.n === n).id}" aria-label="What is asked about this">${n}</button>`}` : words);
	return html`<header class="hero ${after && 'two-shots'} ${!before && 'bare'}" data-part="hero">${before && html`<div class="shots">${shot(before, 'Before', true)}${after && shot(after, 'After')}${marks.length > 0 && html`<button class="link ac s" data-do="marks">${isMarked ? 'Hide the marks' : 'Show the marks'}</button>`}</div>`}
		<div><p class="q s">Report ${bug.number} &middot; ${fromOf(bug)} &middot; ${dated(bug.bug.made ?? bug.came)}</p><h1 class="${title.length > mostLetters ? 'long-title' : 'h1'}">${marked(title)}</h1>
			${marks.length > (isOnlyMarked ? 1 : 0) && html`<ol class="marks" aria-label="What was drawn on the picture">${marks.map(mark => html`<li>${mark.text ? html`<span>${marked(mark.text)}</span>` : html`<span class="q s">Nothing was written here</span>`}</li>`)}</ol>`}
			<p class="tags">${(bug.sorting?.tags ?? []).map(tag => html`<a class="chip" href="${to(game, 'bugs', 'all', tag)}">${tag}</a>`)}</p></div></header>`;
}

// What whoever sorts them wrote about it, which everything that is said after that is about
function noteOf(game, bug) {
	const { tags = [], note, when, by, isToDiscuss } = bug.sorting ?? {};
	const edit = game.isSorted && html`<details class="more-of" data-is="edit"><summary>${note || tags.length ? 'Change the tags and the note' : 'Add tags or a note'}</summary><form data-submit="sort"><input name="tags" maxlength="2400" value="${tags.join(', ')}" placeholder="Tags, with commas between them" aria-label="Tags, with commas between them" autocomplete="off" data-kept="tags"><textarea name="note" rows="8" maxlength="50000" placeholder="What is known about it" aria-label="Note" data-kept="note">${note}</textarea><p class="does"><button class="btn go">Save</button>${!isDone(bug) && !waitingOf(bug).length && html`<button class="btn" type="button" data-do="toDiscuss">${isToDiscuss ? 'It has been talked over' : 'It has to be talked over'}</button>`}</p></form></details>`;
	return html`<article class="card inv" data-part="note"><header>${faceOf(by ? { by } : {})}<h2>Investigation</h2><span class="q s">${when ? `${by ?? 'triage'}, ${dated(when)}` : note ? 'by triage' : ''}</span>${note && game.isSorted && !isDone(bug) && html`<span class="q s hint">Select any words to comment on them</span>`}</header><div class="in">${note ? html`<div class="read" data-on="">${notes(note)}</div>` : html`<p class="q">Nobody has written down what is known about it yet.</p>`}${edit}</div></article>`;
}

// What was tried and what was shown, or that it isn't right yet
function entryOf(game, bug, one) {
	if (one.is === 'objection') return boxOf(game, one, html`${headOf(one, one.when, { title: 'Not right yet' })}<p class="long">${one.text}</p>`, 'turn');
	const { finding, files, number, by } = one, who = { by, as: finding.outcome === 'fixed' ? 'Fixer' : 'Triage' };
	return boxOf(game, who, html`${headOf(who, one.when, { title: outcomes[finding.outcome] })}<div class="read">${notes(finding.text)}</div>${finding.version && html`<p class="q s">In version <code>${finding.version}</code></p>`}${files.map((file, i) => shown(file, shownAt(game, bug, number, i)))}`, finding.outcome === 'fixed' ? 'right' : '');
}

// Nobody has to say that a fix is right
const objection = game => html`<form class="msg write" data-submit="object" data-part="say">${faceOf({ by: game.me.name })}<div><textarea name="text" rows="2" maxlength="20000" required data-kept="object" placeholder="If it isn't right yet, say what is still wrong" aria-label="What is still wrong"></textarea><p class="does"><button class="btn">It isn't right yet</button></p></div></form>`;

// What there is to decide about it beside what was suggested: whether anything is done about what a player sent, or what its group waits for
function alsoToDecide(game, bug) {
	const waiting = waitingOf(bug), group = bug.state === 'along' && bug.groups.find(one => one.state === 'decide');
	if (group) return html`<p class="b">Its group is to be decided</p><p>${group.title}</p><a class="btn main wide" href="${toOne(game, group)}">Open the group</a>`;
	return !bug.isVouchedFor && !bug.first && !isDone(bug) && html`<div class="theirs"><p class="q s">${kindOf(bug) ? `${kindOf(bug).says(`A program${bug.bug.as ? ` that calls itself ${bug.bug.as}` : ''}`)} ` : bug.sender ? 'A player sent this. ' : 'It came before reports said whose they are. '}Nothing is changed for it until ${game.isRun ? 'you say yes' : 'whoever runs the game says yes'}.</p>${game.isSorted && html`<p class="does">${game.isRun && !waiting.length && html`<button class="btn main" data-do="confirm">${kindOf(bug)?.yes ?? 'Have it put right'}</button>`}<button class="btn" data-do="drop" data-sure="Yes, throw ${bug.same.length ? `all ${bug.same.length + 1}` : 'it'} away">Throw it away</button></p>`}</div>`;
}

const small = (game, bug) => html`<a class="rel" href="${toOne(game, bug)}">${picOf(game, bug)}<span><span class="cl">${textOf(bug)}</span><span class="q s">${moreOfOne(game, bug)}</span></span></a>`;

function relations(game, bug) {
	const first = bug.first ?? bug, { groups } = first;
	return html`<section class="flat pn" data-part="relations"><h2 class="h">Relationships</h2>
		${groups.map(group => { const all = group.bugs.filter(one => one !== first); return html`<p class="q s">${all.length ? 'Grouped together with' : 'In a group by itself'}</p><p class="ingroup"><a class="ac b" href="${toOne(game, group)}">${group.title}</a>${stateOf(group)}</p>${all.slice(0, mostBeside).map(one => small(game, one))}${all.length > mostBeside && html`<p class="s"><a class="ac" href="${toOne(game, group)}">and ${all.length - mostBeside} more</a></p>`}`; })}
		${first.questions.map(question => html`<p class="q s">${question.closed ? 'It was asked about' : 'It waits for'}</p><p class="ingroup"><a class="ac b" href="${toOne(game, question)}">${question.title}</a>${stateOf(question)}</p>`)}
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
	if (asked || ['asked', 'discuss', 'waiting', 'talking'].includes(bug.state)) list.push([['decide', 'asked', 'discuss', 'waiting'].includes(bug.state) ? 'you' : bug.state === 'talking' ? 'bot' : 'done', bug.state === 'talking' ? 'Triage has your answer' : ['decide', 'asked', 'discuss', 'waiting'].includes(bug.state) ? 'To be decided' : 'Decided']);
	list.push([isOver ? 'done' : bug.state === 'fixing' ? 'fixing' : '', isOver ? bug.state === 'closed' && !fixOf(bug) ? 'Closed' : 'Fixed' : bug.state === 'fixing' ? 'Being fixed' : bug.state === 'again' ? 'To be fixed again' : 'To be fixed', isOver && doneAt(bug)]);
	return stepsOf(list);
}

function rest(game, bug) {
	const about = Object.entries(bug.bug.about ?? {}), files = bug.files.map((file, i) => [file, i]).filter(([file]) => file.length > 0);
	return (about.length > 0 || files.length > 0) && html`<section class="flat pn" data-part="rest"><details class="more-of"><summary>What came with it</summary>${about.length > 0 && html`<dl>${about.map(([name, value]) => html`<div><dt>${name}</dt><dd class="long">${value || '–'}</dd></div>`)}</dl>`}${files.map(([file, i]) => html`<p><a class="ac s" href="${fileOf(game, bug, i)}" download="${bug.number}-${file.name}">${file.name}, ${size(file.length)}</a></p>`)}</details></section>`;
}

/** @param memory has again, which shows it all once more, and is another each time that somebody comes here */
export function bug(game, [number], memory) {
	const its = game.bugs.find(one => one.number === +number);
	if (!its) return { title: `Report ${number}`, made: html`<div class="main"><h1 class="h1">Report ${number} isn't here any more</h1><p class="q">It was dealt with more than a month ago, or thrown away.</p></div>` };
	const talk = talkOf(game, its, memory), { after, isWaiting } = talk, loaded = (way, path, what) => async () => { await change(way, `${game.path}/bugs/${number}${path}`, what); await game.loadBugs(); };
	const does = talk.doesWith({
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
		toDiscuss: loaded('PATCH', '/sorting', { isToDiscuss: !its.sorting?.isToDiscuss }),
		object: ({ text }) => loaded('POST', '/objections', { text })().then(() => memory.forget('object')),
		join: ({ other }) => loaded('PUT', `/same-as/${+other}`)().then(() => memory.forget('other')),
		part: loaded('DELETE', '/same-as'),
		confirm: loaded('PUT', '/confirmed'),
		drop: async () => { for (const one of [...its.same, its]) await change('DELETE', `${game.path}/bugs/${one.number}`); await game.loadBugs(); return after ? to(game, ...after.split('/')) : to(game, ...isWaiting ? [] : ['bugs']); },
	});
	return {
		title: `Report ${number}`, tab: isWaiting ? 'inbox' : 'bugs', does, keys: talk.keys, canRemark: talk.canSay, seen: talk.seen,
		ready: panel => {
			for (const shot of panel.querySelectorAll('[data-marked]')) {
				const [picture, svg] = [shot.querySelector('img'), shot.querySelector('svg')], draw = () => drawOver(svg, picture, isMarked ? its.bug.marks ?? [] : []);
				draw();
				if (shot.dataset.marked === 'watched') continue;
				shot.dataset.marked = 'watched';
				picture.addEventListener('load', draw);
				new ResizeObserver(draw).observe(picture);
			}
			talk.ready(panel);
		},
		made: html`<div class="two">${talk.queue}
			<div class="main"><div class="middle">
				${talk.way}
				${hero(game, its)}
				<div class="g3"><div class="thread">
					${noteOf(game, its)}
					${talk.asks}
					<div data-part="thread">${threadOf(its).map(one => one.is === 'message' ? talk.messageOf(one) : one.is === 'closed' ? closedOf(game, one) : entryOf(game, its, one))}</div>
					${talk.say || (isDone(its) && game.isRun && !its.first && objection(game))}
				</div>
				<aside class="rt" aria-label="What there is to decide, and what belongs to it">${talk.decide(alsoToDecide(game, its))}${relations(game, its)}${cameFrom(game, its)}${steps(its)}${rest(game, its)}</aside></div>
			</div></div></div>`,
	};
}
