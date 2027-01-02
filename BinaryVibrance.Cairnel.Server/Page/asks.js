// What there is to decide, each thing by itself: how it looks wherever it is shown, what somebody has picked so far, and how that is said
import { brief, changesIn, idOf, waysOf } from './counting.js';
import { day, html, plural, show } from './html.js';
import { icon } from './icons.js';
import { bare, notes } from './markdown.js';
import { changesOf, differenceOf, isDone, titleOfPage, toOne } from './parts.js';
import { Trouble } from './asking.js';
import { answerTo, nameOf, next, opening, say, words } from './talk.js';

// What somebody has picked for each and is doing with it, so that it is still so when they come back
const choices = new Map();

/** What somebody has picked for something, and whether they are writing about it. What they picked was for what they saw then. */
export function choiceOf(game, { id, one }) {
	const key = `${game.name}/${id}`, version = one?.version, was = choices.get(key);
	if (was && was.version === version) return was;
	choices.set(key, { way: 0, isWide: false, mode: was?.mode ?? null, version });
	return choices.get(key);
}

/** The ids of those that somebody is writing about, unless that is on its way already. */
export const writtenIn = game => new Set([...choices].filter(([key, { mode, isGoing }]) => mode && !isGoing && key.startsWith(`${game.name}/`)).map(([key]) => key.slice(game.name.length + 1)));

/** What somebody began to write where nothing was suggested goes on with the first thing that has been since. */
export function carry(game, memory, asks) {
	for (const ask of openOf(asks)) {
		const from = `${idOf(ask.its)}/0`, was = choices.get(`${game.name}/${from}`), its = choiceOf(game, ask);
		if (!ask.one || !was?.mode || was.isGoing || its.mode) continue;
		[was.mode, its.mode] = [null, was.mode];
		memory.carry(`talk-${from}`, `talk-${ask.id}`);
	}
}

// Nobody writes about it any more
function forget(game, memory, id) {
	const its = choices.get(`${game.name}/${id}`);
	if (its) its.mode = null;
	memory.forget(`edit-${id}`);
	memory.forget(`talk-${id}`);
}

/** What somebody wrote about what nobody has to decide any more, so that it isn't just gone. */
export function lostOf(game, memory, topics, asks, written = writtenIn(game)) {
	const there = new Set(asks.filter(ask => !saidTo(ask)).map(ask => ask.id)), lost = [];
	for (const id of written) {
		const its = topics.find(one => id.startsWith(`${idOf(one)}/`)), choice = choices.get(`${game.name}/${id}`);
		// A report that nothing was suggested for has a place to write in at the end of its thread
		if (!its || there.has(id) || (id.endsWith('/0') && !its.isQuestion && !isDone(its))) continue;
		const text = memory.textIn(`${choice.mode}-${id}`);
		if (text) lost.push({ id, text }); else choice.mode = null;
	}
	return lost;
}

/** Say so if somebody still writes about one of those that they are about to answer. */
export function checkWritten(game, asks) {
	const one = asks.find(ask => choiceOf(game, ask).mode);
	if (one) throw new Trouble(`You are still writing about ${asks.length > 1 ? one.n : 'it'}. Send that first, or press “Never mind”.`);
}

const isOpen = ask => ask.how === 'open' || ask.how === 'bare';
/** Those that can be answered now, and those that only wait for one of these. */
export const openOf = asks => asks.filter(isOpen);
export const leftOf = asks => asks.filter(ask => isOpen(ask) || ask.how === 'after');

/** The way that is picked for something. */
export const pickedOf = (game, ask) => { const ways = waysOf(ask); return ways[choiceOf(game, ask).way] ?? ways[0]; };

const plain = text => text.replace(/\r\n?/g, '\n').trim();

// All that a way says, for whoever wants to write over it
const wholeOf = ({ title, text }) => plain([title, text].filter(Boolean).join('\n\n'));

/** What is said if somebody does something while that is still being done with something else. */
export const onItsWay = 'What you said just now is still on its way. Press again once it is there.';

/**
 * Say something to some of them, which goes at once for all that are about the same.
 * @param of what is said to one of them: what it says, and the text that goes with it
 * @param more what goes along, for everything that it is about
 * @returns what each message goes by, by what it is about. What was written about those is gone then, and if it couldn't be said it stays
 */
export async function answer(game, memory, asks, of, more = {}) {
	const ids = new Map(), all = asks.map(ask => choiceOf(game, ask));
	// It may have been said on another page a moment ago
	if (all.some(choice => choice.isGoing)) throw new Trouble(onItsWay);
	for (const choice of all) choice.isGoing = true;
	try {
		for (const [its, some] of Map.groupBy(asks, ask => ask.its)) {
			const answers = some.filter(ask => ask.one).map(ask => { const { says, text } = of(ask); return answerTo(ask.one, says, text); });
			ids.set(idOf(its), await say(game, its, { ...more, ...answers.length && { answers } }));
		}
	} finally { for (const choice of all) choice.isGoing = false; }
	for (const ask of asks) forget(game, memory, ask.id);
	return ids;
}

/** What is said to one of them if what is picked is accepted. */
export const accepted = (game, ask) => { const { says, title } = pickedOf(game, ask); return { says, ...says === 'words' && { text: title } }; };

/**
 * All that can be done with them wherever they are shown.
 * @param find finds one of them by its id
 * @param send says something to one, by what it says and the text that goes with that
 */
export function doesOf(game, memory, find, send) {
	const choice = id => choiceOf(game, find(id));
	// Whether somebody wrote anything there, and didn't only open it
	const isWritten = id => { const { mode } = choice(id), text = mode && memory.textIn(`${mode}-${id}`); return !!text && !(mode === 'edit' && plain(text) === wholeOf(pickedOf(game, find(id)))); };
	const begin = mode => ({ id }) => {
		if (choice(id).mode !== mode && isWritten(id)) checkWritten(game, [find(id)]);
		Object.assign(choice(id), { mode });
		memory.focus = `${mode}-${id}`;
	};
	return {
		way: ({ id, at }) => { Object.assign(choice(id), { way: +at }); memory.forget(`edit-${id}`); },
		wide: ({ id }) => { const its = choice(id); its.isWide = !its.isWide; },
		edit: begin('edit'), discuss: begin('talk'),
		back: ({ id }) => forget(game, memory, id),
		/** Be done with it if nothing was written. What was stays where it can be seen. */
		fold: ({ id }) => { if (find(id) && !isWritten(id)) forget(game, memory, id); },
		take: ({ id }) => { const ask = find(id); return send(ask, accepted(game, ask)); },
		leaveIt: ({ id }) => send(find(id), { says: 'no' }),
		mine: ({ text }, { id }) => {
			const ask = find(id), mine = plain(text);
			return send(ask, mine === wholeOf(pickedOf(game, ask)) ? accepted(game, ask) : { says: 'words', text: mine });
		},
		talk: ({ text }, { id }) => send(find(id), { says: 'talk' }, text.trim()),
	};
}

// ---- How each looks

const andAll = numbers => numbers.length < 2 ? `${numbers}` : `${numbers.slice(0, -1).join(', ')} and ${numbers.at(-1)}`;

/** What the button says that accepts all that can be answered now. */
export function acceptAll(asks) {
	const open = openOf(asks).filter(ask => ask.one), n = open.length, left = leftOf(asks).length;
	return n < left ? `Accept ${andAll(open.map(ask => ask.n))}` : left < asks.length ? `Accept the other ${n}` : n === 2 ? 'Accept both' : `Accept all ${n}`;
}

const tones = { said: 'ok', talking: 'bot', again: 'bot', after: 'off' };
const signs = { yes: 'yes', words: 'yes', no: 'no', talk: 'talk' };
const toneOf = (ask, said) => said?.says === 'no' ? 'off' : said?.says === 'talk' ? 'bot' : said ? 'ok' : tones[ask.how] ?? '';
const badge = (ask, said, size = '') => html`<span class="qn ${toneOf(ask, said)} ${size}">${said ? icon(signs[said.says]) : ask.n}</span>`;

/** What was said to something last: what somebody has just said, or what the server knows of. */
export const saidTo = (ask, just) => just ?? (ask.how === 'said' ? ask.one.answer : null);

// What it is called, unless that is what all of it is called: then, or if nobody wrote it as a question, what is suggested
const isNamed = (ask, its) => ask.title != null && ask.title !== its?.title;
const headingOf = (ask, its) => (isNamed(ask, its) ? ask.title : ask.one?.title) ?? (ask.one ? 'What triage suggests' : 'Nothing is suggested yet');
// The same above all the ways that there are, which say themselves what is suggested
const askedIn = (ask, its) => isNamed(ask, its) ? ask.title : ask.one ? 'What triage suggests' : 'Nothing is suggested yet';

/** What is different between what was suggested and what somebody made of it, or only that if it is another thing altogether. */
function differenceTo(was, now) {
	const parts = changesIn(was, now);
	return html`<p class="place">${parts ? parts.map(({ is, text }) => is === 'goes' ? html`<del>${text}</del>` : is === 'comes' ? html`<ins>${text}</ins>` : text) : now}</p>`;
}

/** What is new about what was suggested since somebody last said something to it, or null if that isn't known or nothing is. */
function newsOf(game, { before, text }) {
	// What can't be shown as a difference isn't folded away either
	if (!before || (before.text === text && !before.pages)) return null;
	return html`<div class="since"><p class="h">New since you answered</p>${before.text !== text && differenceTo(before.text, text)}${before.pages?.map(page => differenceOf(game, page))}</div>`;
}

// What a way says, and what it changes. Of one that somebody knows already, what is new comes first
function wayIn(game, ask, { says, text, settles }, isPicked) {
	const news = says === 'yes' && newsOf(game, ask.one), all = html`${text && notes(text)}${settles && isPicked && changesOf(game, settles)}`;
	return news ? html`${news}<details class="more-of" data-is="all-${ask.id}" ${ask.one.before.isMore && html`open`}><summary>${ask.one.before.isMore ? 'All of it, as something else has changed too' : 'All of it'}</summary>${all}</details>` : all;
}

function picks(game, ask, { way }) {
	const ways = waysOf(ask);
	return html`<fieldset class="picks" ${!game.isRun && html`disabled`}><legend class="sr">${ask.title ?? 'What triage suggests'}</legend>${ways.map(({ says, title, text, settles }, i) => html`<label class="pick ${i === way && 'on'}"><input type="radio" name="way-${ask.id}" data-change="way" data-id="${ask.id}" data-at="${i}" ${i === way && html`checked`}><div>${title && html`<div class="pt">${title}${says === 'yes' && html`<span class="st bot">${nameOf(ask.one)} suggests</span>`}</div>`}${(text || settles) && html`<div class="pd" data-on="suggested/${ask.id}/${i}">${wayIn(game, ask, ways[i], i === way)}</div>`}</div></label>`)}</fieldset>`;
}

const form = (ask, name, label, text, button, hint, placeholder) => html`<form class="edit" data-submit="${name === 'edit' ? 'mine' : 'talk'}" data-id="${ask.id}"><label class="q s" for="${name}-${ask.id}">${label}</label><textarea id="${name}-${ask.id}" name="text" rows="${name === 'edit' ? 4 : 3}" maxlength="20000" required data-kept="${name}-${ask.id}" ${name === 'edit' && html`data-was="${text}"`} placeholder="${placeholder}">${text}</textarea>${hint}<p class="does"><button class="btn go">${button}</button><button class="btn" type="button" data-do="back" data-id="${ask.id}">Never mind</button></p></form>`;

const editing = (game, ask) => form(ask, 'edit', ask.one.settles ? 'Write over it. Triage puts it into the page like that, and it comes back for your yes.' : 'Write over it. Triage goes by your version, and sees what you changed.', wholeOf(pickedOf(game, ask)), 'Accept my version', html`<div class="own" aria-live="off"></div>`, '');
const talking = (ask, isAlone) => form(ask, 'talk', isAlone ? 'It goes back to triage, and comes to your inbox with an answer.' : 'Only this goes back to triage. The others don’t wait for it.', '', 'Send', '', 'What about it?');

// What can be done with it, if it can be answered
function acts(game, ask, keys) {
	const { says } = ask.one ? pickedOf(game, ask) : {}, isLeft = says === 'no', kbd = key => keys && key && html`<kbd>${key}</kbd>`;
	const open = ask.one && says === 'yes' && opening(game, ask.its, ask.one, { says: 'Change it', c: 'btn' });
	const button = (does, sign, label, c = '', key) => html`<button class="btn ${c}" data-do="${does}" data-id="${ask.id}">${icon(sign)}${label}${kbd(key)}</button>`;
	return html`<div class="acts">${ask.one ? isLeft ? html`<button class="btn go" data-do="take" data-id="${ask.id}">Leave it as it is${kbd('Y')}</button>` : button('take', 'yes', 'Accept', 'go', 'Y') : html`<a class="btn" href="${toOne(game, ask.its)}">Open it</a>`}
		${ask.one && !isLeft && (open || button('edit', 'pen', 'Change it'))}${button('discuss', 'talk', 'Discuss', '', 'D')}</div>`;
}

// Why nothing can be said to it yet
function whyNot(game, { how, its, first, one }) {
	if (how === 'again') return `Triage works this one out again, from what was said to ${andAll(first)}. Then it comes back.`;
	if (how === 'talking') return its.isQuestion && !its.thread ? 'Triage looks into it.' : 'Triage has the answer to it. It comes back from there.';
	if (first.length) return `It depends on ${andAll(first)}, so ${first.length > 1 ? 'those come' : 'that comes'} first.`;
	const others = (its.waitsFor ?? []).map(number => game.questions.find(other => other.number === number)).filter(Boolean);
	return others.length ? html`Something else has to be settled first: ${others.map((other, i) => html`${i > 0 && ', '}<a class="ac" href="${toOne(game, other)}">${other.title}</a>`)}.` : its.until ? `It was put off until ${day(`${its.until}T12:00`)}.` : one ? 'It waits for triage.' : '';
}

// What was said to it, and what comes of that
function told(game, ask, said, undo, isAlone) {
	const { its, one } = ask, ways = one ? waysOf(ask) : [], isOwn = said.says === 'words' && !ways.some(way => way.says === 'words' && way.title === said.text);
	const title = said.says === 'yes' ? ways[0].title ?? brief(bare(ways[0].text), 200) : said.says === 'no' ? ways.at(-1).title : said.says === 'words' && !isOwn && said.text;
	return html`<div class="told">${badge(ask, said)}<div class="tx"><p class="q s">${headingOf(ask)}</p>${title && html`<p class="b">${title}</p>`}${isOwn && said.text && differenceTo(wholeOf(ways[0]), said.text)}${said.says === 'talk' && said.text && html`<p class="long">${said.text}</p>`}<p class="ln"><span class="st ${said.says === 'talk' ? 'bot' : said.says === 'no' ? '' : 'done'}">${isOwn ? 'Your version' : words[said.says]}</span><span class="q s">${next(its, said.says, isAlone)}</span></p></div>${undo && html`<button class="link ac s" data-do="undo" data-id="${ask.id}">${takingBack(undo)}</button>`}</div>`;
}

/** What the button says that takes back what was said to some at once. */
export const takingBack = n => n > 2 ? `Take all ${n} back` : n === 2 ? 'Take both back' : 'Take it back';

/** What somebody hadn't sent yet of what they wrote. */
export const leftover = lost => lost.map(({ id, text }) => html`<article class="flat ques"><div class="told"><span></span><div class="tx"><p class="b">You hadn't sent this yet when it was done with</p><p class="long">${text}</p></div><button class="link ac s" data-do="back" data-id="${id}">Throw it away</button></div></article>`);

const waits = (game, ask) => html`<div class="told">${badge(ask)}<div class="tx"><p class="b">${headingOf(ask)}</p><p class="q">${whyNot(game, ask)}</p></div></div>`;

// Where it came from: the words of the report, and the question that it is among those of the game
const origin = (game, ask, its) => html`${ask.quote && html`<p class="from">From <mark>&ldquo;${brief(ask.quote, 300)}&rdquo;</mark></p>`}${ask.its.isQuestion && its !== ask.its && html`<p class="from"><a class="ac" href="${toOne(game, ask.its)}">Question ${ask.its.number}</a>${ask.its.bugs.length > 1 && html`, which ${plural(ask.its.bugs.length - 1, 'other report')} ${ask.its.bugs.length > 2 ? 'wait' : 'waits'} for too`}</p>`}`;

/** What is written in, or what can be picked and done by whoever runs the game. */
function inside(game, ask, isAlone, keys) {
	const choice = choiceOf(game, ask);
	return choice.mode === 'edit' && ask.one ? editing(game, ask) : html`${ask.one && picks(game, ask, choice)}${choice.mode === 'talk' ? talking(ask, isAlone) : game.isRun && acts(game, ask, keys)}`;
}

/**
 * All of them on the page of what they are about.
 * @param its what that is
 * @param undo says whether what was said to one can still be taken back, and then how many were answered along with it
 * @param lost what somebody wrote about what nobody has to decide any more
 */
export function cards(game, its, asks, undo, lost) {
	const isAlone = asks.length === 1;
	return asks.length + lost.length > 0 && html`<section class="qs" data-part="asks" aria-label="What there is to decide">${asks.length > 0 && html`<h2>What there is to decide</h2>`}${asks.length > 1 && game.isRun && html`<p class="q">Each is answered by itself, and goes on as soon as it is.</p>`}
		${asks.map(ask => {
			const said = saidTo(ask), isShut = said || !(isOpen(ask) || choiceOf(game, ask).mode);
			return html`<article class="${isShut ? 'flat' : 'card'} ques" id="ask-${ask.id}">${said ? told(game, ask, said, undo(ask), isAlone) : isShut ? waits(game, ask) : html`<div class="open"><div class="qh">${!isAlone && badge(ask)}<h3>${askedIn(ask, its)}</h3></div>${origin(game, ask, its)}${inside(game, ask, isAlone)}</div>`}</article>`;
		})}${leftover(lost)}</section>`;
}

/**
 * One of them in the inbox, which says in short what is suggested until somebody wants to see more.
 * @param about what the card is about that it is in
 * @param said what somebody has just said to it here
 * @param isAt whether it is what the keys are for
 */
export function askRow(game, about, ask, { said, undo, isAlone, isAt }) {
	const choice = choiceOf(game, ask), its = saidTo(ask, said), isIt = isOpen(ask) || choice.mode, { title, text, settles, says } = ask.one ? pickedOf(game, ask) : {}, ways = ask.one ? waysOf(ask).length - 1 : 0;
	if (its || !isIt) return html`<section class="qrow">${its ? told(game, ask, its, undo, isAlone) : waits(game, ask)}</section>`;
	const others = settles && says !== 'no' ? settles.pages.filter(page => !page.name.includes('/')) : [];
	const row = inner => html`<section class="qrow ${isAt && 'at'}" id="ask-${ask.id}" data-anchor data-do="here" data-id="${ask.id}">${inner}</section>`;
	if (choice.isWide || choice.mode) return row(html`<div class="wide1"><div class="qh">${!isAlone && badge(ask)}<h4>${askedIn(ask, about)}</h4>${!choice.mode && html`<button class="link ac s" data-do="wide" data-id="${ask.id}">Fold it up</button>`}</div>${origin(game, ask, about)}${inside(game, ask, isAlone, true)}</div>`);
	const lead = isNamed(ask, about) && title && html`<p><span class="q">${choice.way ? 'You picked:' : `${nameOf(ask.one)} suggests:`}</span> <span class="b">${title}</span></p>`;
	return row(html`<div class="shutrow">${!isAlone && badge(ask)}<div class="tx"><h4>${headingOf(ask, about)}</h4>${ask.one ? html`${lead}${ask.one.before && html`<p class="s"><span class="st bot">Changed since you answered</span></p>`}${text && html`<div class="cut">${notes(text)}</div>`}${others.length > 0 && html`<p class="q s">It changes what is settled about ${others.map((page, i) => html`${i > 0 && ', '}${page.title ?? titleOfPage(game, page.name)}`)}.</p>`}<p class="ln s"><button class="link ac" data-do="wide" data-id="${ask.id}">${ways > 1 ? ways === 2 ? 'See both ways' : `See all ${ways} ways` : 'See all of it'}</button>${says !== 'no' && game.isRun && html`<button class="link ac" data-do="leaveIt" data-id="${ask.id}">Leave it as it is</button>`}</p>` : html`<p class="q">${ask.its.state === 'waiting' ? 'It was tried, and needs your word.' : 'To be talked over.'}</p>`}</div>${acts(game, ask, true)}</div>`);
}

/** In a few words, how far each of them is, for a list of them. */
export function overview(game, asks) {
	const more = ask => { const said = saidTo(ask); return said ? words[said.says] : ask.how === 'after' ? ask.first.length ? `Depends on ${andAll(ask.first)}` : 'Something else comes first' : ask.how === 'bare' ? 'Nothing is suggested yet' : ask.how === 'open' ? pickedOf(game, ask).title ?? brief(bare(pickedOf(game, ask).text), 80) : 'Back with triage'; };
	const isAlone = asks.length === 1 && isOpen(asks[0]);
	return html`<div class="ovs">${asks.map(ask => { const title = headingOf(ask), far = more(ask); return html`<button class="ov ${isAlone && 'solo'}" data-go="ask-${ask.id}">${!isAlone && badge(ask, saidTo(ask))}<span><span class="${isOpen(ask) && 'b'}">${title}</span>${far !== title && html`<span class="q s cl">${far}</span>`}</span></button>`; })}</div>`;
}

/** What came of those that were answered, in a line. */
export function sumOf(all) {
	const count = (...some) => all.filter(one => some.includes(one.says)).length, n = all.length;
	return [[count('yes', 'words'), 'accepted'], [count('talk'), 'back with triage'], [count('no'), 'left as it is']].filter(([some]) => some).map(([some, what]) => n === 1 ? what.replace(/^./, letter => letter.toUpperCase()) : some === n ? `${n === 2 ? 'Both' : `All ${n}`} ${what}` : `${some} ${what}`).join(', ');
}

/** What somebody has changed so far in the text that they write over, below that. */
export function showChange(area) {
	const at = area.closest('form')?.querySelector('.own'), { was } = area.dataset;
	if (at && was != null) show(at, area.value.trim() !== was.trim() && html`<p class="q s">What you changed</p>${differenceTo(was, area.value.trim())}`);
}
