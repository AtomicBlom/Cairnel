import assert from 'node:assert/strict';
import { test } from 'node:test';
import { isOurs } from '../../BinaryVibrance.Cairnel.Server/Page/inbox.js';
import { openedBy, say, Steady } from '../../BinaryVibrance.Cairnel.Server/Page/talk.js';

const suggestion = (number, version = 1) => ({ number, version }), report = number => ({ number });

test('nobody says yes to what came in just as they pressed', () => {
	const steady = new Steady();
	steady.show(report(1001), [suggestion(1)]);
	steady.check(report(1001));
	steady.show(report(1001), [suggestion(1, 2)]);
	assert.throws(() => steady.check(report(1001)), /1001 changed/);

	// Another is no matter, nor is that there is less to decide than before
	steady.show(report(1002), [suggestion(1), suggestion(2)]);
	steady.show(report(1002), [suggestion(2)]);
	steady.check(report(1002));
	steady.show(report(1002), [suggestion(2), suggestion(3)]);
	assert.throws(() => steady.check(report(1002)));
});

test('what may have come through is said once more as the same, and anything else as another', async () => {
	const sent = [], game = { path: '/games/snail', take() { } };
	let works = false;
	globalThis.fetch = async path => { sent.push(path.split('/').at(-1)); if (!works) throw new TypeError(); return Response.json({}); };
	await assert.rejects(say(game, report(1001), { text: 'Why there?' }), /Report 1001/);
	await assert.rejects(say(game, report(1001), { text: 'Why here?' }));
	works = true;
	await say(game, report(1001), { text: 'Why here?' });
	await say(game, report(1001), { text: 'Why here?' });
	assert.equal(sent[1], sent[2]);
	assert.equal(new Set(sent).size, 3);
});

test('a suggestion is opened by the program for its kind, and by none if nobody said which', () => {
	const openers = [{ kind: 'map', title: 'Map Maker', link: 'map-maker://cairnel/{report}/{suggestion}?again={report}' }];
	assert.deepEqual(openedBy(openers, 1021, { number: 2, kind: 'map' }), { title: 'Map Maker', link: 'map-maker://cairnel/1021/2?again=1021' });
	assert.equal(openedBy(openers, 1021, { number: 2, kind: 'text' }), null);
	assert.equal(openedBy(openers, 1021, { number: 2 }), null);
});

test('a group is only ours if every report in it is there and ours', () => {
	const bug = isTrusted => ({ sender: { isTrusted } }), group = (bugs, ...numbers) => ({ bugs, numbers: new Set(numbers) });
	assert.ok(isOurs(group([bug(true), bug(true)], 1, 2)));
	assert.ok(!isOurs(group([bug(true), bug(false)], 1, 2)));
	// Nobody can tell whose one was that is gone
	assert.ok(!isOurs(group([bug(true)], 1, 2)));
	assert.ok(!isOurs(group([])));
	assert.ok(isOurs(bug(true)) && !isOurs(bug(false)));
});
