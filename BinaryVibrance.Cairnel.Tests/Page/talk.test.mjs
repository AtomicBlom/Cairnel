import assert from 'node:assert/strict';
import { test } from 'node:test';
import { say, Steady } from '../../BinaryVibrance.Cairnel.Server/Page/talk.js';

const suggestion = (number, version = 1) => ({ number, version });

test('nobody says yes to what came in just as they pressed', () => {
	const steady = new Steady();
	steady.show(1001, [suggestion(1)]);
	steady.check(1001);
	steady.show(1001, [suggestion(1, 2)]);
	assert.throws(() => steady.check(1001), /1001 changed/);

	// Another is no matter, nor is that there is less to decide than before
	steady.show(1002, [suggestion(1), suggestion(2)]);
	steady.show(1002, [suggestion(2)]);
	steady.check(1002);
	steady.show(1002, [suggestion(2), suggestion(3)]);
	assert.throws(() => steady.check(1002));
});

test('what may have come through is said once more as the same, and anything else as another', async () => {
	const sent = [], game = { path: '/games/snail', take() { } };
	let works = false;
	globalThis.fetch = async path => { sent.push(path.split('/').at(-1)); if (!works) throw new TypeError(); return Response.json({}); };
	await assert.rejects(say(game, 1001, { text: 'Why there?' }), /Report 1001/);
	await assert.rejects(say(game, 1001, { text: 'Why here?' }));
	works = true;
	await say(game, 1001, { text: 'Why here?' });
	await say(game, 1001, { text: 'Why here?' });
	assert.equal(sent[1], sent[2]);
	assert.equal(new Set(sent).size, 3);
});
