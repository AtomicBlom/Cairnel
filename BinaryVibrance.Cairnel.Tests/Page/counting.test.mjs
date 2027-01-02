// What the page makes of what was played, by the game in docs/example. Run it with: node --test "BinaryVibrance.Cairnel.Tests/Page/*.test.mjs"
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { count, fixOf, greatest, idOf, isAbout, isRepeated, Known, least, notices, overturnedBy, partsOf, placesOf, read, readGroups, readQuestions, sorted as sortedIn, threadOf, toBuild, told, unreadOf, wayOf, whereOf } from '../../BinaryVibrance.Cairnel.Server/Page/counting.js';

const example = name => JSON.parse(readFileSync(new URL(`../../docs/example/${name}.json`, import.meta.url), 'utf8'));
const version = example('version');
const known = new Known('0.2', version, example('things'), version.maps.map(map => ({ ...map, ...example(map.name) })));

const lines = (...said) => said.map(line => JSON.stringify(line)).join('\n');
const plain = { version: '0.2', isKnown: true, lacks: [], otherwise: [] };
const session = (number, player = `p${number}`, more = {}) => ({ session: number, id: `s${number}`, player, version: '0.2', last: '2027-01-01T12:00:00Z', aside: 0, isOurs: false, traits: {}, ...more });
const began = (run, time = 0, more = {}) => ({ event: 'began', time, run, map: 'garden', ...more });
const at = (time, piece, x = 1, y = 1) => ({ event: 'at', time, piece, x, y });
const got = (time, thing, kind = 'letter', more = {}) => ({ event: 'reached', time, kind, thing, ...more });
const fight = (time, outcome, more = {}) => ({ event: 'fight', time, piece: 'pond', x: 9, y: 2, foe: 'heron', outcome, seconds: 10, ...more });
const counted = (...said) => count(known, read(lines(plain, ...said), known).sessions);

test('how long it took goes by the run, over all the sessions that it was played in', () => {
	const now = counted(session(1, 'p'), began('a'), at(100, 'wall'), session(2, 'p'), began('a'), got(20, 'for-the-toad'), session(3, 'q'), began('b', 5, { played: 600 }), got(65, 'for-the-toad'));
	assert.deepEqual([...now.byKey.get('letter/for-the-toad').who], [['p', 120], ['q', 660]]);
});

test('what somebody had from before is counted, but not when', () => {
	const now = counted(session(1), began('a'), got(0, 'for-the-toad', 'letter', { before: true }), session(2), began('b'), got(30, 'for-the-toad'));
	assert.deepEqual([now.funnels.get('far')[0].players, now.funnels.get('far')[0].when], [2, 30]);
});

test('somebody walked past a thing only if it was there when they were', () => {
	const lacking = { version: '0.1', isKnown: true, lacks: ['letter/for-the-moon'], otherwise: [] };
	const now = count(known, read(lines(plain, lacking, session(1), at(1, 'pond'), session(2, 'old', { version: '0.1' }), at(1, 'pond'), got(2, 'for-the-moon')), known).sessions);
	const moon = now.byKey.get('letter/for-the-moon');
	assert.deepEqual([moon.who.size, moon.passed, now.visits.get('pond')], [0, 1, 2]);
});

test('an event that meant something else is left alone', () => {
	const other = { version: '0.1', isKnown: true, lacks: [], otherwise: ['fight'] };
	const now = count(known, read(lines(plain, other, session(1), fight(5, 'won'), session(2, 'old', { version: '0.1' }), fight(5, 'won')), known).sessions);
	assert.equal(now.tables.get('foes')[0].values[0], 1);
});

test('a thing that has another name now is still that thing', () => {
	const renamed = new Known('0.3', version, [{ kind: 'letter', name: 'for-mr-toad', was: 'for-the-toad', title: 'A letter for Mr. Toad', piece: 'wall', x: 12, y: 3 }], []);
	const now = count(renamed, read(lines(plain, session(1), began('a'), got(7, 'for-the-toad')), renamed).sessions);
	assert.equal(now.byKey.get('letter/for-mr-toad').who.size, 1);
});

test('a table counts, shares and finds the middle', () => {
	const [heron] = counted(session(1), fight(10, 'lost'), fight(30, 'won', { seconds: 20 }), session(2), fight(9, 'won', { seconds: 30 }), fight(12, 'left')).tables.get('foes');
	assert.deepEqual([heron.names, heron.values], [['heron'], [2, 4, 0.5, 25]]);
});

test('the last place of each player is where they stopped', () => {
	const rows = counted(session(1, 'p'), at(1, 'wall'), at(5, 'pond'), session(2, 'p'), at(3, 'wall'), session(3, 'q'), at(1, 'pond')).tables.get('stops');
	assert.deepEqual(rows.map(row => [row.names[0], row.values[0]]), [['wall', 1], ['pond', 1]]);
});

test('whoever is looked at is ours or not, and some are left out', () => {
	const { sessions } = read(lines(plain, session(1, 'us', { isOurs: true }), at(1, 'wall'), session(2), at(1, 'wall'), session(3, 'slow', { traits: { slowly: true } }), at(1, 'wall'), { version: '9', isKnown: false, lacks: [], otherwise: [] }, session(4, 'x', { version: '9' })), known);
	assert.deepEqual(['all', 'players', 'ours'].map(who => count(known, sessions, who).players), [2, 1, 1]);
});

test('what stands out is said once enough have played', () => {
	const walk = n => Array.from({ length: n }, (_, i) => [session(i + 1), at(1, 'pond'), fight(5, i ? 'lost' : 'won')]).flat();
	assert.deepEqual(notices(known, counted(...walk(2))).map(notice => notice.text), []);
	assert.deepEqual(notices(known, counted(...walk(4))).map(notice => notice.text), [
		'4 players were in The Pond, and none of them got to “A letter for the moon”.',
		'Players won 25% of their fights with The Heron, in 4 tries.',
	]);
});

test('a session is told in words, and its way is on the map', () => {
	const [one] = read(lines(plain, session(1), began('a'), at(1, 'wall', 3.5, 1), fight(61, 'won'), at(70, 'nowhere')), known).sessions;
	assert.deepEqual(one.events.map(e => told(known, e)?.text).filter(Boolean), ['The Heron: won']);
	assert.deepEqual(wayOf(known, one).map(({ time, x, y }) => [time, x, y]), [[1, 3.5, 1], [61, 39, 2]]);
});

test('a stranger who names more places than there are costs nobody the map', () => {
	const many = Array.from({ length: 300_000 }, (_, i) => i);
	assert.deepEqual([greatest(many), least(many, Infinity), greatest([])], [299_999, 0, 0]);
	const now = counted(session(1), at(1, 'pond'), at(2, 'made-up'));
	assert.deepEqual([...now.visits], [['pond', 1]]);
	const { sessions } = read(lines(plain, session(1)) + '\n{"event":\n' + lines(at(1, 'pond')), known);
	assert.equal(sessions[0].events.length, 1);
});

const sorted = (bugs, groups) => sortedIn(bugs, readGroups(groups));
const bug = (number, more = {}, said = {}) => ({ number, isVouchedFor: true, bug: { text: `Report ${number}`, ...said }, ...more });

test('how far a report is goes by whose word it is, and then by its groups', () => {
	const groups = [{ name: 'a', text: '# a\n\nState: taken by somebody\nReports: 1, 2\n' }, { name: 'b', text: 'State: fixed in 1a2b3c\nReports: 2, 3' }, { name: 'c', text: 'State: gathering\nReports: 4' }];
	const states = sorted([1, 2, 3, 4, 5].map(n => bug(n)).concat(bug(6, { isVouchedFor: false }), bug(7, { isVouchedFor: false, evidence: [{}] }), bug(8, { sorting: { isToDiscuss: true, tags: [] } }), bug(9, { isVouchedFor: false, sender: { isProgram: true } })), groups);
	assert.deepEqual(Object.fromEntries(states.map(one => [one.number, one.state])), { 1: 'fixing', 2: 'fixing', 3: 'fixed', 4: 'sorted', 5: 'new', 6: 'untried', 7: 'waiting', 8: 'discuss', 9: 'waiting' });
	assert.deepEqual(states.map(one => one.number), [9, 8, 7, 6, 5, 4, 3, 2, 1]);
});

test('a report is done with until somebody says that it is not right yet, and a later fix answers that', () => {
	const fixed = when => ({ when, finding: { outcome: 'fixed', text: 'Higher now' }, files: [] }), no = when => ({ when, text: 'Too high' });
	const group = [{ name: 'a', text: 'State: fixed in 1a2b3c\nReports: 1, 2, 3, 4' }], stateOf = more => sorted([bug(1, more)], group)[0].state;
	assert.equal(stateOf({ evidence: [fixed('2027-01-01')], closed: { when: '2027-01-02' } }), 'closed');
	assert.equal(stateOf({ evidence: [fixed('2027-01-01')], objections: [no('2027-01-03')] }), 'again');
	assert.equal(stateOf({ evidence: [fixed('2027-01-01'), fixed('2027-01-04')], objections: [no('2027-01-03')] }), 'fixed');
	assert.equal(sorted([bug(1, { objections: [no('2027-01-03')] })], [])[0].state, 'again');
	assert.equal(fixOf({ evidence: [{ when: '2027-01-01', finding: { outcome: 'seen' } }] }), null);
	const history = threadOf({ evidence: [fixed('2027-01-01'), fixed('2027-01-04')], objections: [no('2027-01-03')], closed: { when: '2027-01-05', why: 'Right' } });
	assert.deepEqual(history.map(one => one.is + (one.number ?? '')), ['evidence1', 'objection', 'evidence2', 'closed']);
});

test('a report waits for whoever decides until they have, and then for a program until it has done something about that', () => {
	const suggestion = { number: 1, version: 1, at: '2027-01-01', text: 'Let her sit', isOpen: true, isWaiting: false }, thread = [{ id: 'a', at: '2027-01-02', who: 'emil', isPerson: true, isOwners: true, text: 'Yes' }];
	const stateOf = more => sorted([bug(1, { suggestions: [suggestion], ...more })], [{ name: 'a', text: 'State: gathering\nReports: 1' }])[0].state;
	assert.equal(stateOf({ suggestions: [{ ...suggestion, isWaiting: true }], isHeard: true }), 'decide');
	assert.equal(stateOf({ thread, isHeard: false }), 'talking');
	assert.equal(stateOf({ thread, isHeard: true }), 'sorted');
	assert.equal(stateOf({ thread, isHeard: false, closed: { when: '2027-01-03' } }), 'closed');
});

test('what others have said since somebody last looked is new to them', () => {
	const emil = { name: 'emil', isRun: true }, dora = { name: 'dora', isRun: false };
	// A program can call itself whatever it likes
	const one = bug(1, { thread: [{ at: '2027-01-01', who: 'emil', isPerson: false, isOwners: false }, { at: '2027-01-02', who: 'emil', isPerson: true, isOwners: true }, { at: '2027-01-03', who: 'dora', isPerson: true, isOwners: false }] });
	assert.deepEqual([undefined, '2027-01-01', '2027-01-03'].map(until => unreadOf(one, until, emil).length), [2, 1, 0]);
	assert.equal(unreadOf(bug(2), undefined, emil).length, 0);
	// What whoever runs the game answered in another program is no news to them
	const elsewhere = bug(3, { thread: [{ at: '2027-01-01', who: 'dora', isPerson: true, isOwners: false }, { at: '2027-01-02', isPerson: false, isOwners: true }] });
	assert.deepEqual([emil, dora].map(who => unreadOf(elsewhere, undefined, who).length), [1, 1]);
	// Somebody who has only looked on is told of nothing
	assert.equal(unreadOf(one, undefined, { name: 'cleo', isRun: false }).length, 0);
});

test('a report that is the same as another is as far as that one is', () => {
	const all = sorted([bug(1), bug(2, { sameAs: 1, isVouchedFor: false }), bug(3, { sameAs: 1, closed: { when: '2027-01-02' } }), bug(4, { sameAs: 9 })], [{ name: 'a', text: 'State: taken by somebody\nReports: 1' }]);
	assert.deepEqual(all.map(one => [one.number, one.state, one.first?.number, one.same.map(other => other.number), one.groups.map(group => group.name)]), [[4, 'new', undefined, [], []], [3, 'closed', 1, [], ['a']], [2, 'fixing', 1, [], ['a']], [1, 'fixing', undefined, [3, 2], ['a']]]);
});

test('a report is found by what it says, where it was and how it was sorted', () => {
	const [one] = sorted([bug(1005, { piece: 'pond', sorting: { isToDiscuss: true, tags: ['how people talk'], note: 'The toad is curt' } }, { text: 'DISCUSS: why?', marks: [{ shape: 'box', text: 'These cattails' }], about: { Where: 'by the reeds' } })], []);
	for (const words of ['1005', 'toad TALK', 'the pond', 'reeds why', 'cattails']) assert.ok(isAbout(known, one, words), words);
	assert.ok(!isAbout(known, one, 'toad heron'));
});

test('a report that only names a piece is there, and nowhere in it', () => {
	assert.deepEqual(whereOf(known, { about: { Details: 'Version: 0.2\nRoom: pond 12 4' } }), { piece: 'pond', place: null });
	assert.deepEqual(whereOf(known, { piece: 'pond', x: 1, y: 2 }), { piece: 'pond', place: [31, 2] });
	assert.deepEqual(whereOf(known, { about: {} }), { piece: null, place: null });
});

test('a group is as far as its text says, unless it waits for somebody', () => {
	const waiting = { suggestions: [{ number: 1, version: 1, isWaiting: true }], isHeard: true };
	const groups = readGroups([{ name: 'a', text: 'State: taken by somebody\nReports: 1' }, { name: 'b', text: 'State: ready\nReports: 2', ...waiting }, { name: 'c', text: 'State: fixed\nReports: 3', isHeard: false }, { name: 'd', text: 'State: fixed\nReports: 4', closed: { when: '2027-01-02' } }, { name: 'e', text: 'Nothing is said of that' }]);
	const all = sortedIn([1, 2, 3, 4].map(n => bug(n)), groups), stateOf = n => all.find(one => one.number === n).state;
	assert.deepEqual(groups.map(one => one.state), ['fixing', 'decide', 'talking', 'closed', 'sorted']);
	// One that is still open once its group is closed has nothing to wait for there
	assert.deepEqual([1, 2, 3, 4].map(stateOf), ['fixing', 'along', 'talking', 'new']);
	assert.deepEqual(groups.map(one => one.bugs.map(its => its.number)), [[1], [2], [3], [4], []]);
});

test('what is written about a group is its note without the lines that the page reads, and without headings that nothing is under', () => {
	const [group] = readGroups([{ name: 'the-pond', text: '# The pond\r\n\r\nState: ready\r\nReports: 1, 2\r\n\r\n## What was said\r\n- **1**, at the pond: Too deep!\r\n- **2**: Wet\r\n\r\n## What is wrong\r\n\r\n### Here\r\nIt has no end.\r\n```\r\n# no heading\r\n```\r\n\r\n## What was done\r\n\r\n' }]);
	assert.equal(group.title, 'The pond');
	assert.deepEqual(partsOf(group.note).map(part => [part.title, part.level]), [['What was said', 2], ['What is wrong', 2], ['Here', 3]]);
	assert.equal(partsOf(group.note).at(-1).text, 'It has no end.\n```\n# no heading\n```');
});

test('a note of any length and shape is taken apart at once', () => {
	const began = performance.now();
	partsOf('# a\n'.repeat(64000));
	partsOf(`#${' '.repeat(60000)}`);
	readGroups([{ name: 'a', text: `#${' \t'.repeat(30000)}\n${'#\n'.repeat(30000)}` }]);
	assert.ok(performance.now() - began < 1500);
});

test('only what the reports of a group say themselves is a repetition', () => {
	const bugs = [bug(1, {}, { text: 'Too deep, and wet' }), bug(2, {}, { text: '', marks: [{ text: 'A hole' }] })], isSame = text => isRepeated({ bugs }, { title: 'A part', text });
	assert.ok(isSame('- **1**, at the pond: Too deep,\n  and wet\n- **2**: A hole'));
	assert.ok(!isSame('- **1**: It is a step higher now\n- **2**: A hole'));
	assert.ok(!isSame('- **3**: A hole'));
	assert.ok(!isSame('It is too deep, and wet'));
});

test('a question waits for others and for its day, and those that the most wait for come first', () => {
	const one = (number, more) => ({ number, title: 'Why?', text: '', ...more }), suggestions = [{ number: 1, version: 1, isWaiting: true }];
	const all = readQuestions([one(1, { suggestions }), one(2, { after: [3], suggestions }), one(3), one(4, { closed: { when: '2027-01-01' } }), one(5, { after: [4] }), one(6, { until: '2027-02-01' }), one(7, { until: '2027-01-02' }), one(8, { isHeard: false, until: '2027-02-01' }), one(9, { isHeard: false, suggestions })], '2027-01-02');
	assert.deepEqual(Object.fromEntries(all.map(its => [its.number, its.state])), { 1: 'decide', 2: 'later', 3: 'discuss', 4: 'closed', 5: 'discuss', 6: 'later', 7: 'discuss', 8: 'talking', 9: 'decide' });
	assert.deepEqual([all[0].number, all[0].holds, idOf(all[0])], [3, [2], 'question/3']);
});

test('a report that a question came from waits for that, until it is settled', () => {
	const ask = closed => readQuestions([{ number: 9, title: 'Why?', reports: [1, 2, 3, 77], closed }], '2027-01-02');
	const bugs = () => [bug(1, { sorting: { isToDiscuss: true, tags: [] } }), bug(2, { isVouchedFor: false }), bug(3, { suggestions: [{ number: 1, version: 1, isWaiting: true }], isHeard: true })];
	const open = ask(), states = sortedIn(bugs(), [], open);
	assert.deepEqual(states.map(one => [one.number, one.state]), [[3, 'decide'], [2, 'asked'], [1, 'asked']]);
	assert.deepEqual(open[0].bugs.map(one => one.number), [1, 2, 3]);
	assert.deepEqual(sortedIn(bugs(), [], ask({ when: '2027-01-02' })).map(one => one.state), ['decide', 'untried', 'discuss']);
});

test('what is different about a page is shown with what stands beside it', () => {
	const part = word => ({ is: { '-': 'goes', '+': 'comes' }[word[0]] ?? 'stays', text: word }), said = words => placesOf(words.split(' ').map(part)).map(place => place.map(one => one.text).join(' '));
	assert.deepEqual(said('a b -c +d e f g h +i'), ['b -c +d e', 'h +i']);
	assert.deepEqual(said('a b'), []);
	assert.deepEqual(said('-a b +c'), ['-a b +c']);
	// What was left out of a list of them keeps what is on either side of it apart
	assert.deepEqual(placesOf(['', '-a', '+b', '', '-c', ''].map(part)).map(place => place.map(one => one.text).join(' ')), ['-a +b', '-c']);
});

test('a decision is to be built until it is, or until nothing of it stands any more', () => {
	const decisions = [{ number: 1 }, { number: 2, overturns: [1] }, { number: 3, built: {} }, { number: 4, isSlip: true }, { number: 5, overturns: [2] }], pages = [{ parts: [{ decision: 2 }, { decision: 5 }] }];
	assert.deepEqual(toBuild({ pages, decisions }).map(one => one.number), [2, 5]);
	assert.deepEqual(overturnedBy(decisions, 1), [2]);
});
