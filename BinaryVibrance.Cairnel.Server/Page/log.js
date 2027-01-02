// The log: what is being built now and by whom, what comes next, what everybody who builds has to know, and what became of it all
import { change, changeText } from './asking.js';
import { isQuiet, linesOf, nextUp, stateBecomes } from './counting.js';
import { ago, dated, day, html, plural } from './html.js';
import { notes } from './markdown.js';
import { some, stateOf, to, toOne, toPage, titleOfPage } from './parts.js';
import { boxOf, headOf } from './thread.js';

const mostLines = 30, mostWaiting = 12, mostLoaded = 300;
const written = ['piece', 'news', 'now', 'onlyFixes'];
const whats = { taken: ['fixing', 'Begun'], in: ['done', 'In'], checked: ['done', 'Checked'], back: ['again', 'Sent back'], givenUp: ['', 'Given back'], closed: ['', 'Closed'], agreed: ['you', 'Agreed'] };
const fors = { news: 'For everybody who was building something', now: 'Goes for everybody', onlyFixes: 'Goes for everybody' };

const pieceOf = (game, name) => game.groups.find(one => one.name === name);
const titleOf = (game, name) => { const its = pieceOf(game, name); return its ? html`<a class="ac b" href="${toOne(game, its)}">${its.title}</a>` : html`<span class="b">${name}</span>`; };
const listed = all => all.map((one, i) => html`${i > 0 && ', '}${one}`);

/** The parts of plans that a piece builds, each as a link, and how many bug reports it has. */
export const buildsOf = (game, its) => html`${listed([...(its.parts ?? []).map(name => html`<a href="${toPage(game, name)}">${titleOfPage(game, name)}</a>`), ...its.numbers.size ? [plural(its.numbers.size, 'report')] : []])}`;

/** What keeps anybody from beginning on a piece, in a list. */
export const waitsOf = its => html`<ul class="waits">${its.piece.waits.map(({ text, until }) => html`<li>${text}${until && ` Until ${dated(until)}.`}</li>`)}</ul>`;

/** Who builds a piece, and for how long already. */
export const builtBy = ({ folder, computer, since }) => html`${folder ? html`${folder} on <b>${computer}</b>` : 'Somebody'}, since ${dated(since)}`;

function building(game, its, canSay) {
	const { built } = its.piece;
	return html`<article class="card in job" data-part="job-${its.name}"><p class="ingroup"><a class="ac b" href="${toOne(game, its)}">${its.title}</a>${its.state !== 'fixing' && stateOf(its)}</p><p class="q s">${builtBy(built)}</p><p class="s">${buildsOf(game, its)}</p>
		${built.unread > 0 && html`<p class="q s">${built.unread === 1 ? 'One thing' : `${built.unread} things`} in the log that they haven't read yet</p>`}
		${isQuiet(built, Date.now()) && html`<p class="s lost">Nothing has been heard of it since ${ago(built.heard)}.</p>${canSay && html`<button class="btn" data-do="giveBack" data-name="${its.name}" data-sure="Really give it to somebody else?">Give it back</button>`}`}</article>`;
}

const waiting = (game, its) => html`<div class="job" data-part="job-${its.name}"><p class="ingroup"><a class="ac b" href="${toOne(game, its)}">${its.title}</a>${its.piece.waits ? html`<span class="st">Waits</span>` : its.piece.state === 'ready now' && html`<span class="st you">Urgent</span>`}</p>${its.piece.holds > 0 && html`<p class="q s">${its.piece.holds === 1 ? 'Another waits' : `${its.piece.holds} others wait`} for it</p>`}${its.piece.waits && waitsOf(its)}</div>`;

const whoOf = ({ who, isPerson }) => isPerson ? { by: who } : { as: who ?? 'A program' };

function readers({ readBy = [], left = [], isOver }, nameOf) {
	const read = [...new Set(readBy.map(one => one.piece))];
	return (read.length > 0 || left.length > 0) && html`<p class="q s">${read.length > 0 && html`Read by ${listed(read.map(nameOf))}. `}${left.length > 0 && html`Not yet by ${listed(left.map(nameOf))}.`}</p>`;
}

/** Something that somebody wrote, with who has read it. */
function wrote(game, line, canSay) {
	const canEnd = canSay && !line.isOver && (line.is !== 'onlyFixes' || game.isRun), nameOf = name => pieceOf(game, name)?.title ?? name;
	return boxOf(game, whoOf(line), html`${headOf(whoOf(line), line.at)}<p class="q s">${line.piece ? html`For whoever builds ${titleOf(game, line.piece)}` : fors[line.is]}${line.isOver && ', and is over'}${line.isOwners ? '' : line.isPerson ? '' : html`, from a program`}</p><div class="read">${notes(line.text)}</div>${readers(line, nameOf)}${canEnd && html`<button class="link ac s" data-do="end" data-id="${line.id}">${line.is === 'news' || line.is === 'piece' ? 'Take it back' : "It doesn't go any more"}</button>`}`, line.isOver ? 'past' : '');
}

function lineOf(game, line, canSay) {
	if (written.includes(line.is)) return wrote(game, line, canSay);
	const [tone, name] = whats[line.is];
	return html`<div class="line"><span class="st ${tone}">${name}</span><div><p>${line.decision ? html`<a class="ac b" href="${to(game, 'decision', line.decision)}">${line.text}</a>` : titleOf(game, line.piece)}${line.commit && html` <code>${line.commit}</code>`}</p>${!line.decision && line.text && html`<div class="read s">${notes(line.text)}</div>`}<p class="q s">${line.who && `${line.who}, `}${dated(line.at)}</p></div></div>`;
}

/** All lines, with the day above the first of each. */
function byDay(game, lines, canSay) {
	let last = null;
	return lines.map(line => { const its = day(line.at), isNew = its !== last; last = its; return html`${isNew && html`<h3 class="h">${its}</h3>`}${lineOf(game, line, canSay)}`; });
}

/** The computers, those that build something first, with what each of them has. */
function computers(game, at) {
	const on = pieces => Map.groupBy(pieces.filter(its => its.piece?.built?.computer), its => its.piece.built.computer.toLowerCase()), busy = on(game.groups);
	const all = [...game.computers, ...[...busy.values()].map(([its]) => its.piece.built.computer).filter(name => !game.computers.some(one => one.name.toLowerCase() === name.toLowerCase())).map(name => ({ name, has: [] }))];
	return all.length > 0 && html`<section class="flat pn" data-part="computers"><h2 class="h">Computers</h2>${all.map(({ name, has }) => html`<p class="fact"><span><a class="${name === at && 'b'}" href="${to(game, 'log', 'on', name)}">${name}</a><br><span class="q s">${has.length ? `Has ${has.join(', ')}` : "Hasn't said that it has anything special"}</span></span><span class="q s">${plural(busy.get(name.toLowerCase())?.length ?? 0, 'piece')}</span></p>`)}</section>`;
}

const filters = { plan: (game, name) => `the plan ${game.plans.find(one => one.name === name)?.title ?? name}`, on: (_, name) => name, piece: (game, name) => pieceOf(game, name)?.title ?? name };

/** @param by plan, on or piece, if only what has to do with one of those is wanted, which is the next */
export function log(game, [by, what], memory) {
	const its = filters[by] ? { by, what } : {}, canSay = game.isSorted, is = line => linesOf([line], its).length > 0;
	const open = game.groups.filter(one => one.piece && is({ piece: one.name, computer: one.piece.built?.computer, plans: one.parts.map(part => part.split('/')[0]) }));
	const now = open.filter(one => one.piece.built), { next, waits } = nextUp(open), lines = linesOf(game.log, its);
	const only = game.log.find(line => line.is === 'onlyFixes' && !line.isOver), standing = game.log.filter(line => line.is === 'now' && !line.isOver);
	const changed = async (...how) => { await change(...how); await game.loadWork(); };
	return {
		title: 'Log',
		does: {
			only: ({ on }) => changed('PUT', `${game.path}/log/only-fixes`, { isOn: on === 'true' }),
			end: ({ id }) => changed('PUT', `${game.path}/log/${id}/over`),
			tell: async ({ to: whom, text }) => { await changed('POST', `${game.path}/log`, { text: text.trim(), ...whom === 'now' ? { isForNow: true } : whom === 'news' ? {} : { piece: whom.slice('piece/'.length) } }); memory.forget('tell'); },
			giveBack: async ({ name }) => { const group = pieceOf(game, name); await changeText('PUT', `${game.path}/groups/${name}?was=${group.version}`, stateBecomes(group.text, 'ready')); await game.loadSome([`group/${name}`]); },
		},
		made: html`<div class="two"><div class="main"><div class="middle">
			<header class="hero bare" data-part="hero"><div><h1 class="h1">${its.by ? `The log of ${filters[by](game, what)}` : 'The log'}</h1><p class="q">${its.by ? html`<a class="ac" href="${to(game, 'log')}">Show all of it</a>` : 'What is being built, what comes next, and what became of the rest.'}</p></div></header>
			<div class="g3"><div class="thread">
				${only && html`<section class="top check" data-part="only"><p class="b">Only fixes for now</p><p>Nothing of a plan is given out, and whoever builds something is told not to let anything in but a fix. ${only.who ? `${only.who} said so ` : ''}${ago(only.at)}.</p>${game.isRun && html`<p class="does"><button class="btn go" data-do="only" data-on="false">Let everything go on</button></p>`}</section>`}
				<section data-part="now"><h2 class="h"><span>Being built now</span><span>${now.length || ''}</span></h2>${now.length ? html`<div class="jobs">${now.map(one => building(game, one, canSay))}</div>` : html`<p class="q">Nobody builds anything just now.</p>`}</section>
				${standing.length > 0 && html`<section data-part="standing"><h2 class="h">Goes for everybody, until it is taken back</h2>${standing.map(line => wrote(game, line, canSay))}</section>`}
				${canSay && html`<form class="asked" data-submit="tell" data-part="tell"><h2>Tell whoever builds</h2><textarea name="text" rows="3" maxlength="4000" required placeholder="What should they know?" aria-label="What they should know" data-kept="tell"></textarea><p class="does"><select name="to" aria-label="Whom to tell"><option value="news">Everybody who builds something now</option><option value="now">Everybody, until it is taken back</option>${open.filter(one => !one.closed && one.word !== 'fixed').map(one => html`<option value="piece/${one.name}">Whoever builds ${one.title}</option>`)}</select><button class="btn go">Tell them</button></p><p class="q s">Nobody is done before they have read it.</p></form>`}
				${next.length > 0 && html`<section data-part="next"><h2 class="h"><span>Can be begun</span><span>${next.length}</span></h2>${some(next.map(one => waiting(game, one)), mostWaiting, memory.isWhole)}</section>`}
				${waits.length > 0 && html`<section data-part="waits"><h2 class="h"><span>Waits for something</span><span>${waits.length}</span></h2>${some(waits.map(one => waiting(game, one)), mostWaiting, memory.isWhole)}</section>`}
				<section data-part="lines"><h2 class="h">What happened</h2>${its.by && game.log.length >= mostLoaded && html`<p class="q s">Only the newest lines of the whole log were looked through.</p>`}${lines.length ? some(byDay(game, lines, canSay), mostLines, memory.isWhole) : html`<p class="q">Nothing so far.</p>`}</section>
			</div>
			<aside class="rt" aria-label="Who builds what">
				${game.isRun && !only && html`<section class="flat pn" data-part="switch"><h2 class="h">While you play</h2><p class="q s">Nothing of a plan is given out then, and whoever builds something is told not to let anything in but a fix.</p><p class="does"><button class="btn" data-do="only" data-on="true">Only fixes for now</button></p></section>`}
				${computers(game, by === 'on' && what)}
				${game.plans.some(plan => !plan.closed) && html`<section class="flat pn" data-part="plans"><h2 class="h">Plans</h2>${game.plans.filter(plan => !plan.closed).map(plan => html`<p class="ingroup"><a class="${by === 'plan' && what === plan.name && 'b'}" href="${to(game, 'log', 'plan', plan.name)}">${plan.title}</a></p>`)}</section>`}
			</aside></div></div></div></div>`,
	};
}
