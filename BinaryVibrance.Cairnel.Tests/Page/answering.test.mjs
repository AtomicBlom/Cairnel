// Somebody at the inbox and at the pages, answering what reports ask, while triage goes on with its work
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { Game } from '../../BinaryVibrance.Cairnel.Server/Page/game.js';
import { group } from '../../BinaryVibrance.Cairnel.Server/Page/group.js';
import { inbox } from '../../BinaryVibrance.Cairnel.Server/Page/inbox.js';
import { question } from '../../BinaryVibrance.Cairnel.Server/Page/question.js';
import { bug } from '../../BinaryVibrance.Cairnel.Server/Page/report.js';

const views = { inbox, bug, group, question }, headers = { 'Content-Type': 'application/json' };
let games = 0, minutes = 0;

/** A game of its own, as the server would have it, and somebody who runs that. */
async function there(t, ...topics) {
	t.mock.timers.enable({ apis: ['Date'], now: 1_000_000_000_000 });
	globalThis.document = { getElementById: () => null, querySelector: () => null, activeElement: null };
	const name = `snail${++games}`, kept = new Map(), sent = [], all = new Map(topics.map(one => [one.number, one])), its = { all, sent, kept, isSlow: false, trouble: null };
	globalThis.fetch = async (path, how) => {
		const where = path.replace(`/games/${name}/`, ''), [, kind, number, id] = /^(bugs|questions)\/(\d+)\/thread\/(.*)$/.exec(where) ?? [];
		if (!number) return new Response(where.startsWith('sessions') ? '' : JSON.stringify(where.endsWith('read') ? {} : where === 'bugs' ? [...all.values()].filter(one => one.bug) : where === 'questions' ? [...all.values()].filter(one => !one.bug) : []));
		if (its.isSlow) await new Promise(ok => { its.letGo = ok; });
		if (its.trouble) return new Response(JSON.stringify({ problems: [its.trouble] }), { status: 409, headers });
		const what = JSON.parse(how.body), one = structuredClone(all.get(+number)), at = later();
		sent.push([+number, what]);
		(one.thread ??= []).push({ id, at, who: 'Anna', isPerson: true, isOwners: true, ...what, answers: what.answers?.map(answer => ({ ...answer, asked: '' })) });
		one.isHeard = false;
		for (const { suggestion, says, text } of what.answers ?? []) Object.assign(one.suggestions.find(other => other.number === suggestion), { isWaiting: false, answer: { says, text, at } });
		for (const other of one.suggestions ?? []) if (other.after?.every(first => one.suggestions.find(({ number }) => number === first).answer?.says === 'yes')) other.isWaiting = !other.answer;
		all.set(+number, one);
		return new Response(JSON.stringify(one), { headers });
	};
	const game = new Game({ name, title: 'Snail', role: 'run' }, { name: 'Anna' });
	await game.load();
	const open = (view, ...rest) => {
		const page = { isOver: false }, memory = {
			again: async () => { draw(); }, big: () => { }, forget: name => kept.delete(name), textIn: name => kept.get(name)?.trim(), wasIn: () => undefined, restart: () => { },
			carry: (from, to) => { if (kept.has(from)) kept.set(to, kept.get(from)); kept.delete(from); },
		};
		const draw = () => { page.now = views[view](game, rest, memory); page.made = page.now.made.text; };
		draw();
		// As pressing something does
		const act = async does => { page.trouble = null; try { await does(); } catch (e) { page.trouble = e.message; } draw(); };
		return Object.assign(page, {
			draw, does: (what, ...more) => act(() => page.now.does[what](...more)),
			key: (key, within) => { const does = page.now.keys({ key, target: { closest: what => within?.[what] ?? null } }); return does && act(does); },
			write: (mode, id, text) => { kept.set(`${mode}-${id}`, text); return page.does(mode === 'edit' ? 'edit' : 'discuss', { id }); },
			send: (mode, id) => page.does(mode === 'edit' ? 'mine' : 'talk', { text: kept.get(`${mode}-${id}`) }, { id }),
		});
	};
	return Object.assign(its, { game, open, change: (number, how) => { const one = structuredClone(all.get(number)); how(one); all.set(number, one); game.take(one); } });
}

const onItsWay = () => new Promise(setImmediate);
const later = () => new Date(Date.UTC(2027, 0, 2, 10, ++minutes)).toISOString();
const suggestion = (number, more = {}) => ({ number, version: 1, at: later(), title: `The ${number}th`, text: 'So it is.', who: 'Triage', isOpen: true, isWaiting: true, ...more });
const report = (number, ...suggestions) => ({ number, came: '2027-01-02', isVouchedFor: true, files: [], sender: { isTrusted: true }, sorting: { note: 'It is so.', when: '2027-01-02T09:00:00Z' }, bug: { text: `It is odd, ${number}` }, suggestions });
const asked = (number, reports, ...suggestions) => ({ number, title: `What of ${number}?`, text: 'Nobody knows.', when: '2027-01-02T09:00:00Z', reports, suggestions });
const row = id => ({ '.qrow': { dataset: { id } } }), ques = id => ({ '.ques': { id: `ask-${id}` } });
const said = ({ sent }) => sent.map(([number, { answers, text }]) => [number, ...answers?.map(one => `${one.suggestion} ${one.says}${one.text ? ` ${one.text}` : ''}`) ?? [], ...text ? [text] : []]);

test('each thing on a page can be written over and talked about, and what is sent is about that one', async t => {
	const its = await there(t, report(1, suggestion(1), suggestion(2)), asked(2, [1], suggestion(1, { settles: { pages: [] } })));
	const page = its.open('bug', '1');
	await page.write('talk', 'bug/1/2', 'Why?');
	assert.match(page.made, /id="talk-bug&#47;1&#47;2"|id="talk-bug\/1\/2"/);
	await page.send('talk', 'bug/1/2');
	const other = its.open('question', '2');
	await other.write('edit', 'question/2/1', 'It was the toad');
	await other.send('edit', 'question/2/1');
	assert.deepEqual([page.trouble, other.trouble, said(its), its.kept.size], [null, null, [[1, '2 talk', 'Why?'], [2, '1 words It was the toad']], 0]);
});

test('what somebody sends while something else is on its way is kept, and the same twice is sent once', async t => {
	const its = await there(t, report(1, suggestion(1), suggestion(2))), page = its.open('bug', '1');
	its.isSlow = true;
	const first = page.does('take', { id: 'bug/1/1' }), twice = page.does('take', { id: 'bug/1/1' });
	await twice;
	assert.equal(page.trouble, null);
	await page.write('talk', 'bug/1/2', 'Why?');
	await page.send('talk', 'bug/1/2');
	assert.match(page.trouble, /still on its way/);
	its.isSlow = false;
	its.letGo();
	await first;
	assert.deepEqual([said(its), its.kept.get('talk-bug/1/2')], [[[1, '1 yes']], 'Why?']);
	await page.send('talk', 'bug/1/2');
	assert.deepEqual([said(its).at(-1), its.kept.size], [[1, '2 talk', 'Why?'], 0]);
});

test('Escape folds only what it was pressed in, and only if nothing is written there', async t => {
	const its = await there(t, report(1, suggestion(1), suggestion(2))), page = its.open('bug', '1');
	await page.write('edit', 'bug/1/1', 'Mine');
	await page.does('discuss', { id: 'bug/1/2' });
	assert.equal(page.key('Escape'), null);
	await page.key('Escape', ques('bug/1/1'));
	await page.key('Escape', ques('bug/1/2'));
	assert.deepEqual([page.made.includes('talk-bug'), page.made.includes('edit-bug'), its.kept.size], [false, true, 1]);
	await page.key('d', ques('bug/1/1'));
	assert.match(page.trouble, /still writing/);
	const list = its.open('inbox');
	assert.equal(list.key('Escape'), null);
	await list.write('edit', 'bug/1/1', 'The 1th\r\n\r\nSo it is.\r\n');
	await list.key('Escape', row('bug/1/1'));
	assert.deepEqual([list.made.includes('edit-bug'), its.kept.size], [false, 0]);
});

test('nothing that somebody is still writing over is accepted along with the rest', async t => {
	const its = await there(t, report(1, suggestion(1), suggestion(2))), page = its.open('bug', '1'), list = its.open('inbox');
	await page.write('edit', 'bug/1/1', 'Mine');
	await page.does('takeAll');
	assert.match(page.trouble, /still writing about 1/);
	list.draw();
	await list.does('takeAll', { id: 'bug/1' });
	assert.match(list.trouble, /still writing about 1/);
	await list.key('y', row('bug/1/1'));
	assert.match(list.trouble, /still writing/);
	assert.deepEqual(said(its), []);
});

test('a key answers only what somebody is in', async t => {
	const its = await there(t, report(1, suggestion(1), suggestion(2)), report(2, suggestion(1))), page = its.open('bug', '1');
	assert.equal(page.key('y'), null);
	assert.equal(page.key('n'), null);
	await page.key('y', ques('bug/1/2'));
	const list = its.open('inbox');
	assert.match(list.made, /qrow at" id="ask-bug\/2\/1"/);
	await list.key('n', { '.dec': { id: 'bug/1' } });
	assert.deepEqual(said(its), [[1, '2 yes'], [1, '1 no']]);
});

test('in the inbox the keys are for what somebody did something with last, and then for the one after it', async t => {
	const its = await there(t, report(1, suggestion(1), suggestion(2)), report(2, suggestion(1)), report(3, suggestion(1))), list = its.open('inbox'), at = () => /qrow at" id="ask-([^"]*)"/.exec(list.made)?.[1];
	assert.equal(at(), 'bug/3/1');
	await list.does('discuss', { id: 'bug/1/1' });
	await list.key('Escape', row('bug/1/1'));
	assert.equal(at(), 'bug/1/1');
	await list.does('take', { id: 'bug/2/1' });
	assert.equal(at(), 'bug/1/1');
	await list.does('way', { id: 'bug/3/1', at: '1' });
	its.change(3, one => { one.suggestions[0].isOpen = one.suggestions[0].isWaiting = false; });
	list.draw();
	assert.deepEqual([list.key('y'), said(its)], [null, [[2, '1 yes']]]);

	await list.key('ArrowDown');
	document.getElementById = () => ({ getBoundingClientRect: () => ({ top: -900, bottom: -700 }) });
	globalThis.innerHeight = 800;
	await list.key('y');
	assert.deepEqual(said(its), [[2, '1 yes']]);
});

test('a question that comes in just as somebody accepts the rest is not answered with it', async t => {
	const its = await there(t, report(1, suggestion(1)));
	for (const [view, what, ...rest] of [['bug', [], '1'], ['inbox', [{ id: 'bug/1' }]]]) {
		const page = its.open(view, ...rest);
		t.mock.timers.tick(60_000);
		its.all.set(5, asked(5, [1], suggestion(1)));
		its.game.take(its.all.get(5));
		page.draw();
		await page.does('takeAll', ...what);
		assert.match(page.trouble, /changed just as you pressed/);
		t.mock.timers.tick(2_000);
		assert.deepEqual(said(its), []);
		its.all.delete(5);
		await its.game.loadBugs();
	}
});

test('what somebody writes about goes on with what is suggested meanwhile, and is never just gone', async t => {
	const its = await there(t, asked(1, []), report(2, suggestion(1), suggestion(2))), list = its.open('inbox');
	await list.write('talk', 'question/1/0', 'Could it be the toad?');
	its.change(1, one => one.suggestions.push(suggestion(1)));
	list.draw();
	assert.deepEqual([list.made.includes('id="talk-question/1/1"'), its.kept.get('talk-question/1/1')], [true, 'Could it be the toad?']);

	await list.write('edit', 'bug/2/1', 'Mine');
	its.change(2, one => (one.thread = [{ id: 'a', at: later(), text: 'One more thing', who: 'Triage' }]));
	list.draw();
	assert.ok(list.made.includes('id="edit-bug/2/1"'));
	its.change(2, one => { one.suggestions[0].isOpen = one.suggestions[0].isWaiting = false; });
	for (const page of [list, its.open('bug', '2')]) {
		page.draw();
		assert.match(page.made, /You hadn't sent this yet[^]*Mine/);
	}
	await list.does('back', { id: 'bug/2/1' });
	assert.deepEqual([list.made.includes('Mine'), its.kept.has('edit-bug/2/1')], [false, false]);
});

test('whoever accepts several goes on with what only that has opened', async t => {
	const its = await there(t, report(1, suggestion(1), suggestion(2), suggestion(3, { isWaiting: false, after: [1, 2] })), report(2, suggestion(1))), list = its.open('inbox'), at = () => /qrow at" id="ask-([^"]*)"/.exec(list.made)?.[1];
	its.isSlow = true;
	const going = list.does('take', { id: 'bug/1/1' });
	await onItsWay();
	assert.equal(at(), 'bug/1/2');
	its.letGo();
	await going;
	its.isSlow = false;
	await list.does('take', { id: 'bug/1/2' });
	assert.equal(at(), 'bug/1/3');
});

test('what is on its way from the inbox is not said again on a page', async t => {
	const its = await there(t, report(1, suggestion(1))), list = its.open('inbox');
	its.isSlow = true;
	const going = list.does('take', { id: 'bug/1/1' });
	await onItsWay();
	const page = its.open('bug', '1');
	await page.key('y');
	assert.match(page.trouble, /still on its way/);
	its.letGo();
	await going;
	assert.deepEqual(said(its), [[1, '1 yes']]);
});

test('a question that waits stays in the card when something else in there is taken back by triage', async t => {
	const its = await there(t, report(1, suggestion(1)), asked(2, [1])), list = its.open('inbox');
	await list.does('take', { id: 'bug/1/1' });
	await list.write('talk', 'question/2/0', 'Why?');
	its.change(1, one => { one.suggestions[0].isOpen = false; });
	list.draw();
	assert.ok(list.made.includes('id="talk-question/2/0"'));
});

test('whoever was writing is back at what they wrote if it could not be sent', async t => {
	const its = await there(t, report(1, suggestion(1))), list = its.open('inbox');
	await list.write('edit', 'bug/1/1', 'Mine');
	its.trouble = 'Somebody was faster';
	await list.send('edit', 'bug/1/1');
	assert.deepEqual([list.trouble, list.made.includes('id="edit-bug/1/1"'), its.kept.get('edit-bug/1/1')], ['Report 1: Somebody was faster', true, 'Mine']);
	its.trouble = null;
	await list.send('edit', 'bug/1/1');
	assert.deepEqual([said(its), list.made.includes('Your version') || list.made.includes('Accepted'), its.kept.size], [[[1, '1 words Mine']], true, 0]);
});

test('a question that is tried first can still be talked about, and a report with an answer waits only among those', async t => {
	const tried = suggestion(1, { isWaiting: false, settles: { pages: [] }, answer: { says: 'words', text: 'Try it first', at: later() } });
	const its = await there(t, report(1), { ...asked(2, [1], tried), isHeard: true }, { ...report(3, suggestion(1)), thread: [{ id: 'a', at: later(), text: 'Look', who: 'Triage' }] }, asked(4, [3], suggestion(1))), list = its.open('inbox');
	assert.match(list.made, /id="ask-question\/2\/0"[^]*data-do="discuss"/);
	await list.write('talk', 'question/2/0', 'It looks good');
	for (const page of [list, its.open('bug', '1'), its.open('question', '2')]) assert.deepEqual([page.made.includes('id="talk-question/2/0"'), page.made.includes("hadn't sent")], [true, false]);
	assert.equal(list.made.includes('id="ask-question/4/1"'), false);
});

test('what was said to several at once is taken back as a whole, and says so', async t => {
	const its = await there(t, report(1, suggestion(1), suggestion(2))), page = its.open('bug', '1');
	await page.does('takeAll');
	assert.deepEqual([said(its), page.made.match(/Take both back/g)?.length], [[[1, '1 yes', '2 yes']], 2]);
});

test('every page can be drawn when there is next to nothing to show', async t => {
	const its = await there(t, { ...report(1), sorting: undefined, suggestions: undefined }, { ...asked(2, []), suggestions: undefined, closed: { when: later() } }, { ...report(3), sameAs: 1 });
	for (const [view, ...rest] of [['inbox'], ['bug', '1'], ['bug', '3'], ['bug', '9'], ['question', '2'], ['question', '9'], ['group', 'none']]) assert.ok(its.open(view, ...rest).made, view);
});
