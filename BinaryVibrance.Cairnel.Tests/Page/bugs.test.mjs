import assert from 'node:assert/strict';
import { test } from 'node:test';
import { joined } from '../../BinaryVibrance.Cairnel.Server/Page/bugs.js';

test('places that belong together hang together by the shortest lines', () => {
	assert.deepEqual(joined([[0, 0], [9, 0], [1, 0], [8, 0]]), [[[0, 0], [1, 0]], [[1, 0], [8, 0]], [[8, 0], [9, 0]]]);
	assert.deepEqual(joined([[3, 4]]), []);
});
