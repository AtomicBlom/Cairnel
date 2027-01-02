// What every view is put together from
import { idOf, placesOf, sumOfPlan, textOfParts } from './counting.js';
import { day, html, plural } from './html.js';
import { notes } from './markdown.js';

/** An address in the page. */
export const to = (game, ...way) => `#/${[game.name, ...way].map(encodeURIComponent).join('/')}`;

/** The address of a bug report, or of a group of them, a question or a plan. */
export const toOne = (game, its) => to(game, ...idOf(its).split('/'));

/** The address of a page of what is settled, or of a part of a plan, by its name. */
export const toPage = (game, name) => to(game, ...name.includes('/') ? ['plan', ...name.split('/')] : ['settled', name]);
export const titleOfPage = (game, name) => game.pageOf(name)?.title ?? name;

export const people = n => plural(n, 'player');

/**
 * A line of a list, which goes somewhere if it can.
 * @param bar how long its bar is, from 0 to 1, if it has one
 */
export function row(where, name, num = '', more = '', bar = null, tone = '') {
	const inside = html`<span class="top-line"><span class="name">${name}</span><span class="num">${num}</span></span>${more && html`<span class="more">${more}</span>`}${bar != null && html`<span class="bar ${tone}" data-width="${Math.max(0, Math.min(1, bar)) * 100}"></span>`}`;
	return where ? html`<a class="row" href="${where}">${inside}</a>` : html`<div class="row">${inside}</div>`;
}

/** The first of a list, or as many from somewhere in it, and a way to have the rest. */
export const some = (rows, most, isWhole, from = 0) => html`${isWhole ? rows : rows.slice(from, from + most)}${!isWhole && rows.length > most && html`<button class="btn" data-all>Show all ${rows.length}</button>`}`;

export const face = name => html`<span class="face" aria-hidden="true">${name.replace(/[^a-z0-9]/gi, '').slice(0, 2).toUpperCase()}</span>`;

export const select = (label, name, value, options, more = '') => html`<select aria-label="${label}" name="${name}" ${more}>${options.map(([id, title]) => html`<option value="${id}" ${id === value && html`selected`}>${title}</option>`)}</select>`;

/** Who played. Nobody is taken for whoever is looking. */
export const whose = session => session.isOurs ? 'Us' : `Player ${session.player.slice(0, 4)}`;

// What can be said of a bug report in short

export const isPicture = file => /\.(png|jpe?g|webp)$/i.test(file.name);
export const fileOf = (game, bug, i) => `${game.path}/bugs/${bug.number}/files/${i + 1}`;
export const pictureOf = (game, bug) => { const i = bug.files.findIndex(isPicture); return i < 0 ? null : fileOf(game, bug, i); };

const writtenOf = bug => [bug.bug.text, ...(bug.bug.marks ?? []).map(mark => mark.text)].filter(Boolean).join('\n');
export const textOf = bug => writtenOf(bug) || (bug.bug.isCrash ? 'It crashed' : 'Nothing written');

// What a program can report, in a few words, in a sentence, and for the button that says yes to it
const kinds = {
	fault: { by: 'found by', says: who => `${who} found this.`, yes: 'Have it put right', waits: 'A program found it, and needs your word.' },
	request: { by: 'asked for, says', says: who => `${who} says that whoever runs the game asked for this.`, yes: 'It was asked for', waits: 'A program says that this was asked for. Say whether it was.' },
	recommendation: { by: 'recommended by', says: who => `Nothing is wrong, but ${who.replace(/^A/, 'a')} recommends this.`, yes: 'Have it done', waits: 'A program recommends it, and needs your word.' },
};

/** What a program says that it reports, or undefined if it isn't from one. */
export const kindOf = bug => bug.sender?.isProgram ? kinds[bug.bug.kind ?? 'fault'] : undefined;

/** Who reported it, as far as the server can tell. */
export const fromOf = bug => bug.sender?.isTrusted ? 'from us' : bug.sender?.isProgram ? `${kindOf(bug).by} a program${bug.bug.as ? ` (${bug.bug.as})` : ''}` : bug.in && !bug.in.isOurs ? `from ${whose(bug.in)}` : bug.sender ? 'from a player' : 'from before that was written down';

/** Where it was, if it says, and a dot after that. */
export const placeOf = (game, bug) => bug.piece && html`${game.known.nameOfPiece(bug.piece)} &middot; `;

/** The bug reports that it is about: those of a group or a question, or itself. */
export const bugsOf = its => its.bugs ?? [its];

/** What a group, a question or a report looks like in a list: the picture of the first that has one. */
export const picOf = (game, its, more = '') => { const at = bugsOf(its).map(bug => pictureOf(game, bug)).find(Boolean); return at ? html`<img class="pic" src="${at}" alt="" loading="lazy" ${more}>` : html`<span class="pic"></span>`; };
/** What it is called there, and what stands below that. */
export const nameOfOne = its => its.title ?? textOf(its);
export const moreOfOne = (game, its) => its.isPlan ? howFarIs(its) : its.isQuestion ? html`${its.plan && html`Part ${its.nth} of ${its.plan.title} &middot; `}Question ${its.number}${its.bugs.length > 0 && html` &middot; ${plural(its.bugs.length, 'report')}`}${its.holds.length > 0 && html` &middot; ${its.holds.length === 1 ? 'another waits' : `${its.holds.length} others wait`} for it`}` : its.numbers ? its.bugs.length ? html`Group of ${plural(its.bugs.length, 'report')}` : "Its reports aren't here any more" : html`${its.number} &middot; ${placeOf(game, its)}${fromOf(its)}`;

/** How far a plan is, in a few words. */
export function howFarIs(plan) {
	const { all, agreed, built } = sumOfPlan(plan);
	return `Plan of ${plural(all, 'part')}${all ? `, ${agreed === all ? 'all' : agreed || 'none'} agreed` : ''}${built ? `, ${built === all ? 'all' : built} in the game` : ''}`;
}

const states = { new: 'Not looked at yet', decide: 'To decide', along: 'Its group is to be decided', asked: 'Its question is open', later: 'Put off', talking: 'With triage', discuss: 'To be talked over', untried: 'From a player, to be tried', waiting: 'Needs a yes', sorted: 'To be fixed', fixing: 'Being fixed', again: 'Not right yet', fixed: 'Fixed', closed: 'Closed' };
const tones = { decide: 'you', along: 'you', asked: 'you', discuss: 'you', waiting: 'you', talking: 'bot', fixing: 'fixing', again: 'again', fixed: 'done', closed: 'done' };
// What stands in a sentence as it is written, without what only says how it looks
const plain = text => text.replace(/^\n+/, '').replace(/\n{2,}/g, '\n').replace(/^#{1,6}\s+/gm, '').replace(pictures, (_, name) => `(A picture${name && `: ${name}`})`).replace(/\*\*|__|~~|`/g, '');
const pictures = /!\[([^\[\]]*)\]\(picture:[0-9a-f]{64}\)/g;

/** What would be or was different about a page of what is settled. */
export const differenceOf = (game, { name, title, titleWas, parts, goesBy }) => {
	const isNew = parts.every(part => part.is === 'comes'), shown = parts.filter(part => part.is === 'comes').flatMap(part => part.text.match(pictures) ?? []);
	return html`<div class="diff"><p class="h"><a href="${toPage(game, name)}">${title ?? titleOfPage(game, name)}</a><span>${isNew && 'New'}</span></p>${title && titleWas && html`<p class="q s">It was called ${titleWas} until then.</p>`}
		${isNew ? html`<div class="new">${notes(textOfParts(parts))}</div>` : placesOf(parts).map(place => html`<p class="place">${place.map(({ is, text }) => is === 'goes' ? html`<del>${plain(text)}</del>` : is === 'comes' ? html`<ins>${plain(text)}</ins>` : plain(text))}</p>`)}${!isNew && shown.length > 0 && notes(shown.join('\n\n'))}
		${goesBy && html`<p class="q s">${goesBy.length ? html`It rests on ${goesBy.map((other, i) => html`${i > 0 && ', '}${titleOfPage(game, other)}`)}.` : 'It rests on nothing else.'}</p>`}</div>`;
};

/** All that a yes changes: each page, and whatever else is different from any other decision, as that can't be seen in the pages. */
export const changesOf = (game, { pages, isSlip, on }) => html`${isSlip && html`<p class="q s">This only puts a slip of the pen right. It counts as no decision, so nothing is overturned by it or has to be built for it.</p>`}${on && html`<p class="q s">It was settled on ${day(`${on}T12:00`)} already, and is only written down here.</p>`}${pages.map(page => differenceOf(game, page))}`;

/** How far a report is, among those of a group if there is one. It goes without saying if it is that because the group is as far as it is. */
export const stateIn = (bug, group) => bug.state !== (group?.state === 'decide' ? 'along' : group?.state) && stateOf(bug);

/** Whether there is nothing more to do about it. A group that is fixed is still to be looked at. */
export const isDone = its => its.state === 'closed' || (its.state === 'fixed' && !its.numbers);
export const nameOfState = state => states[state];
export const stateOf = bug => html`<span class="st ${tones[bug.state]}">${bug.first ? `Stood for by ${bug.first.number}` : states[bug.state]}</span>`;
