// What is settled: the pages of it, the decisions that they come from, and what is still to be settled
import { change, Trouble } from './asking.js';
import { brief, isAll, overturnedBy, sumOfPlan, textOfParts, toBuild } from './counting.js';
import { dated, day, html, plural } from './html.js';
import { bare, notes } from './markdown.js';
import { differenceOf, howFarIs, isDone, moreOfOne, stateOf, titleOfPage, to, toOne, toPage } from './parts.js';
import { rangesOf } from './remarks.js';
import { faceOf, nameOf } from './talk.js';

const mostShown = 30;
const whoOf = ({ by }) => ({ by: by ?? 'Whoever makes the game' });
const whenOf = ({ when, on }) => on ? day(`${on}T12:00`) : dated(when);

/** A decision in a list, with what has taken its place since. */
export function decisionRow(game, its) {
	const since = overturnedBy(game.decisions, its.number);
	return html`<a class="row" href="${to(game, 'decision', its.number)}"><span class="top-line"><span class="name">${its.title}</span>${!its.isSlip && html`<span class="st ${its.built ? 'done' : ''}">${its.built ? 'In the game' : 'To be built'}</span>`}</span><span class="more">${its.number} &middot; ${whenOf(its)}${since.length > 0 && html` &middot; some of it was overturned since`}</span></a>`;
}

/** Somewhere to ask something, which goes with asked. */
export const askForm = (game, title, { text = '', quote, name } = {}) => html`<form class="asked" data-submit="ask"><h2>${title}</h2>${quote && html`<blockquote class="q">${quote}</blockquote>`}<input name="title" maxlength="200" required placeholder="What is to be settled?" aria-label="What is to be settled" autocomplete="off" data-kept="ask"><textarea name="text" rows="4" maxlength="20000" required placeholder="What should be known about it?" aria-label="What should be known about it" data-kept="ask-text">${text}</textarea><p class="does"><button class="btn go">Ask it</button>${name && html`<button class="btn" type="button" data-do="leave">Leave it</button>`}<span class="q s">Triage looks into it, and suggests something.</span></p></form>`;

/** Ask something, and go there. */
export async function asked(game, memory, { title, text }, more = {}, quote = '') {
	if (!text.trim()) throw new Trouble('Say what should be known about it.');
	const made = await change('POST', `${game.path}/questions`, { title: title.trim(), text: `${quote && `${quote.replace(/^/gm, '> ')}\n\n`}${text.trim()}`, ...more });
	game.take(made);
	for (const name of ['ask', 'ask-text']) memory.forget(name);
	return to(game, 'question', made.number);
}

/** All of it. */
export function settled(game, [, words = ''], memory) {
	const { isWhole } = memory;
	const listed = text => {
		const wanted = text.trim(), isIt = (...all) => !wanted || isAll(all.filter(Boolean).join('\n'), wanted);
		const pages = game.pages.filter(one => one.parts.length && isIt(one.name, one.title, textOfParts(one.parts))).sort((a, b) => a.title.localeCompare(b.title));
		const questions = game.questions.filter(one => (wanted || !isDone(one)) && isIt(one.number, one.title, one.text, ...one.tags ?? [], ...(one.thread ?? []).map(said => said.text), ...(one.suggestions ?? []).map(said => said.text)));
		const decisions = (wanted ? game.decisions.filter(one => isIt(one.number, one.title, one.why, one.said)) : toBuild(game)).toReversed(), shown = isWhole || wanted ? decisions : decisions.slice(0, mostShown);
		const plans = game.plans.filter(one => (wanted || !one.closed) && isIt(one.name, one.title, one.text, ...one.parts.flatMap(part => [part.title, textOfParts(part.page?.parts ?? [])])));
		return html`${plans.length > 0 && html`<section><h2 class="h"><span>What is planned</span><span>${plural(plans.length, 'plan')}</span></h2><div class="lot">${plans.map(one => html`<a class="game" href="${toOne(game, one)}"><span class="grow"><span class="b">${one.title}</span><span>${howFarIs(one)}</span></span>${one.closed ? html`<span class="st done">Closed</span>` : one.questions.some(other => other.state === 'decide') ? html`<span class="st you">To decide</span>` : sumOfPlan(one).all > sumOfPlan(one).agreed && html`<span class="st">Being written</span>`}</a>`)}</div></section>`}
			<section><h2 class="h"><span>What is so</span><span>${plural(pages.length, 'page')}</span></h2>${pages.length ? html`<div class="lot">${pages.map(one => html`<a class="game" href="${to(game, 'settled', one.name)}"><span class="grow"><span class="b">${one.title}</span><span class="cl">${brief(bare(textOfParts(one.parts)), 220)}</span></span>${one.toCheck && html`<span class="st you">Does it still hold?</span>`}</a>`)}</div>` : html`<p class="q">${wanted ? 'None of them say that.' : 'Nothing is settled yet. A yes to what is suggested about a question settles it.'}</p>`}</section>
			<section><h2 class="h"><span>${wanted ? 'Questions' : 'Still to be settled'}</span><span>${plural(questions.length, 'question')}</span></h2>${questions.length ? html`<div class="lot">${questions.map(one => html`<a class="game" href="${toOne(game, one)}"><span class="grow"><span class="b">${one.title}</span><span>${moreOfOne(game, one)}</span></span>${stateOf(one)}</a>`)}</div>` : html`<p class="q">${wanted ? 'None of them are about that.' : 'There is nothing to settle just now.'}</p>`}</section>
			${(wanted || decisions.length > 0) && html`<section><h2 class="h"><span>${wanted ? 'Decisions' : 'Settled, and not in the game yet'}</span><span>${plural(decisions.length, 'decision')}</span></h2><div class="rows look">${shown.map(one => decisionRow(game, one))}${shown.length < decisions.length && html`<button class="btn" data-all>Show all ${decisions.length}</button>`}</div></section>`}`;
	};
	return {
		title: 'Settled',
		does: { ask: typed => asked(game, memory, typed) },
		made: html`<div class="two"><div class="main"><div class="middle"><h1 class="h1">Settled</h1><p class="q">What has been decided about the game, and what there is still to decide.</p>
			<input class="search" type="search" data-typed placeholder="Look for something" aria-label="Look for anything that was ever asked, suggested or decided" value="${words}" autocomplete="off">
			<div class="settled" id="listed">${listed(words)}</div>
			${game.isSorted && askForm(game, 'Something else to settle')}</div></div></div>`,
		typed: text => ({ made: listed(text), pins: [], where: to(game, 'settled', ...text.trim() ? ['~', text.trim()] : []) }),
	};
}

/** That what something rests on has changed, for somebody to say whether it still holds. */
export const checkOf = (game, name, toCheck) => html`<section class="top check" data-part="check-${name}"><p class="b">What it rests on has changed</p><p>Does it still hold, now that this was decided?</p>${toCheck.map(number => game.decisions.find(one => one.number === number)).filter(Boolean).map(one => decisionRow(game, one))}${game.isSorted && html`<p class="does"><button class="btn go" data-do="holds" data-name="${name}">It still holds</button><span class="q s">If it doesn't, select the words that don't, and ask about them.</span></p>`}</section>`;

/** Say that it does. */
export async function stillHolds(game, name, toCheck) {
	const [plan, part] = name.split('/');
	await change('PUT', `${game.path}/${part ? `plans/${plan}/parts/${part}` : `settled/${name}`}/checked`, { until: toCheck.at(-1) });
	await game.loadSettled();
}

// One decision among those that made a page what it is
function step(game, name, its, isAt) {
	const edit = its.pages.find(one => one.name === name), since = overturnedBy(game.decisions, its.number);
	return html`<article class="card came ${isAt && 'at'}" id="decision-${its.number}" data-anchor data-do="at" data-number="${its.number}"><p class="q s">${whenOf(its)}</p><h3><a href="${to(game, 'decision', its.number)}">${its.title}</a></h3>${isAt ? html`<div class="s">${notes(its.why)}</div>${differenceOf(game, edit)}` : html`<p class="cl s">${bare(its.why)}</p>`}${since.length > 0 && html`<p class="q s">Some of it was overturned by ${since.map((number, i) => html`${i > 0 && ', '}<a class="ac" href="${to(game, 'decision', number)}">${number}</a>`)}.</p>`}</article>`;
}

/** One page of it, or what was agreed about a part of a plan. */
export function page(game, [name], memory) {
	const its = game.pageOf(name), plan = game.plans.find(one => one.parts.some(part => part.name === name));
	if (!its?.parts) return { title: its?.title ?? 'Settled', made: html`<div class="main"><h1 class="h1">${its ? `Nothing has been agreed about “${its.title}” yet` : 'Nothing is settled under that name'}</h1>${plan && html`<p><a class="ac" href="${toOne(game, plan)}">${plan.title}</a></p>`}</div>` };
	const all = game.decisions.filter(one => one.pages.some(edit => edit.name === name)).toReversed(), open = game.questions.filter(one => !isDone(one) && (one.pages?.includes(name) || one.suggestions?.some(other => other.isOpen && other.settles?.pages.some(edit => edit.name === name))));
	const restsOn = its.goesBy ?? [], under = [...game.pages, ...game.plans.filter(one => !one.closed).flatMap(one => one.parts.map(part => ({ ...part.page, name: part.name })))].filter(one => one.goesBy?.includes(name));
	const link = other => html`<p class="ingroup"><a class="ac b" href="${toPage(game, other)}">${titleOfPage(game, other)}</a></p>`;
	let ranges = [];
	const go = number => { memory.at = number; memory.isMoved = true; };
	return {
		title: its.title, canRemark: game.isSorted, remarks: 'Ask about this',
		does: {
			at: ({ number }) => { memory.at = memory.at === +number ? null : +number; },
			who: (_, on, e) => {
				if (!getSelection().isCollapsed) return;
				const at = document.caretPositionFromPoint?.(e.clientX, e.clientY), range = !at && document.caretRangeFromPoint?.(e.clientX, e.clientY), [node, offset] = at ? [at.offsetNode, at.offset] : range ? [range.startContainer, range.startOffset] : [];
				const i = node ? ranges.findIndex(one => one?.isPointInRange(node, offset)) : -1;
				if (i >= 0) go(its.parts[i].decision);
			},
			comment: ({ quote }) => { memory.quote = quote; memory.focus = 'ask'; },
			leave: () => { memory.quote = null; },
			ask: typed => asked(game, memory, typed, { pages: [name] }, memory.quote),
			holds: () => stillHolds(game, name, its.toCheck),
		},
		ready: panel => {
			// As it is written, without what the page doesn't show of it
			const said = its.parts.map(part => bare(part.text.replace(/^\s*(?:[-*+]\s+)?\d{1,9}[.)]\s/gm, '').replace(/^\s*\|?[\s:|-]+\|?\s*$/gm, '').replaceAll('|', ' ')));
			ranges = rangesOf(panel.querySelector('[data-on]'), said);
			globalThis.CSS?.highlights?.set('its', new Highlight(...ranges.filter((one, i) => one && its.parts[i].decision === memory.at)));
			if (!memory.isMoved) return;
			memory.isMoved = false;
			panel.querySelector('.came.at')?.scrollIntoView({ block: 'nearest' });
		},
		made: html`<div class="two"><div class="main"><div class="middle">
			<div class="way" data-part="way">${plan ? html`<a class="ac" href="${toOne(game, plan)}">&larr; ${plan.title}</a>` : html`<a class="ac" href="${to(game, 'settled')}">&larr; Settled</a>`}</div>
			<header class="hero bare" data-part="hero"><div><p class="q s">${plan ? 'Agreed' : 'Settled'} as of ${dated(its.when)}</p><h1 class="h1">${its.title}</h1></div></header>
			<div class="g3"><div class="thread">
				${its.toCheck && checkOf(game, name, its.toCheck)}
				<article class="card in" data-part="text"><div class="read says" data-on="" data-do="who">${its.parts.length ? notes(textOfParts(its.parts)) : html`<p class="q">It says nothing any more.</p>`}</div><p class="q s aside">Press a sentence to see when it was decided, and why.${game.isSorted && ' Select some words to ask whether they should stay like that.'}</p></article>
				<div data-part="ask">${memory.quote && askForm(game, 'Should it stay like that?', { quote: memory.quote, name })}</div>
			</div>
			<aside class="rt" aria-label="How it came to this">
				${open.length > 0 && html`<section class="flat pn" data-part="open"><h2 class="h">Still to be settled</h2>${open.map(one => html`<p class="ingroup"><a class="ac b" href="${toOne(game, one)}">${one.title}</a>${stateOf(one)}</p>`)}</section>`}
				${restsOn.length + under.length > 0 && html`<section class="flat pn" data-part="rests"><h2 class="h">Relationships</h2>${restsOn.length > 0 && html`<p class="q s">It rests on</p>${restsOn.map(link)}`}${under.length > 0 && html`<p class="q s">This rests on it</p>${under.map(one => link(one.name))}`}</section>`}
				<section class="turns" data-part="turns"><h2 class="h"><span>How it came to this</span><span>${plural(all.length, 'decision')}</span></h2>${all.map(one => step(game, name, one, one.number === memory.at))}</section>
			</aside></div></div></div></div>`,
	};
}

/** One decision: what it changed, why, and what it overturned. */
export function decision(game, [number], memory) {
	const its = game.decisions.find(one => one.number === +number), one = n => game.decisions.find(other => other.number === n);
	if (!its) return { title: `Decision ${number}`, made: html`<div class="main"><h1 class="h1">There is no decision ${number}</h1><p class="q">Whoever made it may have taken it back.</p></div>` };
	const since = overturnedBy(game.decisions, its.number).map(one).filter(Boolean), before = (its.overturns ?? []).map(one).filter(Boolean), asked = game.questions.find(other => other.number === its.question);
	const built = async (way, what) => { await change(way, `${game.path}/decisions/${number}/built`, what); await game.loadSettled(); memory.forget('how'); };
	return {
		title: its.title, does: { built: ({ how }) => built('PUT', { text: how.trim() }), unbuilt: () => built('DELETE') },
		made: html`<div class="two"><div class="main"><div class="middle">
			<div class="way" data-part="way"><a class="ac" href="${to(game, 'settled')}">&larr; Settled</a></div>
			<header class="hero bare" data-part="hero"><div><p class="q s">Decision ${its.number} &middot; ${nameOf(whoOf(its))} &middot; ${whenOf(its)}${its.on && html`, written down ${dated(its.when)}`}</p><h1 class="h1">${its.title}</h1></div></header>
			<div class="g3"><div class="thread">
				<article class="card inv" data-part="why"><header><h2>Why</h2></header><div class="in"><div class="read">${notes(its.why)}</div></div></article>
				${its.said && html`<article class="card msg" data-part="said">${faceOf(whoOf(its))}<div><p><span class="b">${nameOf(whoOf(its))}</span></p><div class="read">${notes(its.said)}</div></div></article>`}
				<article class="card in changes" data-part="changes"><h2>What it changed</h2>${its.pages.map(edit => differenceOf(game, edit))}</article>
			</div>
			<aside class="rt" aria-label="What belongs to it">
				${since.length > 0 && html`<section class="top pn" data-part="since"><h2 class="h">Some of it was overturned since</h2>${since.map(other => decisionRow(game, other))}</section>`}
				<section class="flat pn" data-part="before"><h2 class="h">What it overturned</h2>${before.length ? before.map(other => decisionRow(game, other)) : html`<p class="q">${its.isSlip ? 'Nothing. It only put a slip of the pen right.' : 'Nothing that was decided before.'}</p>`}</section>
				${asked && html`<section class="flat pn" data-part="asked"><h2 class="h">What was asked</h2><p class="ingroup"><a class="ac b" href="${toOne(game, asked)}">${asked.title}</a></p></section>`}
				${!its.isSlip && html`<section class="flat pn" data-part="built"><h2 class="h">In the game</h2>${its.built ? html`<p class="long">${its.built.how}</p><p class="q s">${dated(its.built.when)}</p>${game.isSorted && html`<button class="link ac s" data-do="unbuilt">It isn't after all</button>`}` : html`<p class="q">Not yet.</p>${game.isSorted && html`<details class="more-of"><summary>It is in the game</summary><form data-submit="built"><input name="how" maxlength="2000" required placeholder="What made it so, such as the commit" aria-label="What made it so" autocomplete="off" data-kept="how"><button class="btn">Save</button></form></details>`}`}</section>`}
			</aside></div></div></div></div>`,
	};
}
