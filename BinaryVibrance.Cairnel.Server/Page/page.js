// The page: who is looking at it, where in it they are, and what they see there
import { $, html, show } from './html.js';
import { ask, change, Trouble } from './asking.js';
import { greatest, time } from './counting.js';
import { Chart } from './chart.js';
import { Game } from './game.js';
import * as bugs from './bugs.js';
import * as people from './people.js';
import { drawOver } from './marks.js';
import * as played from './played.js';

const problems = {
	uninvited: 'GitHub knows who you are, but nobody has invited you here. Ask whoever runs this server to, with your name on GitHub.',
	failed: "That didn't work, or you changed your mind at GitHub. You can try again.",
};
const panel = $('panel');
const views = { overview: played.overview, report: played.report, piece: played.piece, thing: played.thing, group: played.group, sessions: played.sessions, session: played.session, bugs: bugs.bugs, bug: bugs.bug };

let me, games = [], game = null, news = null;
// What is on the page now: the view, the floor of the map, whether the picture of a report and what was drawn on it are shown, and what it has to remember until somebody goes elsewhere
let now = null, floor = null, isPicture = true, isMarked = true, memory = {}, going = 0;

const chart = new Chart($('chart'), $('tip'), where => { location.hash = `#/${game.name}/${where}`; });

/** Where the address says that we are. */
function here() {
	const [name = '', view = 'overview', ...rest] = location.hash.replace(/^#\/?/, '').split('/').map(part => { try { return decodeURIComponent(part); } catch { return part; } });
	return { name, view, rest };
}

async function enter(name) {
	if (game?.name === name) return;
	news?.close();
	news = null;
	const its = games.find(one => one.name === name && one.role);
	if (!its) throw new Trouble("There is no such game, or it isn't yours to see.");
	const entered = new Game(its);
	document.body.dataset.page = 'loading';
	await entered.load();
	game = entered;
	floor = null;
	$('who').value = 'all';
	listVersions();
	listen();
}

function listVersions() {
	const counts = Map.groupBy(game.sessions.filter(session => session.isKnown), session => session.version);
	show($('version'), html`<option value="">All versions</option>${game.versions.filter(version => counts.has(version.name)).map(version => html`<option value="${version.name}">${version.name} (${counts.get(version.name).length})</option>`)}`);
	$('version').value = game.version ?? '';
}

/** Hear of bug reports as they come, and look at all of them again after the line was down. */
function listen() {
	const its = game, again = async () => {
		await its.loadBugs().catch(() => { });
		if (game !== its) return;
		showCount();
		const { view } = here();
		if (view === 'bugs' || (view === 'bug' && !isBusy())) await render(true);
	};
	let isFirst = true;
	news = new EventSource(`${game.path}/bugs/news`);
	news.addEventListener('bug', again);
	news.addEventListener('group', again);
	news.addEventListener('open', () => { if (!isFirst) again(); isFirst = false; });
}

/** Whether somebody is writing something, which a fresh look would take from them. */
const isBusy = () => panel.contains(document.activeElement) && document.activeElement.matches('input, textarea');

function showCount() {
	const fresh = game?.bugs.filter(bug => !bug.first && ['new', 'waiting', 'untried', 'discuss', 'again'].includes(bug.state)).length ?? 0;
	$('fresh').textContent = fresh || '';
	$('fresh').hidden = !fresh;
}

/** Show what the address says. */
async function render(isAgain = false) {
	const turn = ++going, { name, view, rest } = here();
	try {
		let next, page;
		if (name === '~guests') [next, page] = [await people.guests(me), 'games'];
		else if (!name) {
			next = await people.games(me, memory);
			[games, page] = [next.games, 'games'];
		} else {
			await enter(name);
			if (turn !== going) return;
			if (view === 'people') [next, page] = [await people.crew(game, me, memory), 'wide'];
			else if (views[view]) [next, page] = [views[view](game, rest, memory), view.startsWith('bug') ? 'bugs' : 'played'];
			else throw new Trouble('There is no such page.');
		}
		if (turn !== going) return;
		put(next, page, isAgain);
		if (view === 'bug') catchUp(+rest[0], turn);
	} catch (e) {
		if (!(e instanceof Trouble)) console.error(e);
		if (turn !== going) return;
		put({ title: 'Cairnel', made: html`<h2>That didn't work</h2><p class="sum">${e instanceof Trouble ? e.message : 'Something is wrong with this page. Load it again.'}</p><p><a class="plain" href="#/">To the games</a></p>` }, 'games', isAgain);
	}
}

async function catchUp(number, turn) {
	const its = game;
	// Without it there is only no way to the session
	if (!await its.catchUp(number).catch(() => false) || game !== its) return;
	listVersions();
	if (turn === going && !isBusy()) await render(true);
}

function put(next, page, isAgain) {
	now = next;
	const isGame = page !== 'games', from = history.state?.from, isTop = !isGame || now.title === 'Overview' || page === 'wide' || here().view === 'bugs';
	document.body.dataset.page = page;
	document.title = isGame ? `${now.title} · ${game.title}` : `${now.title} · Cairnel`;
	show($('game'), html`${games.filter(one => one.role).map(one => html`<option value="${one.name}">${one.title}</option>`)}`);
	if (isGame) $('game').value = game.name;
	for (const tab of document.querySelectorAll('[data-tab]')) {
		tab.href = isGame ? `#/${game.name}${tab.dataset.tab === 'played' ? '' : `/${tab.dataset.tab === 'wide' ? 'people' : 'bugs'}`}` : '#/';
		tab.toggleAttribute('aria-current', tab.dataset.tab === page);
	}
	$('crew').hidden = !(isGame && (game.isRun || me.isOwner));
	$('me').open = false;
	showCount();

	const scroll = panel.scrollTop, opened = new Set([...panel.querySelectorAll('details[open] > summary')].map(one => one.textContent));
	show(panel, html`${!isTop && html`<button class="back" data-back>&larr; ${from ?? (page === 'bugs' ? 'Bug reports' : 'Overview')}</button>`}<p id="trouble" role="alert" hidden></p>${now.made}`);
	for (const one of panel.querySelectorAll('details')) one.open = isAgain && opened.has(one.querySelector('summary').textContent);
	panel.scrollTop = isAgain ? scroll : 0;
	if (!isAgain) window.scrollTo(0, 0);
	if (page === 'played' && game.trouble) complain(new Trouble("What was played can't be read just now, so nothing of it is counted here. Load the page again in a while."));

	if (page !== 'played' && page !== 'bugs') return;
	if (now.floor) floor = now.floor;
	if (!game.known.floors.includes(floor)) floor = game.known.floors[0] ?? null;
	const wasFloor = $('floor').value;
	show($('floor'), html`${game.known.floors.map(one => html`<option value="${one.key}">${one.title}</option>`)}`);
	$('floor').hidden = game.known.floors.length < 2;
	$('floor').value = floor?.key ?? '';
	chart.floor = floor;
	if (now.seconds != null) $('time').value = now.seconds ? now.until / now.seconds * 1000 : 1000;
	showPicture();
	showLayer();
	if (isAgain) return;
	if (now.look?.length) chart.look(now.look, now.closest); else if (isTop || wasFloor !== $('floor').value) chart.whole();
}

/** A report has a picture and a place, and only one of them fits. */
function showPicture() {
	const { picture, after, marks = [] } = now, hasPlace = !!now.look?.length, isShown = !!picture && (isPicture || !hasPlace);
	$('picture').hidden = !isShown;
	$('stage').classList.toggle('pictured', isShown);
	$('which').hidden = !(picture && hasPlace);
	$('legend').hidden = $('zoom').hidden = isShown;
	if (isShown && $('seen').getAttribute('src') !== picture) $('seen').src = picture;
	$('marking').hidden = !isShown || !marks.length;
	show($('marking').firstChild, html`${isMarked ? 'Hide the marks' : 'Show the marks'}`);
	$('picture').classList.toggle('two', !!after);
	$('after').hidden = !after;
	if (isShown && after && $('fixed').getAttribute('src') !== after) $('fixed').src = after;
	for (const button of $('which').children) button.setAttribute('aria-pressed', (button.dataset.show === 'picture') === isShown);
	showMarks();
}

function showMarks() { drawOver($('marks'), $('seen'), isMarked && now?.marks || []); }

function showLayer() {
	const isOn = one => !one.floor || one.floor === floor, layer = { ...now.layer };
	for (const name of ['marks', 'pins']) if (layer[name]) layer[name] = layer[name].filter(isOn);
	$('until').hidden = now.seconds == null;
	if (now.seconds != null) {
		const until = now.seconds * $('time').value / 1000;
		$('until-time').textContent = time(until);
		Object.assign(layer, { until, pins: layer.pins?.filter(pin => pin.time == null || pin.time <= until), way: now.way.filter(isOn), crosses: now.crosses.filter(cross => isOn(cross) && cross.time <= until).map(cross => cross.place) });
	}
	chart.layer = layer;
	const { tint, says, marks = [], pins, way } = layer;
	show($('legend'), way ? html`<span><i class="line"></i>the way that they went</span><span><b>&times;</b>something in the list</span>${pins?.length > 0 && html`<span><i class="pin"></i>a bug report</span>`}`
		: pins ? html`<span><i class="pin"></i>${pins.some(pin => pin.isIt) ? 'this report, and smaller the others that are open' : 'a bug report, where it says where'}</span>`
		: html`${tint && html`<span><i class="ramp"></i>${says}, up to ${greatest([...tint.values()])}</span>`}${marks.some(mark => mark.isMissed) && html`<span><i class="ring"></i>nobody has got to it</span>`}${marks.some(mark => !mark.isMissed) && html`<span><i class="dot"></i>${layer.areMarksNamed ? now.title : 'somebody has'}</span>`}`);
}

function complain(e) {
	if (!(e instanceof Trouble)) console.error(e);
	const trouble = $('trouble');
	trouble.textContent = e instanceof Trouble ? e.message : "That didn't work.";
	trouble.hidden = false;
	trouble.scrollIntoView({ block: 'nearest' });
}

/** Do something that a view offers, and then show what has become of it. */
async function act(name, ...what) {
	try {
		const where = await now.does[name](...what);
		if (typeof where === 'string' && where !== location.hash) location.hash = where; else await render(true);
	} catch (e) {
		complain(e);
	}
}

document.addEventListener('click', e => {
	const on = e.target.closest('[data-back], [data-all], [data-do], [data-show]');
	if (!e.target.closest('.find')) show($('found'), html``);
	if (!on) return;
	if ('all' in on.dataset) { memory.isWhole = true; render(true); }
	else if (on.dataset.show === 'marks') { isMarked = !isMarked; showPicture(); }
	else if ('show' in on.dataset) { isPicture = on.dataset.show === 'picture'; showPicture(); }
	else if ('back' in on.dataset) { if (history.state?.from) history.back(); else location.hash = `#/${game.name}${document.body.dataset.page === 'bugs' ? '/bugs' : ''}`; }
	// What can't be taken back is asked for twice
	else if (on.dataset.sure) { on.textContent = on.dataset.sure; on.classList.add('sure'); delete on.dataset.sure; }
	else act(on.dataset.do, on.dataset, on);
});
panel.addEventListener('change', e => { const on = e.target.closest('[data-change]'); if (on) act(on.dataset.change, on.dataset, on); });
panel.addEventListener('submit', e => { e.preventDefault(); act(e.target.dataset.submit, Object.fromEntries(new FormData(e.target))); });

panel.addEventListener('input', e => {
	if (!('typed' in e.target.dataset)) return;
	const { made, pins, where } = now.typed(e.target.value);
	show($('listed'), made);
	now.layer = { pins };
	history.replaceState(history.state, '', `/${where}`);
	showLayer();
});

$('game').addEventListener('change', e => { location.hash = `#/${e.target.value}`; });
$('floor').addEventListener('change', e => { floor = game.known.floors.find(one => one.key === e.target.value); chart.floor = floor; showLayer(); });
$('who').addEventListener('change', async e => { game.who = e.target.value; game.count(); await render(true); });
$('version').addEventListener('change', async e => {
	game.version = e.target.value || null;
	try { await game.loadPlayed(); game.place(); } catch (trouble) { complain(trouble); return; }
	await render(true);
});
$('seen').addEventListener('load', showMarks);
new ResizeObserver(showMarks).observe($('seen'));
$('find').addEventListener('input', e => {
	const wanted = e.target.value.trim().toLowerCase(), found = wanted.length > 1 ? played.find(game, wanted) : [];
	show($('found'), wanted.length < 2 ? html`` : found.length ? html`${found}` : html`<p class="sum">Nothing is called that.</p>`);
});
$('time').addEventListener('input', showLayer);
$('closer').addEventListener('click', () => chart.zoom(1.5));
$('farther').addEventListener('click', () => chart.zoom(1 / 1.5));
$('whole').addEventListener('click', () => chart.whole(true));
$('out').addEventListener('click', async () => { await change('POST', '/sign-out').catch(() => { }); location.replace('/'); });
$('in').addEventListener('click', () => sessionStorage.setItem('where', location.hash));

let title = null;
window.addEventListener('hashchange', () => {
	// So that the way back can say where it goes. What is newer and older is beside each other, and not below
	if (!history.state) history.replaceState({ from: title }, '');
	$('find').value = '';
	memory = {};
	render().then(() => { title = now.title; });
});

me = await ask('/me');
if (me.name) {
	$('name').textContent = me.name;
	$('face').textContent = me.name.replace(/[^a-z0-9]/gi, '').slice(0, 2).toUpperCase();
	$('guests').hidden = !me.isOwner;
	games = await ask('/games');
	const where = sessionStorage.getItem('where');
	sessionStorage.removeItem('where');
	const only = games.filter(one => one.role);
	// Whoever has one game wants that one
	const first = location.hash.length > 2 ? location.hash : where || (only.length === 1 ? `#/${only[0].name}` : '#/');
	history.replaceState({ from: null }, '', `/${first}`);
	await render();
	title = now.title;
} else {
	const [why] = new URLSearchParams(location.search).keys();
	const problem = me.canSignIn ? problems[why] : 'Nobody can sign in here yet. Whoever runs this server has to tell it what it is to GitHub first.';
	$('problem').textContent = problem ?? '';
	$('problem').hidden = !problem;
	$('in').hidden = !me.canSignIn;
	document.body.dataset.page = 'away';
	// It has been said, so it isn't again after the next look
	if (location.search) history.replaceState(null, '', `/${location.hash}`);
}
