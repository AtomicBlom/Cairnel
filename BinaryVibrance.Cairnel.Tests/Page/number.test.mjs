// Finding something by its number
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { byNumber, elsewhere } from '../../BinaryVibrance.Cairnel.Server/Page/counting.js';

const counted = { bugs: [{ number: 1001 }, { number: 1004 }, { number: 10041 }], questions: [{ number: 1002 }], decisions: [{ number: 1003 }] };
const hits = text => byNumber(counted, text).map(({ is, its }) => `${is} ${its.number}`);

test('a number leads to whatever has it, and before all of it is typed to what it may be', () => {
	assert.deepEqual(hits('1002'), ['question 1002']);
	assert.deepEqual(hits(' #1003 '), ['decision 1003']);
	assert.deepEqual(hits('1001/2'), ['bug 1001']);
	assert.deepEqual(hits('1004'), ['bug 1004', 'bug 10041']);
	assert.deepEqual(hits('100'), ['bug 10041', 'bug 1004', 'decision 1003', 'question 1002', 'bug 1001']);
	for (const text of ['', '9', 'the heron', '10 01']) assert.deepEqual(hits(text), []);
});

test('an address that looks for a number among the wrong ones goes to the right ones', () => {
	assert.deepEqual(elsewhere(counted, 'question', ['1001']), ['bug', '1001']);
	assert.deepEqual(elsewhere(counted, 'bug', ['1002', '1']), ['question', '1002']);
	assert.deepEqual(elsewhere(counted, 'bug', ['1003']), ['decision', '1003']);
	assert.deepEqual(elsewhere(counted, '1004', []), ['bug', '1004']);
	assert.equal(elsewhere(counted, 'bug', ['1001']), null);
	assert.equal(elsewhere(counted, 'question', ['7']), null);
	assert.equal(elsewhere(counted, '7', []), null);
	assert.equal(elsewhere(counted, 'group', ['1001']), null);
	assert.equal(elsewhere(counted, 'inbox', []), null);
});
