// What every view is put together from
import { html, plural } from './html.js';

/** An address in the page. */
export const to = (game, ...way) => `#/${[game.name, ...way].map(encodeURIComponent).join('/')}`;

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

/** Who reported it, as far as the server can tell. */
export const fromOf = bug => bug.sender?.isTrusted ? 'from us' : bug.sender?.isProgram ? `found by a program${bug.bug.as ? ` (${bug.bug.as})` : ''}` : bug.in && !bug.in.isOurs ? `from ${whose(bug.in)}` : bug.sender ? 'from a player' : 'from before that was written down';

/** Where it was, if it says, and a dot after that. */
export const placeOf = (game, bug) => bug.piece && html`${game.known.nameOfPiece(bug.piece)} &middot; `;

const states = { new: 'Not looked at yet', decide: 'To decide', talking: 'With triage', discuss: 'To be talked over', untried: 'From a player, to be tried', waiting: 'Needs a yes', sorted: 'To be fixed', fixing: 'Being fixed', again: 'Not right yet', fixed: 'Fixed', closed: 'Closed' };
const tones = { decide: 'you', discuss: 'you', waiting: 'you', talking: 'bot', fixing: 'fixing', again: 'again', fixed: 'done', closed: 'done' };
export const nameOfState = state => states[state];
export const stateOf = bug => html`<span class="st ${tones[bug.state]}">${bug.first ? `Stood for by ${bug.first.number}` : states[bug.state]}</span>`;
