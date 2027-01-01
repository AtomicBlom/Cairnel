import assert from 'node:assert/strict';
import { test } from 'node:test';
import { Game } from '../../BinaryVibrance.Cairnel.Server/Page/game.js';

// What the server has, by where it is asked for
function serve(there) {
	const asked = [];
	globalThis.fetch = async path => {
		asked.push(path.replace('/games/snail/', ''));
		const its = there[asked.at(-1).split('?')[0]] ?? [];
		return new Response(typeof its === 'string' ? its : JSON.stringify(its));
	};
	return asked;
}
const lines = (...said) => said.map(line => JSON.stringify(line)).join('\n');
const session = (number, id, seconds) => [{ session: number, id, player: 'p', version: '0.2', last: '2027-01-01T12:00:00Z', aside: 0, traits: {} }, { event: 'at', time: seconds, piece: 'pond' }];
const bug = (number, session, time) => ({ number, came: '2027-01-01', isVouchedFor: true, files: [], bug: { text: '', session, time } });

test('a session that began after the page was opened is there for whoever looks at a report from it, and is asked for only once', async t => {
	t.mock.timers.enable({ apis: ['Date'], now: 1_000_000 });
	const there = { bugs: [bug(1, 'old', 50)], 'sessions/counted': lines({ version: '0.2', isKnown: true, lacks: [], otherwise: [] }, ...session(1, 'old', 60)) }, asked = serve(there);
	const game = new Game({ name: 'snail', title: 'Snail', role: 'run' });
	await game.load();
	assert.equal(game.bugs[0].in.number, 1);

	there.bugs.push(bug(2, 'new', 20), bug(3, 'old', 90), bug(4, 'lost', 5));
	there['sessions/counted'] += `\n${lines(...session(1, 'old', 100), ...session(2, 'new', 25))}`;
	await game.loadBugs();
	assert.equal(game.bugs.find(one => one.number === 2).in, undefined);
	assert.equal(await game.catchUp(2), false);
	t.mock.timers.tick(31_000);
	assert.equal(await game.catchUp(1), false);
	assert.equal(await game.catchUp(2), true);
	assert.equal(game.bugs.find(one => one.number === 2).in.number, 2);

	const times = asked.length;
	t.mock.timers.tick(1_000);
	assert.equal(await game.catchUp(4), false);
	assert.equal(asked.length, times);
});
