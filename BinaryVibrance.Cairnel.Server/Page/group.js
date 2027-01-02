// A group of bug reports that are fixed together: all of them, what is known about them, what is said about them, and what there is to decide
import { Trouble } from './asking.js';
import { isRepeated, partsOf, threadOf, wordOf } from './counting.js';
import { dated, html, plural } from './html.js';
import { builtBy, buildsOf, waitsOf } from './log.js';
import { notes } from './markdown.js';
import { moreOfOne, picOf, some, stateIn, stateOf, textOf, to, toOne } from './parts.js';
import { faceOf, say } from './talk.js';
import { closedOf, stepsOf, talkOf } from './thread.js';

const mostReports = 6;

function reports(game, group, { isWhole }) {
	const gone = group.numbers.size - group.bugs.length, cards = group.bugs.map(bug => html`<a class="card mem" href="${toOne(game, bug)}">${picOf(game, bug)}<span class="in-it"><span class="cl">${textOf(bug)}</span><span class="q s">${moreOfOne(game, bug)}</span>${stateIn(bug, group)}</span></a>`);
	return html`<section data-part="reports" aria-label="The reports in it"><div class="mems">${some(cards, mostReports, isWhole)}</div>${gone > 0 && html`<p class="q s">${gone === 1 ? 'One more was' : `${gone} more were`} in it and ${gone === 1 ? "isn't" : "aren't"} here any more.</p>`}</section>`;
}

// What whoever sorted them wrote, without what the reports beside it say themselves
function noteOf(game, group, canSay) {
	const { when, by } = group, parts = partsOf(group.note), asWritten = ({ level, title, text }) => `${level ? `${'#'.repeat(level)} ${title}\n\n` : ''}${text}`;
	const made = parts.map(part => isRepeated(group, part) ? html`<details class="more-of" data-is="${part.title}"><summary>${part.title}</summary>${notes(part.text)}</details>` : notes(asWritten(part)));
	return html`<article class="card inv" data-part="note"><header>${faceOf(by ? { by } : {})}<h2>Investigation</h2><span class="q s">${when && `${by ?? 'triage'}, ${dated(when)}`}</span>${parts.length > 0 && canSay && html`<span class="q s hint">Select any words to comment on them</span>`}</header><div class="in">${parts.length ? html`<div class="read parts" data-on="">${made}</div>` : html`<p class="q">Nobody has written down what is known about them yet.</p>`}</div></article>`;
}

// What it is as a piece of work: what it builds, and what there has to be before anybody can begin on it
function work(game, group) {
	const { piece, parts } = group, { after = [], needs = [], alone = [], waits, built } = piece ?? {}, named = name => { const its = game.find(/^\d+$/.test(name) ? `question/${name}` : `group/${name}`); return its ? html`<p class="ingroup"><a class="ac b" href="${toOne(game, its)}">${its.title}</a>${stateOf(its)}</p>` : html`<p class="ingroup">${name}</p>`; };
	return html`<section class="flat pn" data-part="work"><h2 class="h"><span>The work</span><a class="ac" href="${to(game, 'log', 'piece', group.name)}">Its log</a></h2>
		${built && html`<p class="s">${builtBy(built)}</p>`}
		${parts.length > 0 && html`<p class="q s">It builds</p><p class="ingroup"><span>${buildsOf(game, { parts, numbers: new Set() })}</span></p>`}
		${after.length > 0 && html`<p class="q s">It comes after</p>${after.map(named)}`}
		${needs.length > 0 && html`<p class="fact"><span class="q">It needs</span><span>${needs.join(', ')}</span></p>`}
		${alone.length > 0 && html`<p class="fact"><span class="q">Only it may change</span><span>${alone.join(', ')}</span></p>`}
		${waits && html`<p class="q s">Nobody can begin on it yet</p>${waitsOf(group)}`}
		${!built && !parts.length && !after.length && !needs.length && !alone.length && !waits && html`<p class="q s">It waits for nothing else.</p>`}</section>`;
}

function relations(game, group, canSay) {
	const others = game.groups.filter(one => one !== group && group.bugs.some(bug => one.numbers.has(bug.number)));
	return html`<section class="flat pn" data-part="relations"><h2 class="h">Relationships</h2>
		<p class="fact"><span>${plural(group.bugs.length, 'report')}</span>${group.bugs.some(bug => bug.place) && html`<a class="ac" href="${to(game, 'where', 'group', group.name)}">On the map</a>`}</p>
		${others.length > 0 && html`<p class="fact"><span class="q">${group.bugs.length > 1 ? 'Some of them are' : 'It is'} also in</span></p>${others.map(one => html`<p class="ingroup"><a class="ac b" href="${toOne(game, one)}">${one.title}</a>${stateOf(one)}</p>`)}`}
		${canSay && html`<details class="more-of"><summary>Another report belongs in here</summary><form data-submit="belongs"><input name="other" inputmode="numeric" pattern="\\s*[0-9]+\\s*" required placeholder="Its number" aria-label="The number of that report" autocomplete="off" data-kept="other"><button class="btn">Tell triage</button></form></details>`}</section>`;
}

function steps({ steps: all = [], state, word }) {
	const list = all.map(({ when, state: how }, i) => { const its = wordOf(how); return its === 'taken' ? ['fixing', 'Somebody began to fix it', when] : its === 'fixed' ? ['done', 'Fixed', when] : its === 'closed' ? ['done', 'Closed', when] : ['done', i ? how.replace(/^\w/, letter => letter.toUpperCase()).split(/\s/, 1)[0] : 'Put together', when]; });
	if (state === 'decide') list.push(['you', 'To be decided']);
	if (state === 'talking') list.push(['bot', 'Triage has your answer']);
	if (state !== 'closed') list.push(word === 'fixed' ? ['', 'Somebody looks at it in the game'] : ['', word === 'taken' ? 'Fixed' : 'To be fixed']);
	return stepsOf(list);
}

export function group(game, [name], memory) {
	const its = game.groups.find(one => one.name === name);
	if (!its) return { title: 'A group', made: html`<div class="main"><h1 class="h1">That group isn't here any more</h1><p class="q">It was done with more than a month ago, or its reports are somewhere else now.</p></div>` };
	const talk = talkOf(game, its, memory);
	const does = talk.doesWith({
		belongs: async ({ other }) => {
			const number = +other;
			if (!game.bugs.some(one => one.number === number)) throw new Trouble(`There is no report ${number}.`);
			if (its.numbers.has(number)) throw new Trouble(`${number} is in it already.`);
			await say(game, its, { text: `Report ${number} belongs in here too.` });
			memory.forget('other');
		},
	});
	return {
		title: its.title, tab: talk.isWaiting ? 'inbox' : 'bugs', does, keys: talk.keys, ready: talk.ready, canRemark: talk.canSay, seen: talk.seen,
		made: html`<div class="two">${talk.queue}
			<div class="main"><div class="middle">
				${talk.way}
				<header class="hero bare" data-part="hero"><div><p class="q s">${its.parts.length ? html`Piece of work: ${buildsOf(game, its)}` : `Group of ${plural(its.numbers.size, 'report')}`}</p><h1 class="h1">${its.title}</h1></div></header>
				${reports(game, its, memory)}
				<div class="g3"><div class="thread">
					${noteOf(game, its, talk.canSay)}
					${talk.asks}
					<div data-part="thread">${threadOf(its).map(one => one.is === 'closed' ? closedOf(game, one) : talk.messageOf(one))}</div>
					${talk.say}
				</div>
				<aside class="rt" aria-label="What there is to decide, and what belongs to it">${talk.decide()}${work(game, its)}${relations(game, its, talk.canSay)}${steps(its)}</aside></div>
			</div></div></div>`,
	};
}
