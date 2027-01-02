// What every view is put together from
import { idOf } from './counting.js';
import { html, plural } from './html.js';

/** An address in the page. */
export const to = (game, ...way) => `#/${[game.name, ...way].map(encodeURIComponent).join('/')}`;

/** The address of a bug report, or of a group of them. */
export const toOne = (game, its) => to(game, ...idOf(its).split('/'));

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

/** What a group or a report looks like in a list: the picture of the first that has one. */
export const picOf = (game, its, more = '') => { const at = (its.numbers ? its.bugs : [its]).map(bug => pictureOf(game, bug)).find(Boolean); return at ? html`<img class="pic" src="${at}" alt="" loading="lazy" ${more}>` : html`<span class="pic"></span>`; };
/** What it is called there, and what stands below that. */
export const nameOfOne = its => its.numbers ? its.title : textOf(its);
export const moreOfOne = (game, its) => its.numbers ? its.bugs.length ? html`Group of ${plural(its.bugs.length, 'report')}` : "Its reports aren't here any more" : html`${its.number} &middot; ${placeOf(game, its)}${fromOf(its)}`;

const states = { new: 'Not looked at yet', decide: 'To decide', along: 'Its group is to be decided', talking: 'With triage', discuss: 'To be talked over', untried: 'From a player, to be tried', waiting: 'Needs a yes', sorted: 'To be fixed', fixing: 'Being fixed', again: 'Not right yet', fixed: 'Fixed', closed: 'Closed' };
const tones = { decide: 'you', along: 'you', discuss: 'you', waiting: 'you', talking: 'bot', fixing: 'fixing', again: 'again', fixed: 'done', closed: 'done' };
/** How far a report is, among those of a group if there is one. It goes without saying if it is that because the group is as far as it is. */
export const stateIn = (bug, group) => bug.state !== (group?.state === 'decide' ? 'along' : group?.state) && stateOf(bug);

/** Whether there is nothing more to do about it. A group that is fixed is still to be looked at. */
export const isDone = its => its.state === 'closed' || (its.state === 'fixed' && !its.numbers);
export const nameOfState = state => states[state];
export const stateOf = bug => html`<span class="st ${tones[bug.state]}">${bug.first ? `Stood for by ${bug.first.number}` : states[bug.state]}</span>`;
