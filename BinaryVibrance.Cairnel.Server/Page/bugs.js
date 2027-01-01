// Bug reports: all of them, and one
import { change } from './asking.js';
import { isAbout, time } from './counting.js';
import { dated, html, plural, size } from './html.js';
import { row, to } from './parts.js';

const states = { new: 'Not sorted', discuss: 'Needs discussion', untried: 'From a player, not tried yet', waiting: 'Requires confirmation', sorted: 'Sorted', fixing: 'Being fixed', fixed: 'Fixed' };
const outcomes = { seen: 'It happened again', notSeen: "It didn't happen", unclear: "That can't be told by trying it" };
const isPicture = file => /\.(png|jpe?g|webp)$/i.test(file.name);
const which = { open: 'Open', discuss: 'To discuss', waiting: 'To confirm', fixed: 'Fixed', all: 'All' };
// Which of them each choice shows
const isOne = { open: bug => bug.state !== 'fixed', discuss: bug => bug.state === 'discuss', waiting: bug => bug.state === 'waiting' || bug.state === 'untried', fixed: bug => bug.state === 'fixed', all: () => true };

const fileOf = (game, bug, i) => `${game.path}/bugs/${bug.number}/files/${i + 1}`;
const pictureOf = (game, bug) => { const i = bug.files.findIndex(isPicture); return i < 0 ? null : fileOf(game, bug, i); };
const textOf = bug => bug.bug.text || (bug.bug.isCrash ? 'It crashed' : 'Nothing written');
const stateOf = bug => html`<span class="state ${bug.state}">${states[bug.state]}</span>`;
const pinOf = (bug, isIt = false) => ({ place: bug.place, floor: bug.floor, title: `${bug.number}`, tip: textOf(bug).slice(0, 90), to: `bug/${bug.number}`, around: `bugs/open/${encodeURIComponent(bug.piece)}`, isIt });

function bugRow(game, bug) {
	const picture = pictureOf(game, bug);
	return html`<a class="row bug" href="${to(game, 'bug', bug.number)}">${picture ? html`<img src="${picture}" alt="" loading="lazy">` : html`<span class="nothing"></span>`}<span><span class="text">${textOf(bug)}</span><span class="more">${stateOf(bug)} &middot; ${bug.number}${bug.piece && html` &middot; ${game.known.nameOfPiece(bug.piece)}`}</span>${bug.sorting?.tags.length > 0 && html`<span class="more tags">${bug.sorting.tags.map(tag => html`<i>${tag}</i>`)}</span>`}</span></a>`;
}

export function bugs(game, [shows = 'open', words = '']) {
	const lots = Object.fromEntries(Object.entries(isOne).map(([id, is]) => [id, game.bugs.filter(is)]));
	const fresh = lots.open.filter(bug => bug.state === 'new').length, shown = lots[shows] ?? lots.open;
	const where = (id, text) => to(game, 'bugs', ...text ? [id, text] : id === 'open' ? [] : [id]);
	const listed = text => {
		const some = text.trim() ? shown.filter(bug => isAbout(game.known, bug, text.trim())) : shown;
		const pins = some.filter(bug => bug.place).map(bug => pinOf(bug));
		return { made: html`${some.map(bug => bugRow(game, bug))}${!some.length && html`<p class="sum">${text.trim() ? 'None of these are about that.' : 'None so far.'}</p>`}`, pins };
	};
	const { made, pins } = listed(words);
	return {
		title: 'Bug reports', layer: { pins }, look: pins.map(pin => pin.place), closest: 190, floor: pins[0]?.floor,
		made: html`<h2>Bug reports</h2><p class="sum">${lots.open.length ? `${lots.open.length} ${lots.open.length === 1 ? 'is' : 'are'} open, and ${fresh || 'none'} of them not sorted yet.` : 'None are open.'} New ones turn up here by themselves.</p>
			<div class="pick">${Object.entries(which).filter(([id]) => shows === id || !(id === 'waiting' || id === 'discuss') || lots[id].length).map(([id, name]) => html`<a href="${where(id, words)}" ${id === shows && html`aria-current="true"`}>${name}${(id === 'waiting' || id === 'discuss') && ` ${lots[id].length}`}</a>`)}</div>
			<input class="search" type="search" data-typed placeholder="What are they about?" aria-label="What they are about" value="${words}" autocomplete="off">
			<div class="rows" id="listed">${made}</div>`,
		typed: text => ({ ...listed(text), where: where(shows, text.trim()) }),
	};
}

function evidenceOf(game, bug) {
	return (bug.evidence ?? []).map(({ when, by, finding, files }, k) => {
		const at = i => `${game.path}/bugs/${bug.number}/evidence/${k + 1}/files/${i + 1}`;
		return html`<section class="evidence"><p><b>${outcomes[finding.outcome]}</b> <span class="small">${by ? `${by}, ` : ''}${dated(when)}</span></p><p class="long">${finding.text}</p>
			${files.map((file, i) => isPicture(file) ? html`<a href="${at(i)}" target="_blank" rel="noopener"><img src="${at(i)}" alt="${file.name}" loading="lazy"></a>` : html`<a class="plain" href="${at(i)}" download>${file.name}, ${size(file.length)}</a>`)}</section>`;
	}).reverse();
}

// What is said of whose word it is, and what can be done about it
function asked(game, bug) {
	const isToDiscuss = !!bug.sorting?.isToDiscuss;
	const talk = game.isSorted && html`<button class="plain" data-do="discuss">${isToDiscuss ? 'It has been discussed' : 'Needs discussion'}</button>`;
	if (bug.isVouchedFor) return html`${bug.confirmed && html`<p class="small">${bug.confirmed.by ?? 'Whoever has the server'} confirmed it on ${dated(bug.confirmed.when)}.</p>`}${talk && html`<p class="does">${talk}</p>`}`;
	return html`<div class="asked"><p>${bug.sender ? 'A player sent this. ' : 'It came before reports said whose they are. '}Nothing is changed for it until ${game.isRun ? 'you confirm' : 'whoever runs the game confirms'} it.</p>
		${game.isSorted && html`<p class="does">${game.isRun && html`<button class="main" data-do="confirm">Confirm</button>`}${talk}<button class="plain" data-do="drop" data-sure="Yes, throw it away">Throw away</button></p>`}</div>`;
}

// What whoever sorts them wrote about it
function sortingOf(game, bug) {
	const { tags = [], note } = bug.sorting ?? {};
	return html`${tags.length > 0 && html`<p class="tags">${tags.map(tag => html`<a href="${to(game, 'bugs', 'all', tag)}">${tag}</a>`)}</p>`}
		${note && html`<h3>What is known about it</h3><p class="long">${note}</p>`}
		${game.isSorted && html`<details class="sent"><summary>${tags.length || note ? 'Change the tags and the note' : 'Add tags or a note'}</summary><form data-submit="sort"><input name="tags" maxlength="2400" value="${tags.join(', ')}" placeholder="Tags, with commas between them" aria-label="Tags, with commas between them" autocomplete="off"><textarea name="note" rows="6" maxlength="50000" placeholder="What is known about it, and what there is to settle" aria-label="Note">${note}</textarea><button class="plain">Save</button></form></details>`}`;
}

export function bug(game, [number]) {
	const i = game.bugs.findIndex(one => one.number === +number), its = game.bugs[i];
	if (!its) return { title: `Report ${number}`, made: html`<h2>Report ${number} isn't here any more</h2><p class="sum">It has been dealt with.</p>` };
	const { bug: said, files } = its;
	const next = (one, name, arrow) => one ? html`<a href="${to(game, 'bug', one.number)}" aria-label="${name}" data-stays>${arrow}</a>` : html`<span aria-hidden="true">${arrow}</span>`;
	const beside = game.bugs.filter(one => one !== its && one.groups.some(group => its.groups.includes(group)));
	const evidence = evidenceOf(game, its);
	const way = its.in && (said.time == null ? to(game, 'session', its.in.number) : to(game, 'session', its.in.number, said.time));
	// The whole piece, if that is all that it says
	const around = game.known.pieces.get(its.piece), look = its.place ? [its.place] : around && [[around.x, around.y], [around.x + around.width, around.y + around.height]];
	const rest = files.map((file, k) => [file, k]).filter(([file]) => file.length > 0);
	return {
		title: `Report ${number}`, floor: its.floor, look, closest: 290, picture: pictureOf(game, its), layer: { pins: its.place ? [pinOf(its, true)] : [], piece: its.place ? undefined : its.piece },
		made: html`<p class="small"><span class="near">${next(game.bugs[i - 1], 'Newer', '↑')}${next(game.bugs[i + 1], 'Older', '↓')}</span>${stateOf(its)} &middot; Report ${number}</p>
			<p class="said">${textOf(its)}</p>
			${asked(game, its)}
			${sortingOf(game, its)}
			${evidence.length > 0 && html`<h3>When it was tried</h3>${evidence}`}
			<h3>Where and when</h3>${row(its.piece && game.known.pieces.has(its.piece) ? to(game, 'piece', its.piece) : null, its.piece ? game.known.nameOfPiece(its.piece) : "It doesn't say where", '', html`${dated(said.made)}, on version <code>${said.version}</code>`)}
			${way && row(way, said.time == null ? 'The session that it was made in' : 'The way they went until then', '', said.time == null ? '' : `Reported ${time(said.time)} into their session`)}
			${beside.length > 0 && html`<h3>Sorted with it</h3>${beside.map(one => bugRow(game, one))}`}
			${Object.keys(said.about ?? {}).length > 0 && html`<details class="sent"><summary>Everything that the game sent along</summary><dl>${Object.entries(said.about).map(([name, value]) => html`<div><dt>${name}</dt><dd class="long">${value || '–'}</dd></div>`)}</dl></details>`}
			${rest.length > 0 && html`<h3>${plural(rest.length, 'file')}</h3><p class="files">${rest.map(([file, k]) => html`<a class="plain" href="${fileOf(game, its, k)}" download="${number}-${file.name}">${file.name}, ${size(file.length)}</a> `)}</p>`}`,
		does: {
			discuss: async () => { await change('PATCH', `${game.path}/bugs/${number}/sorting`, { isToDiscuss: !its.sorting?.isToDiscuss }); await game.loadBugs(); },
			sort: async ({ tags, note }) => { await change('PATCH', `${game.path}/bugs/${number}/sorting`, { tags: tags.split(',').map(tag => tag.trim()).filter(Boolean), note }); await game.loadBugs(); },
			confirm: async () => { await change('PUT', `${game.path}/bugs/${number}/confirmed`); await game.loadBugs(); },
			drop: async () => { await change('DELETE', `${game.path}/bugs/${number}`); await game.loadBugs(); return to(game, 'bugs'); },
		},
	};
}
