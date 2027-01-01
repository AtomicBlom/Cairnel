// Bug reports: all of them, and one
import { change } from './asking.js';
import { doneAt, fixOf, historyOf, isAbout, time } from './counting.js';
import { dated, html, plural, size } from './html.js';
import { notes } from './markdown.js';
import { row, to } from './parts.js';

const states = { new: 'Not sorted', discuss: 'Needs discussion', untried: 'From a player, not tried yet', waiting: 'Requires confirmation', sorted: 'Sorted', fixing: 'Being fixed', again: 'Not right yet', fixed: 'Fixed', closed: 'Closed' };
const outcomes = { seen: 'It happened again', notSeen: "It didn't happen", unclear: "That can't be told by trying it", fixed: 'Fixed' };
const isPicture = file => /\.(png|jpe?g|webp)$/i.test(file.name), isFilm = file => /\.(mp4|m4v|webm)$/i.test(file.name), isSound = file => /\.(mp3|ogg|oga|opus|wav|flac|m4a)$/i.test(file.name);
const which = { open: 'Open', discuss: 'To discuss', waiting: 'To confirm', done: 'Done', all: 'All' };
// Which of them each choice shows. One that is the same as another is only among all of them, as the other stands for it
const isDone = bug => bug.state === 'fixed' || bug.state === 'closed';
const isOne = { open: bug => !isDone(bug), discuss: bug => bug.state === 'discuss', waiting: bug => bug.state === 'waiting' || bug.state === 'untried', done: isDone, all: () => true };
// Those that are done with by when they were, so that what was fixed today can be gone through
const inTurn = bugs => bugs.every(isDone) ? bugs.toSorted((a, b) => doneAt(a) < doneAt(b) ? 1 : doneAt(a) > doneAt(b) ? -1 : 0) : bugs;

const fileOf = (game, bug, i) => `${game.path}/bugs/${bug.number}/files/${i + 1}`;
const pictureOf = (game, bug) => { const i = bug.files.findIndex(isPicture); return i < 0 ? null : fileOf(game, bug, i); };
const writtenOf = bug => [bug.bug.text, ...(bug.bug.marks ?? []).map(mark => mark.text)].filter(Boolean).join('\n');
const textOf = bug => writtenOf(bug) || (bug.bug.isCrash ? 'It crashed' : 'Nothing written');
const stateOf = bug => html`<span class="state ${bug.state}">${bug.first ? `The same as ${bug.first.number}` : states[bug.state]}</span>`;
/** It and all that are the same as it. */
const withSame = bug => [bug, ...bug.same];
export const pinOf = (bug, isIt = false) => ({ place: bug.place, time: bug.bug.time, floor: bug.floor, title: `${bug.number}`, tip: textOf(bug).slice(0, 90), to: `bug/${bug.number}`, around: `bugs/open/${encodeURIComponent(bug.piece)}`, isIt });

function bugRow(game, bug) {
	const picture = pictureOf(game, bug);
	return html`<a class="row bug" href="${to(game, 'bug', bug.number)}">${picture ? html`<img src="${picture}" alt="" loading="lazy">` : html`<span class="nothing"></span>`}<span><span class="text">${textOf(bug)}</span><span class="more">${stateOf(bug)} &middot; ${bug.number}${bug.same.length > 0 && html` &middot; reported ${plural(bug.same.length + 1, 'time')}`}${bug.piece && html` &middot; ${game.known.nameOfPiece(bug.piece)}`}</span>${bug.sorting?.tags.length > 0 && html`<span class="more tags">${bug.sorting.tags.map(tag => html`<i>${tag}</i>`)}</span>`}</span></a>`;
}

export function bugs(game, [shows = 'open', words = '']) {
	const lots = Object.fromEntries(Object.entries(isOne).map(([id, is]) => [id, inTurn(game.bugs.filter(bug => is(bug) && (!bug.first || id === 'all')))]));
	const fresh = lots.open.filter(bug => bug.state === 'new').length, shown = lots[shows] ?? lots.open;
	const where = (id, text) => to(game, 'bugs', ...text ? [id, text] : id === 'open' ? [] : [id]);
	const listed = text => {
		const some = text.trim() ? shown.filter(bug => withSame(bug).some(one => isAbout(game.known, one, text.trim()))) : shown;
		const pins = [...new Set(some.flatMap(withSame))].filter(bug => bug.place).map(bug => pinOf(bug));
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

const shownAt = (game, bug, number, i) => `${game.path}/bugs/${bug.number}/evidence/${number}/files/${i + 1}`;

// What somebody showed along with it: pictures, films and sounds are there to be looked at and played, and anything else to be saved
const shown = (file, at) => isPicture(file) ? html`<a href="${at}" target="_blank" rel="noopener"><img src="${at}" alt="${file.name}" loading="lazy"></a>`
	: isFilm(file) ? html`<video src="${at}" controls loop playsinline preload="metadata" aria-label="${file.name}"></video>`
	: isSound(file) ? html`<figure><figcaption class="small">${file.name}</figcaption><audio src="${at}" controls preload="metadata" aria-label="${file.name}"></audio></figure>`
	: html`<a class="plain" href="${at}" download>${file.name}, ${size(file.length)}</a>`;

function becameOf(game, bug) {
	return historyOf(bug).map(one => {
		const said = (title, text, more) => html`<section class="evidence"><p><b>${title}</b> <span class="small">${one.by ? `${one.by}, ` : ''}${dated(one.when)}</span></p>${text}${more}</section>`;
		if (one.is === 'objection') return said('Not right yet', html`<p class="long">${one.text}</p>`);
		if (one.is === 'closed') return said('Closed', notes(one.why), html`<p class="small">It is kept here for a month after that.</p>`);
		const { finding, files, number } = one;
		return said(outcomes[finding.outcome], notes(finding.text), html`${finding.version && html`<p class="small">In version <code>${finding.version}</code></p>`}${files.map((file, i) => shown(file, shownAt(game, bug, number, i)))}`);
	});
}

// Nobody has to say that a fix is right
function objectTo(game, bug) {
	return game.isRun && !bug.first && isDone(bug) && html`<details class="sent"><summary>It isn't right yet</summary><form data-submit="object"><textarea name="text" rows="4" maxlength="20000" required placeholder="What is still wrong?" aria-label="What is still wrong"></textarea><button class="plain">Have it fixed again</button></form></details>`;
}

// What it looks like since it was fixed, if somebody took a picture of that
function afterOf(game, bug) {
	const fix = fixOf(bug), i = fix?.files.findIndex(isPicture) ?? -1;
	return i < 0 ? undefined : shownAt(game, bug, bug.evidence.indexOf(fix) + 1, i);
}

// What it is the same as, or what is the same as it
function sameOf(game, bug) {
	if (bug.first) return html`<div class="asked"><p>This is about the same thing as another report, which stands for it. What becomes of that one goes for this one too.</p>${bugRow(game, bug.first)}${game.isSorted && html`<p class="does"><button class="plain" data-do="part">It isn't the same</button></p>`}</div>`;
	return bug.same.length > 0 && html`<h3>${bug.same.length === 1 ? 'Another report' : `${bug.same.length} more reports`} of the same</h3>${bug.same.map(one => bugRow(game, one))}`;
}

// What is said of whose word it is, and what can be done about it
function asked(game, bug) {
	if (bug.first) return null;
	const isToDiscuss = !!bug.sorting?.isToDiscuss;
	const talk = game.isSorted && !bug.closed && html`<button class="plain" data-do="discuss">${isToDiscuss ? 'It has been discussed' : 'Needs discussion'}</button>`;
	if (bug.isVouchedFor) return html`${bug.confirmed && html`<p class="small">${bug.confirmed.by ?? 'Whoever has the server'} confirmed it on ${dated(bug.confirmed.when)}.</p>`}${talk && html`<p class="does">${talk}</p>`}`;
	return html`<div class="asked"><p>${bug.sender ? 'A player sent this. ' : 'It came before reports said whose they are. '}Nothing is changed for it until ${game.isRun ? 'you confirm' : 'whoever runs the game confirms'} it.</p>
		${game.isSorted && html`<p class="does">${game.isRun && html`<button class="main" data-do="confirm">Confirm</button>`}${talk}<button class="plain" data-do="drop" data-sure="Yes, throw ${bug.same.length ? `all ${bug.same.length + 1}` : 'it'} away">Throw away</button></p>`}</div>`;
}

// What whoever sorts them wrote about it
function sortingOf(game, bug) {
	const { tags = [], note } = bug.sorting ?? {};
	return html`${tags.length > 0 && html`<p class="tags">${tags.map(tag => html`<a href="${to(game, 'bugs', 'all', tag)}">${tag}</a>`)}</p>`}
		${note && html`<h3>What is known about it</h3>${notes(note)}`}
		${game.isSorted && html`<details class="sent"><summary>${tags.length || note ? 'Change the tags and the note' : 'Add tags or a note'}</summary><form data-submit="sort"><input name="tags" maxlength="2400" value="${tags.join(', ')}" placeholder="Tags, with commas between them" aria-label="Tags, with commas between them" autocomplete="off"><textarea name="note" rows="6" maxlength="50000" placeholder="What is known about it, and what there is to settle" aria-label="Note">${note}</textarea><button class="plain">Save</button></form></details>`}
		${game.isSorted && !bug.first && html`<details class="sent"><summary>It's the same as another</summary><form data-submit="join"><input name="other" inputmode="numeric" pattern="\\s*[0-9]+\\s*" required placeholder="The number of the other report" aria-label="The number of the other report" autocomplete="off"><button class="plain">Let that one stand for it</button></form></details>`}`;
}

// Where it was made, and the way there
function cameFrom(game, { piece, in: session, bug: { made, version, session: id, time: at } }) {
	const on = html`<span aria-hidden="true">→</span>`, its = piece && game.known.pieces.has(piece) ? to(game, 'piece', piece) : null;
	return html`<h3>Where and when</h3>${row(its, piece ? game.known.nameOfPiece(piece) : "It doesn't say where", its && on, html`${dated(made)}, on version <code>${version}</code>`)}
		${session ? row(to(game, 'session', session.number, ...at == null ? [] : [at]), at == null ? 'The session that it was made in' : 'What they did until then', on, `Session ${session.number}${at == null ? '' : `, ${time(at)} into it`}`)
		: row(null, id ? "Its session isn't here" : "It doesn't say which session", '', id ? 'It may still be on its way, or it was deleted.' : 'Nothing was recorded as they played.')}`;
}

// It, and the others that are open or are the same, so that it can be seen what else is wrong near there
function near(game, its) {
	const same = new Set(withSame(its.first ?? its));
	return [...its.place ? [pinOf(its, true)] : [], ...game.bugs.filter(one => one !== its && one.place && (!isDone(one) || same.has(one))).map(one => pinOf(one))];
}

export function bug(game, [number]) {
	const its = game.bugs.find(one => one.number === +number), among = its && isDone(its) ? inTurn(game.bugs.filter(isDone)) : game.bugs, i = among.indexOf(its);
	if (!its) return { title: `Report ${number}`, made: html`<h2>Report ${number} isn't here any more</h2><p class="sum">It was dealt with more than a month ago, or thrown away.</p>` };
	const { bug: said, files } = its;
	const next = (one, name, arrow) => one ? html`<a href="${to(game, 'bug', one.number)}" aria-label="${name}" data-stays>${arrow}</a>` : html`<span aria-hidden="true">${arrow}</span>`;
	const beside = game.bugs.filter(one => one !== its && !its.first && !one.first && one.groups.some(group => its.groups.includes(group)));
	const became = becameOf(game, its);
	// The whole piece, if that is all that it says
	const around = game.known.pieces.get(its.piece), look = its.place ? [its.place] : around && [[around.x, around.y], [around.x + around.width, around.y + around.height]];
	const marks = said.marks ?? [], isOnlyMarked = !said.text && marks.length > 0;
	const rest = files.map((file, k) => [file, k]).filter(([file]) => file.length > 0);
	return {
		title: `Report ${number}`, floor: its.floor, look, closest: 290, picture: pictureOf(game, its), marks, after: afterOf(game, its), layer: { pins: near(game, its), piece: its.place ? undefined : its.piece },
		made: html`<p class="small"><span class="near">${next(among[i - 1], 'Newer', '↑')}${next(among[i + 1], 'Older', '↓')}</span>${stateOf(its)} &middot; Report ${number}</p>
			${!isOnlyMarked && html`<p class="said">${said.text || textOf(its)}</p>`}
			${marks.length > 0 && html`<ol class="marks${isOnlyMarked ? ' said' : ''}" aria-label="What was drawn on the picture">${marks.map(mark => html`<li>${mark.text || html`<span class="small">Nothing was written here</span>`}</li>`)}</ol>`}
			${sameOf(game, its)}
			${asked(game, its)}
			${objectTo(game, its)}
			${cameFrom(game, its)}
			${became.length > 0 && html`<h3>What became of it</h3>${became}`}
			${sortingOf(game, its)}
			${beside.length > 0 && html`<h3>Sorted with it</h3>${beside.map(one => bugRow(game, one))}`}
			${Object.keys(said.about ?? {}).length > 0 && html`<details class="sent"><summary>Everything that the game sent along</summary><dl>${Object.entries(said.about).map(([name, value]) => html`<div><dt>${name}</dt><dd class="long">${value || '–'}</dd></div>`)}</dl></details>`}
			${rest.length > 0 && html`<h3>${plural(rest.length, 'file')}</h3><p class="files">${rest.map(([file, k]) => html`<a class="plain" href="${fileOf(game, its, k)}" download="${number}-${file.name}">${file.name}, ${size(file.length)}</a> `)}</p>`}`,
		does: {
			discuss: async () => { await change('PATCH', `${game.path}/bugs/${number}/sorting`, { isToDiscuss: !its.sorting?.isToDiscuss }); await game.loadBugs(); },
			sort: async ({ tags, note }) => { await change('PATCH', `${game.path}/bugs/${number}/sorting`, { tags: tags.split(',').map(tag => tag.trim()).filter(Boolean), note }); await game.loadBugs(); },
			object: async ({ text }) => { await change('POST', `${game.path}/bugs/${number}/objections`, { text }); await game.loadBugs(); },
			join: async ({ other }) => { await change('PUT', `${game.path}/bugs/${number}/same-as/${+other}`); await game.loadBugs(); },
			part: async () => { await change('DELETE', `${game.path}/bugs/${number}/same-as`); await game.loadBugs(); },
			confirm: async () => { await change('PUT', `${game.path}/bugs/${number}/confirmed`); await game.loadBugs(); },
			drop: async () => { for (const one of [...its.same, its]) await change('DELETE', `${game.path}/bugs/${one.number}`); await game.loadBugs(); return to(game, 'bugs'); },
		},
	};
}
