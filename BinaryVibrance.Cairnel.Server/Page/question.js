// Something that there is to settle: what is known about it, what is said about it, and what would be settled by a yes
import { change, Trouble } from './asking.js';
import { threadOf } from './counting.js';
import { dated, day, html, plural } from './html.js';
import { notes } from './markdown.js';
import { isDone, moreOfOne, picOf, some, stateOf, textOf, to, toOne, toPage } from './parts.js';
import { decisionRow } from './settled.js';
import { faceOf, nameOf, suggested, words } from './talk.js';
import { closedOf, stepsOf, talkOf } from './thread.js';

const mostReports = 6, later = { 7: 'In a week', 30: 'In a month', 90: 'In three months' };
const titleOf = one => html`<a class="ac b" href="${one.href}">${one.title}</a>`;

function aboutIt(game, its, canSay) {
	// What was asked stays as it was once something was decided by it
	const edit = canSay && !its.closed && !its.decisions && html`<details class="more-of" data-is="edit"><summary>Change the question</summary><form data-submit="rewrite"><input name="title" maxlength="200" required value="${its.title}" aria-label="What is to be settled" data-kept="title"><textarea name="text" rows="8" maxlength="50000" required aria-label="What is known about it" data-kept="text">${its.text}</textarea><input name="tags" value="${(its.tags ?? []).join(', ')}" placeholder="Tags, with commas between them" aria-label="Tags, with commas between them" autocomplete="off" data-kept="tags"><button class="btn go">Save</button></form></details>`;
	return html`<article class="card inv" data-part="note"><header>${faceOf(its)}<h2>What there is to know</h2><span class="q s">${nameOf(its)}, ${dated(its.when)}</span>${canSay && html`<span class="q s hint">Select any words to comment on them</span>`}</header><div class="in"><div class="read" data-on="">${notes(its.text)}</div>${edit}</div></article>`;
}

// What was suggested and isn't waiting any more, which is worth as much later as what was decided
function before(game, its) {
	const all = (its.suggestions ?? []).filter(one => !one.isWaiting && one.answer);
	return all.length > 0 && html`<section data-part="before"><h3>What was suggested before</h3>${all.map(one => html`<details class="more-of flat past" data-is="before ${one.number}"><summary>${words[one.answer.says]}: ${one.title ?? textOf({ bug: { text: one.text.split('\n', 1)[0] } })}</summary>${suggested(game, one)}</details>`)}</section>`;
}

function relations(game, its, canSay) {
	const questions = numbers => numbers.map(number => game.questions.find(one => one.number === number)).filter(Boolean).map(one => html`<p class="ingroup">${titleOf({ href: toOne(game, one), title: one.title })}${stateOf(one)}</p>`);
	const pages = [...new Set([...its.pages ?? [], ...(its.suggestions ?? []).filter(one => one.isOpen).flatMap(one => one.settles?.pages.map(page => page.name) ?? [])])].map(name => game.pageOf(name)).filter(one => one?.parts);
	const isPutOff = its.until && its.until > new Date().toISOString().slice(0, 10);
	return html`<section class="flat pn" data-part="relations"><h2 class="h">Relationships</h2>
		${its.plan && html`<p class="q s">It is part ${its.nth} of this plan</p><p class="ingroup">${titleOf({ href: toOne(game, its.plan), title: its.plan.title })}</p>`}
		${pages.length > 0 && html`<p class="q s">What is settled about it so far</p>${pages.map(one => html`<p class="ingroup">${titleOf({ href: toPage(game, one.name), title: one.title })}</p>`)}`}
		${its.waitsFor.length > 0 && html`<p class="q s">It waits for</p>${questions(its.waitsFor)}`}
		${its.pieces && html`<p class="q s">${its.toBuild.length ? 'It waits until this is in the game' : 'This is in the game now, to be tried'}</p>${its.pieces.map(name => game.groups.find(one => one.name === name)).filter(Boolean).map(one => html`<p class="ingroup">${titleOf({ href: toOne(game, one), title: one.title })}${stateOf(one)}</p>`)}`}
		${its.holds.length > 0 && html`<p class="q s">${its.holds.length === 1 ? 'This waits for it' : 'These wait for it'}</p>${questions(its.holds)}`}
		${!its.plan && !its.pieces && !pages.length && !its.waitsFor.length && !its.holds.length && html`<p class="q">It has to do with nothing else so far.</p>`}
		${isPutOff && html`<p class="fact"><span>Put off until ${day(`${its.until}T12:00`)}</span>${canSay && html`<button class="link ac" data-do="wake">Ask it now</button>`}</p>`}
		${canSay && !isPutOff && html`<details class="more-of"><summary>Put it off</summary><p class="does">${Object.entries(later).map(([days, name]) => html`<button class="btn" data-do="later" data-days="${days}">${name}</button>`)}</p></details>`}
		${canSay && html`<details class="more-of"><summary>There is nothing to settle</summary><form data-submit="close"><textarea name="why" rows="2" maxlength="20000" required placeholder="Why not?" aria-label="Why there is nothing to settle" data-kept="why"></textarea><button class="btn">Close it</button></form></details>`}
		${game.isSorted && isDone(its) && html`<p class="does"><button class="btn" data-do="open">Ask it again</button></p>`}</section>`;
}

const steps = (its, decisions) => stepsOf([['done', 'Asked', its.came],
	...its.closed ? [['done', decisions.length ? 'Settled' : 'Closed', its.closed.when]] : its.state === 'talking' ? [['bot', its.thread ? 'Triage has your answer' : 'Triage looks into it']] : its.state === 'later' ? [['', 'Put off for now']] : [['you', its.state === 'decide' ? 'To be decided' : 'To be talked over']],
	...decisions.filter(one => one.built).map(one => ['done', 'It is in the game', one.built.when]), ...decisions.some(one => !one.built && !one.isSlip) ? [['', 'To be built']] : []]);

/** @param memory has again, which shows it all once more, and is another each time that somebody comes here */
export function question(game, [number], memory) {
	const its = game.questions.find(one => one.number === +number);
	if (!its) return { title: `Question ${number}`, made: html`<div class="main"><h1 class="h1">There is no question ${number}</h1><p class="q">It may have been thrown away.</p></div>` };
	const talk = talkOf(game, its, memory), path = `${game.path}/questions/${number}`, decisions = game.decisions.filter(one => one.question === its.number);
	const changed = async (way, below, what) => game.take(await change(way, `${path}${below}`, what));
	const does = talk.doesWith({
		rewrite: async ({ title, text, tags }) => {
			if (!text.trim()) throw new Trouble('It has to say what there is to know.');
			const all = { title: title.trim(), text: text.replace(/\r\n?/g, '\n').trim() }, some = Object.fromEntries(Object.entries(all).filter(([name, now]) => now !== its[name])), now = tags.split(',').map(tag => tag.trim()).filter(Boolean);
			if (now.join() !== (its.tags ?? []).join()) some.tags = now;
			if (Object.keys(some).length) await changed('PATCH', '', some);
			for (const name of ['title', 'text', 'tags']) memory.forget(name);
		},
		later: ({ days }) => changed('PATCH', '', { until: new Date(Date.now() + days * 86400e3).toISOString().slice(0, 10) }),
		wake: () => changed('PATCH', '', { until: '2000-01-01' }),
		close: async ({ why }) => { await changed('PUT', '/closed', { text: why.trim() }); memory.forget('why'); },
		open: () => changed('DELETE', '/closed'),
	});
	const end = its.closed && closedOf(game, { ...its.closed, by: its.closed.by ?? (decisions.length ? 'Whoever makes the game' : undefined), why: its.closed.why ?? '' }, decisions.length ? 'Settled' : 'Closed', 'It is always kept here.');
	return {
		title: its.title, tab: talk.isWaiting ? 'inbox' : 'settled', does, keys: talk.keys, ready: talk.ready, canRemark: talk.canSay, seen: talk.seen,
		made: html`<div class="two">${talk.queue}
			<div class="main"><div class="middle">
				${talk.way}
				<header class="hero bare" data-part="hero"><div><p class="q s">${moreOfOne(game, its)}</p><h1 class="h1">${its.title}</h1>${its.tags && html`<p class="tags">${its.tags.map(tag => html`<a class="chip" href="${to(game, 'settled', '~', tag)}">${tag}</a>`)}</p>`}</div></header>
				${its.bugs.length > 0 && html`<section data-part="reports" aria-label="The reports that it came from"><div class="mems">${some(its.bugs.map(bug => html`<a class="card mem" href="${toOne(game, bug)}">${picOf(game, bug)}<span class="in-it"><span class="cl">${textOf(bug)}</span><span class="q s">${moreOfOne(game, bug)}</span></span></a>`), mostReports, memory.isWhole)}</div></section>`}
				<div class="g3"><div class="thread">
					${aboutIt(game, its, talk.canSay)}
					${talk.asks}
					<div data-part="thread">${threadOf(its).filter(one => one.is !== 'closed').map(one => talk.messageOf(one))}${end}</div>
					${talk.say}
					${before(game, its)}
				</div>
				<aside class="rt" aria-label="What there is to decide, and what belongs to it">${talk.decide()}${decisions.length > 0 && html`<section class="flat pn" data-part="decisions"><h2 class="h"><span>What was decided</span><span>${plural(decisions.length, 'decision')}</span></h2>${decisions.map(one => decisionRow(game, one))}</section>`}${relations(game, its, talk.canSay)}${steps(its, decisions)}</aside></div>
			</div></div></div>`,
	};
}
