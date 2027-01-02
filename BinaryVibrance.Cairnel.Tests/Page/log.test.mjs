// What is being built, what comes next, and what everybody who builds has to know
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { isIn, isQuiet, linesOf, nextUp, readGroups, readQuestions, stateBecomes } from '../../BinaryVibrance.Cairnel.Server/Page/counting.js';
import { show } from '../../BinaryVibrance.Cairnel.Server/Page/html.js';
import { log as logPage } from '../../BinaryVibrance.Cairnel.Server/Page/log.js';

const at = '2027-01-02T10:00:00Z', textOf = made => { const element = { querySelectorAll: () => [] }; show(element, made); return element.innerHTML; };
const piece = (name, state, more = {}) => ({ name, state, holds: 0, ...more });

test('a piece of work has the parts that it builds, and its note is without what stands with how far it is', () => {
	const [one] = readGroups([{ name: 'dam', text: '# The dam\n\nState: ready\nReports: 1\nParts: the-flood/dam, the-flood/wall\nAfter: heron, 12\nNeeds: gpu\nAlone: a b.png\n\n## What is wrong\n\nAfter: that it leaks\nParts: of it' }], [piece('dam', 'ready')]);
	assert.deepEqual(one.parts, ['the-flood/dam', 'the-flood/wall']);
	assert.equal(one.note, '## What is wrong\n\nAfter: that it leaks\nParts: of it');
	assert.equal(one.piece.name, 'dam');
	assert.equal(readGroups([{ name: 'old', text: 'State: ready\nReports: 1\n\nParts: of it are gone' }])[0].parts.length, 0);
	assert.equal(stateBecomes('# A\n\nState: taken by fox on reed, now\nReports: 1', 'ready'), '# A\n\nState: ready\nReports: 1');
});

test('a question that comes after a piece of work is put off until that is in', () => {
	const ask = (text, closed) => { const groups = readGroups(text ? [{ name: 'dam', text, closed }] : []); return readQuestions([{ number: 1, title: 'Is it right?', pieces: ['dam'] }], '2027-01-02', name => isIn(groups.find(one => one.name === name)))[0].state; };
	assert.deepEqual([ask('State: ready'), ask('State: taken by fox'), ask('State: fixed in 1a2b'), ask('State: ready', { when: at }), ask(null)], ['later', 'later', 'discuss', 'discuss', 'discuss']);
});

test('what can be begun is in the order in which it is given out', () => {
	const state = { old: 'ready since 2027-01-01 10:00:00Z', young: 'ready since 2027-01-01 11:00:00Z', back: 'ready', urgent: 'ready now', held: 'ready since 2027-01-01 12:00:00Z', stuck: 'ready', begun: 'taken by fox on reed', soon: 'gathering' };
	const more = { held: { holds: 2 }, stuck: { waits: [{ for: 'needs', text: 'It needs a gpu' }] }, begun: { built: { since: at } } };
	const { next, waits } = nextUp(readGroups(Object.entries(state).map(([name, its]) => ({ name, text: `State: ${its}` })), Object.entries(state).map(([name, its]) => piece(name, its, more[name]))));
	assert.deepEqual(next.map(one => one.name), ['urgent', 'held', 'back', 'old', 'young']);
	assert.deepEqual(waits.map(one => one.name), ['stuck']);
});

test('the log can be had for one plan, one computer or one piece', () => {
	const log = [{ is: 'taken', piece: 'dam', computer: 'Reed', plans: ['the-flood'] }, { is: 'news' }, { is: 'agreed', plans: ['the-flood', 'other'] }];
	assert.deepEqual([linesOf(log).length, linesOf(log, { by: 'plan', what: 'the-flood' }).length, linesOf(log, { by: 'on', what: 'reed' }).length, linesOf(log, { by: 'piece', what: 'dam' }).length], [3, 2, 1, 1]);
	assert.deepEqual([isQuiet({ heard: at }, new Date('2027-01-02T13:00:00Z')), isQuiet({ heard: at }, new Date('2027-01-02T15:00:00Z'))], [false, true]);
});

function gameOf(more = {}) {
	const groups = readGroups([{ name: 'dam', text: '# The dam\n\nState: taken by <b>fox</b> on reed, now\nParts: the-flood/dam' }, { name: 'hat', text: '# The hat\n\nState: ready\nReports: 1' }], [piece('dam', 'taken by', { built: { folder: '<b>fox</b>', computer: 'reed', since: at, heard: at, unread: 1 } }), piece('hat', 'ready', { waits: [{ for: 'needs', text: 'It needs <i>blender</i>' }] })]);
	return { name: 'snail', path: '/games/snail', me: { name: 'emil' }, isRun: true, isSorted: true, groups, plans: [{ name: 'the-flood', title: 'The flood' }], computers: [{ name: 'Reed', has: ['gpu'] }], pageOf: () => null,
		log: [{ at, is: 'now', id: 4, text: 'Change <i>no</i> model', who: 'otter on marsh', isOver: false, left: ['dam'], readBy: [{ piece: 'hat' }] }, { at, is: 'back', piece: 'dam', text: 'It leaks' }, { at, is: 'agreed', decision: 12, text: 'It breaks', who: 'emil' }], ...more };
}

test('whoever looks sees what is being built, what waits for what, and who has read what', () => {
	const made = textOf(logPage(gameOf(), [], {}).made);
	for (const there of ['The dam', 'on <b>reed</b>', 'One thing in the log', 'Nothing has been heard of it', 'It needs &#60;i&#62;blender', 'Read by The hat', 'Not yet by The dam', 'from a program', 'Sent back', 'decision/12', 'Only fixes for now', 'Has gpu', '1 piece']) assert.ok(made.includes(there), there);
	// What a program writes is no part of the page
	assert.ok(!made.includes('<i>') && !made.includes('<b>fox'));
});

test('whoever only looks changes nothing, and only whoever runs the game has the switch', () => {
	assert.ok(!/data-do|data-submit/.test(textOf(logPage(gameOf({ isRun: false, isSorted: false }), [], {}).made)));
	const sorter = textOf(logPage(gameOf({ isRun: false }), [], {}).made);
	assert.ok(sorter.includes('data-submit="tell"') && !sorter.includes('data-do="only"'));
	const only = { at, is: 'onlyFixes', id: 9, text: 'Only fixes for now.', who: 'emil', isPerson: true, isOwners: true, isOver: false }, on = gameOf();
	assert.match(textOf(logPage({ ...on, log: [only, ...on.log] }, [], {}).made), /data-do="only" data-on="false"/);
	assert.ok(!textOf(logPage({ ...on, isRun: false, log: [only] }, [], {}).made).includes('data-do="end"'));
});

test('one computer is shown with what is built on it, however its name is written', () => {
	const made = textOf(logPage(gameOf(), ['on', 'REED'], {}).made);
	assert.ok(made.includes('The dam') && !made.includes('It needs') && !made.includes('It leaks'));
});
