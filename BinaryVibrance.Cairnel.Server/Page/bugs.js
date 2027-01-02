// All bug reports, in a list and on the map
import { doneAt, emptyOf, isAbout, isAll } from './counting.js';
import { html, plural } from './html.js';
import { fromOf, isDone, nameOfState, picOf, placeOf, stateIn, stateOf, textOf, to, toOne } from './parts.js';

const main = { open: 'Open', done: 'Done', all: 'All' };
const between = ['decide', 'along', 'asked', 'discuss', 'waiting', 'talking', 'new', 'untried', 'sorted', 'fixing', 'again'];
const mostNear = 8;

// Those that are done with by when they were, so that what was fixed today can be gone through
const inTurn = bugs => bugs.every(isDone) ? bugs.toSorted((a, b) => doneAt(a) < doneAt(b) ? 1 : doneAt(a) > doneAt(b) ? -1 : 0) : bugs;

/** It and all that are the same as it. */
const withSame = bug => [bug, ...bug.same];
export const pinOf = (bug, isIt = false) => ({ place: bug.place, time: bug.bug.time, floor: bug.floor, title: `${bug.number}`, tip: textOf(bug).slice(0, 90), to: `bug/${bug.number}`, around: `bugs/open/${encodeURIComponent(bug.piece)}`, isIt });

function bugRow(game, bug, group) {
	return html`<a class="bug" href="${toOne(game, bug)}">${picOf(game, bug)}<span><span class="cl">${textOf(bug)}</span><span class="q s">${stateIn(bug, group)} ${bug.number} &middot; ${placeOf(game, bug)}${fromOf(bug)}${bug.same.length > 0 && html` &middot; reported ${bug.same.length + 1} times`}</span></span></a>`;
}

/** A group, with those of its bug reports that are shown. */
const groupBox = (game, group, some) => html`<section class="lump"><header><a class="b" href="${toOne(game, group)}">${group.title}</a><p class="q s">${stateOf(group)}${group.state === 'sorted' && group.piece?.waits && html`<span>Waits for something</span>`}<span>${group.bugs.length ? html`${some.length < group.bugs.length ? `${some.length} of ` : ''}${plural(group.bugs.length, 'report')}` : "Its reports aren't here any more"}</span>${some.some(bug => bug.place) && html`<a class="ac" href="${to(game, 'where', 'group', group.name)}">On the map</a>`}</p></header>${some.map(bug => bugRow(game, bug, group))}</section>`;

// Those that wait for somebody come first
const inOrder = groups => groups.toSorted((a, b) => turnOf(a) - turnOf(b));
const turnOf = ({ state }) => ['decide', 'talking'].includes(state) ? state === 'decide' ? 0 : 1 : 2;

/** Those that are fixed together in one box, and the others after that. One that is in several is in the first of them. */
export function inGroups(some, empty = []) {
	const by = new Map(empty.map(group => [group, []])), alone = [];
	for (const bug of some) {
		const [group] = inOrder(bug.groups.filter(one => !one.closed));
		if (!group) alone.push(bug); else if (by.has(group)) by.get(group).push(bug); else by.set(group, [bug]);
	}
	return { lumps: inOrder([...by.keys()]).map(group => [group, by.get(group)]), alone };
}

/** @param empty the groups that have no reports any more, which would be nowhere otherwise */
function lumped(game, some, empty) {
	const { lumps, alone } = inGroups(some, empty);
	if (!lumps.length) return alone.map(bug => bugRow(game, bug));
	return html`<h2 class="h"><span>In groups</span><span>${plural(some.length - alone.length, 'report')}</span></h2>${lumps.map(([group, its]) => groupBox(game, group, its))}${alone.length > 0 && html`<h2 class="h"><span>By themselves</span><span>${plural(alone.length, 'report')}</span></h2>${alone.map(bug => bugRow(game, bug))}`}`;
}

export function bugs(game, [shows = 'open', words = '']) {
	// One that is the same as another is only among all of them, as the other stands for it
	const lots = { all: game.bugs, done: inTurn(game.bugs.filter(bug => isDone(bug) && !bug.first)), open: game.bugs.filter(bug => !isDone(bug) && !bug.first) };
	for (const state of between) lots[state] = lots.open.filter(bug => bug.state === state);
	const shown = lots[shows] ?? lots.open, empty = (state = shows) => emptyOf(game).filter(group => state === 'all' || (state === 'done' ? isDone(group) : state in main || !(state in lots) ? !isDone(group) : group.state === state));
	const where = (id, text) => to(game, 'bugs', ...text ? [id, text] : id === 'open' ? [] : [id]);
	const listed = text => {
		const some = text.trim() ? shown.filter(bug => withSame(bug).some(one => isAbout(game.known, one, text.trim()))) : shown;
		const also = empty().filter(group => !text.trim() || isAll(`${group.title}\n${group.note}`, text.trim()));
		const pins = [...new Set(some.flatMap(withSame))].filter(bug => bug.place).map(bug => pinOf(bug));
		return { made: html`${shown === lots.done || shown === lots.all ? html`${some.map(bug => bugRow(game, bug))}${also.map(group => groupBox(game, group, []))}` : lumped(game, some, also)}${!some.length && !also.length && html`<p class="q">${text.trim() ? 'None of these are about that.' : 'None so far.'}</p>`}`, pins };
	};
	const { made, pins } = listed(words);
	return {
		title: 'Reports', layer: { pins }, look: shown === lots.open && !words ? null : pins.map(pin => pin.place), closest: 190, floor: pins[0]?.floor,
		made: html`<h1 class="h1">Reports</h1>
			<div class="seg">${Object.entries(main).map(([id, name]) => html`<a href="${where(id, words)}" ${id === shows && html`aria-current="true"`}>${name}${id !== 'all' && ` ${lots[id].length}`}</a>`)}</div>
			<p class="tags">${between.map(state => [state, lots[state].length + empty(state).length]).filter(([state, n]) => n || state === shows).map(([state, n]) => html`<a class="chip" href="${where(state, words)}" ${state === shows && html`aria-current="true"`}>${nameOfState(state)} ${n}</a>`)}</p>
			<input class="search" type="search" data-typed placeholder="What are they about?" aria-label="What they are about" value="${words}" autocomplete="off">
			<div class="bugs" id="listed">${made}</div>`,
		typed: text => ({ ...listed(text), where: where(shows, text.trim()) }),
	};
}

/** Which of some places to join with which, so that all of them hang together by lines that are as short as can be. */
export function joined([first, ...rest]) {
	const there = [first], lines = [];
	const far = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1]);
	while (rest.length) {
		const [from, to] = there.flatMap(from => rest.map(to => [from, to])).reduce((near, pair) => far(...pair) < far(...near) ? pair : near);
		lines.push([from, to]);
		there.push(to);
		rest.splice(rest.indexOf(to), 1);
	}
	return lines;
}

/** All of a group on the map, joined up, and the others that are open. */
function whereGroup(game, name) {
	const group = game.groups.find(one => one.name === name);
	if (!group) return { title: 'A group', made: html`<h1 class="h1">That group isn't here any more</h1>` };
	const its = group.bugs.filter(one => one.place), others = game.bugs.filter(one => one.place && !isDone(one) && !group.bugs.includes(one));
	// Nobody looks at two floors at once, so it begins on the one that most of them are on
	const byFloor = [...Map.groupBy(its, one => one.floor)].sort((a, b) => b[1].length - a[1].length), [floor, here] = byFloor[0] ?? [undefined, []];
	return {
		title: group.title, floor, look: here.map(one => one.place), closest: 290,
		layer: { pins: [...its.map(one => pinOf(one, true)), ...others.map(one => pinOf(one))], joined: byFloor.flatMap(([on, some]) => joined(some.map(one => one.place)).map(line => ({ line, floor: on }))) },
		made: html`<h1 class="h1"><a href="${toOne(game, group)}">${group.title}</a></h1><p class="q">Where its reports were made, joined up, and smaller the others that are open.</p><div class="bugs">${group.bugs.map(bug => bugRow(game, bug))}</div>`,
	};
}

/** One bug report on the map, with what else is open near it, or a group of them. */
export function where(game, [number, name]) {
	if (number === 'group') return whereGroup(game, name);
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
