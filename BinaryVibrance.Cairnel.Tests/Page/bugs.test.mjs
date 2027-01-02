import assert from 'node:assert/strict';
import { test } from 'node:test';
import { inGroups, joined } from '../../BinaryVibrance.Cairnel.Server/Page/bugs.js';

test('places that belong together hang together by the shortest lines', () => {
	assert.deepEqual(joined([[0, 0], [9, 0], [1, 0], [8, 0]]), [[[0, 0], [1, 0]], [[1, 0], [8, 0]], [[8, 0], [9, 0]]]);
	assert.deepEqual(joined([[3, 4]]), []);
});

test('a report in several groups is in the one that waits for somebody, and a group without any is there too', () => {
	const group = (name, state) => ({ name, state, closed: state === 'closed' ? {} : undefined });
	const [fixing, decide, talking, closed, empty] = [group('a', 'fixing'), group('b', 'decide'), group('c', 'talking'), group('d', 'closed'), group('e', 'sorted')];
	const [one, two, three] = [{ groups: [fixing, closed, talking, decide] }, { groups: [closed] }, { groups: [fixing] }];
	const { lumps, alone } = inGroups([one, two, three], [empty]);
	assert.deepEqual(lumps.map(([its, bugs]) => [its.name, bugs]), [['b', [one]], ['e', []], ['a', [three]]]);
	assert.deepEqual(alone, [two]);
});
