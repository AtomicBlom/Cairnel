// What is too big to be agreed at once: what it is for, and each of its parts as far as that is agreed
import { change } from './asking.js';
import { textOfParts } from './counting.js';
import { dated, html } from './html.js';
import { notes } from './markdown.js';
import { howFarIs, isDone, stateOf, to, toOne, toPage } from './parts.js';
import { asked, askForm, checkOf, stillHolds } from './settled.js';
import { closedOf } from './thread.js';

const steps = { toWrite: ['', 'To be written'], asked: ['you', 'To be agreed'], agreed: ['', 'Agreed, to be built'], built: ['done', 'In the game'] };
const stepOf = (part, questions) => { const [tone, name] = steps[part.step]; return questions.length && part.step === 'asked' ? stateOf(questions[0]) : html`<span class="st ${tone}">${name}</span>`; };

/** @param memory has again, which shows it all once more, and is another each time that somebody comes here */
export function plan(game, [name], memory) {
	const its = game.plans.find(one => one.name === name);
	if (!its) return { title: 'Plan', made: html`<div class="main"><h1 class="h1">There is no such plan</h1></div>` };
	const isOpen = !its.closed, asking = part => game.questions.filter(one => !isDone(one) && part.questions?.includes(one.number)), anchor = i => `part-${i + 1}`;
	const changed = async (way, ...what) => { await change(way, `${game.path}/plans/${name}/closed`, ...what); await game.loadSettled(); };
	const left = its.parts.filter(part => part.step !== 'built').length;
	return {
		title: its.title, canRemark: game.isSorted && isOpen, remarks: 'Ask about this',
		does: {
			comment: ({ on, quote }) => { Object.assign(memory, { quote, on, focus: 'ask' }); },
			leave: () => { memory.quote = null; },
			ask: typed => asked(game, memory, typed, memory.on === 'plan' ? {} : { pages: [memory.on] }, memory.quote),
			holds: ({ name: part }) => stillHolds(game, part, its.parts.find(one => one.name === part).page.toCheck),
			close: async ({ why }) => { await changed('PUT', { text: why.trim() }); memory.forget('why'); },
			open: () => changed('DELETE'),
		},
		made: html`<div class="two"><div class="main"><div class="middle">
			<div class="way" data-part="way"><a class="ac" href="${to(game, 'settled')}">&larr; Settled</a></div>
			<header class="hero bare" data-part="hero"><div><p class="q s">${howFarIs(its)}</p><h1 class="h1">${its.title}</h1></div></header>
			<div class="g3"><div class="thread">
				<article class="card in" data-part="text"><div class="read" data-on="plan">${notes(its.text)}</div></article>
				${memory.quote && memory.on === 'plan' && askForm(game, 'What about that?', { quote: memory.quote, name })}
				${its.parts.map((part, i) => {
					const questions = asking(part), { page } = part, builds = game.groups.filter(one => one.parts.includes(part.name));
					return html`<article class="${page?.parts.length ? 'card' : 'flat'} in part" id="${anchor(i)}" data-anchor data-part="${part.name}"><header><span class="qn off">${i + 1}</span><h2>${page?.parts.length ? html`<a href="${toPage(game, part.name)}">${part.title}</a>` : part.title}</h2>${stepOf(part, questions)}</header>
						${questions.map(one => html`<p class="ingroup"><a class="ac b" href="${toOne(game, one)}">${one.title === part.title ? page?.parts.length ? 'What is suggested for it now' : 'What is suggested for it' : one.title}</a></p>`)}
						${builds.map(one => html`<p class="ingroup"><a class="ac b" href="${toOne(game, one)}">${one.title}</a>${stateOf(one)}</p>`)}
						${page?.toCheck && checkOf(game, part.name, page.toCheck)}
						${page?.parts.length ? html`<div class="read" data-on="${part.name}">${notes(textOfParts(page.parts))}</div>` : !questions.length && html`<p class="q">Nothing has been suggested for it yet.</p>`}</article>${memory.quote && memory.on === part.name && askForm(game, 'Should it stay like that?', { quote: memory.quote, name: part.name })}`;
				})}
				${!its.parts.length && html`<p class="q">It has no parts yet.</p>`}
				${its.closed && closedOf(game, its.closed, 'Closed', 'It is always kept here.')}
			</div>
			<aside class="rt" aria-label="Its parts">
				<section class="flat pn" data-part="parts"><h2 class="h">Its parts</h2><div class="ovs">${its.parts.map((part, i) => html`<button class="ov" data-go="${anchor(i)}"><span class="qn off">${i + 1}</span><span><span>${part.title}</span><span class="q s cl">${part.page?.toCheck ? 'Does it still hold?' : steps[part.step][1]}</span></span></button>`)}</div></section>
				<section class="flat pn" data-part="end"><p class="fact"><span class="q s">Written ${dated(its.when)}</span><a class="ac" href="${to(game, 'log', 'plan', its.name)}">Its log</a></p>${game.isSorted && (isOpen ? html`<details class="more-of"><summary>${left ? 'It is no longer planned' : 'It is done'}</summary><form data-submit="close"><textarea name="why" rows="2" maxlength="20000" required placeholder="What came of it?" aria-label="What came of it" data-kept="why"></textarea><button class="btn">Close it</button></form></details>` : html`<p class="does"><button class="btn" data-do="open">Open it again</button></p>`)}</section>
			</aside></div></div></div></div>`,
	};
}
