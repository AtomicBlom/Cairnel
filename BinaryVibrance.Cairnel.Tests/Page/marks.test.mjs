import test from 'node:test';
import assert from 'node:assert/strict';
import { laidOut } from '../../BinaryVibrance.Cairnel.Server/Page/marks.js';

const box = (x, y, toX, toY, shape = 'box') => ({ shape, x, y, toX, toY });

test('a box may have been drawn from any of its corners', () => {
	const [one, other] = [box(10, 20, 110, 70), box(110, 70, 10, 20)].map(mark => laidOut([mark], 640, 360, 1)[0]);
	assert.equal(one.line, other.line);
	assert.deepEqual([one.left, one.top, one.wide, one.high], [10, 20, 100, 50]);
});

test('numbers stay inside the picture and off each other', () => {
	const all = laidOut([box(0, 0, 50, 50), box(0, 0, 90, 20), box(2, 3, 40, 40, 'arrow'), box(700, 400, 900, 500)], 640, 360, 2);
	for (const [i, { across, down, r }] of all.entries()) {
		assert.ok(across >= r && across <= 640 - r && down >= r && down <= 360 - r, `${i}: ${across}, ${down}`);
		for (const other of all.slice(0, i)) assert.ok(Math.hypot(other.across - across, other.down - down) >= 2 * r, `${i} is on ${other.number}`);
	}
});

test('an arrow has its number where it begins and its head where it ends', () => {
	const [{ line, across, down }] = laidOut([box(300, 200, 100, 100, 'arrow')], 640, 360, 1);
	assert.deepEqual([across, down], [300, 200]);
	assert.ok(line.startsWith('M300 200L100 100M'));
});
