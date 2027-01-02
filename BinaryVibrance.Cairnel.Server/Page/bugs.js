// All bug reports, in a list and on the map
import { doneAt, isAbout } from './counting.js';
import { html } from './html.js';
import { fromOf, nameOfState, pictureOf, placeOf, stateOf, textOf, to } from './parts.js';

const isDone = bug => bug.state === 'fixed' || bug.state === 'closed';
const main = { open: 'Open', done: 'Done', all: 'All' };
const between = ['decide', 'discuss', 'waiting', 'talking', 'new', 'untried', 'sorted', 'fixing', 'again'];
const mostNear = 8;
// Those that are done with by when they were, so that what was fixed today can be gone through
const inTurn = bugs => bugs.every(isDone) ? bugs.toSorted((a, b) => doneAt(a) < doneAt(b) ? 1 : doneAt(a) > doneAt(b) ? -1 : 0) : bugs;

/** It and all that are the same as it. */
const withSame = bug => [bug, ...bug.same];
export const pinOf = (bug, isIt = false) => ({ place: bug.place, time: bug.bug.time, floor: bug.floor, title: `${bug.number}`, tip: textOf(bug).slice(0, 90), to: `bug/${bug.number}`, around: `bugs/open/${encodeURIComponent(bug.piece)}`, isIt });

function bugRow(game, bug) {
	const picture = pictureOf(game, bug);
	return html`<a class="bug" href="${to(game, 'bug', bug.number)}">${picture ? html`<img class="pic" src="${picture}" alt="" loading="lazy">` : html`<span class="pic"></span>`}<span><span class="cl">${textOf(bug)}</span><span class="q s">${stateOf(bug)} ${bug.number} &middot; ${placeOf(game, bug)}${fromOf(bug)}${bug.same.length > 0 && html` &middot; reported ${bug.same.length + 1} times`}</span></span></a>`;
}

export function bugs(game, [shows = 'open', words = '']) {
	// One that is the same as another is only among all of them, as the other stands for it
	const lots = { all: game.bugs, done: inTurn(game.bugs.filter(bug => isDone(bug) && !bug.first)), open: game.bugs.filter(bug => !isDone(bug) && !bug.first) };
	for (const state of between) lots[state] = lots.open.filter(bug => bug.state === state);
	const shown = lots[shows] ?? lots.open;
	const where = (id, text) => to(game, 'bugs', ...text ? [id, text] : id === 'open' ? [] : [id]);
	const listed = text => {
		const some = text.trim() ? shown.filter(bug => withSame(bug).some(one => isAbout(game.known, one, text.trim()))) : shown;
		const pins = [...new Set(some.flatMap(withSame))].filter(bug => bug.place).map(bug => pinOf(bug));
		return { made: html`${some.map(bug => bugRow(game, bug))}${!some.length && html`<p class="q">${text.trim() ? 'None of these are about that.' : 'None so far.'}</p>`}`, pins };
	};
	const { made, pins } = listed(words);
	return {
		title: 'Reports', layer: { pins }, look: shown === lots.open && !words ? null : pins.map(pin => pin.place), closest: 190, floor: pins[0]?.floor,
		made: html`<h1 class="h1">Reports</h1>
			<div class="seg">${Object.entries(main).map(([id, name]) => html`<a href="${where(id, words)}" ${id === shows && html`aria-current="true"`}>${name}${id !== 'all' && ` ${lots[id].length}`}</a>`)}</div>
			<p class="tags">${between.filter(state => lots[state].length || state === shows).map(state => html`<a class="chip" href="${where(state, words)}" ${state === shows && html`aria-current="true"`}>${nameOfState(state)} ${lots[state].length}</a>`)}</p>
			<input class="search" type="search" data-typed placeholder="What are they about?" aria-label="What they are about" value="${words}" autocomplete="off">
			<div class="bugs" id="listed">${made}</div>`,
		typed: text => ({ ...listed(text), where: where(shows, text.trim()) }),
	};
}

/** One bug report on the map, with what else is open near it. */
export function where(game, [number]) {
	const its = game.bugs.find(one => one.number === +number);
	if (!its) return { title: `Report ${number}`, made: html`<h1 class="h1">Report ${number} isn't here any more</h1>` };
	const same = new Set(withSame(its.first ?? its)), others = game.bugs.filter(one => one !== its && (!isDone(one) || same.has(one)));
	const here = others.filter(one => one.piece && one.piece === its.piece);
	const far = one => Math.hypot(one.place[0] - its.place[0], one.place[1] - its.place[1]);
	const near = its.place ? others.filter(one => one.place && one.floor === its.floor && !here.includes(one)).sort((a, b) => far(a) - far(b)).slice(0, mostNear) : [];
	// The whole piece, if that is all that it says
	const around = game.known.pieces.get(its.piece), look = its.place ? [its.place] : around && [[around.x, around.y], [around.x + around.width, around.y + around.height]];
	return {
		title: `Where report ${number} was`, floor: its.floor, look, closest: 290,
		layer: { pins: [...its.place ? [pinOf(its, true)] : [], ...others.filter(one => one.place).map(one => pinOf(one))], piece: its.place ? undefined : its.piece },
		made: html`<h1 class="h1">${its.piece ? game.known.nameOfPiece(its.piece) : `Report ${number}`}</h1><p class="q">Where report ${number} was, and smaller the others that are open.</p>
			<div class="bugs">${bugRow(game, its)}</div>${here.length > 0 && html`<h3>Also reported here</h3><div class="bugs">${here.map(one => bugRow(game, one))}</div>`}${near.length > 0 && html`<h3>The nearest others</h3><div class="bugs">${near.map(one => bugRow(game, one))}</div>`}`,
	};
}
