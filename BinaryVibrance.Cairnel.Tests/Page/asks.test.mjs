// What a report asks of whoever runs the game, and what the page makes of what they pick and write over
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { accepted, acceptAll, choiceOf, openOf, sumOf } from '../../BinaryVibrance.Cairnel.Server/Page/asks.js';
import { asksOf, changesIn, homeOf, openAsksOf, quotedIn, waysOf } from '../../BinaryVibrance.Cairnel.Server/Page/counting.js';
import { waitingFor } from '../../BinaryVibrance.Cairnel.Server/Page/inbox.js';

const suggestion = (number, more = {}) => ({ number, version: 1, at: '2027-01-02T10:00:00Z', text: `The ${number}th`, isOpen: true, isWaiting: true, ...more });
const said = (says, more = {}) => ({ isWaiting: false, answer: { says, at: '2027-01-02T11:00:00Z', ...more } });
const report = (number, ...suggestions) => ({ number, questions: [], suggestions });
function question(number, reports, ...suggestions) {
	const its = { number, isQuestion: true, title: `Number ${number}?`, reports: reports.map(one => one.number), bugs: reports, suggestions };
	for (const bug of reports) bug.questions.push(its);
	return its;
}
const hows = its => asksOf(its).map(ask => `${ask.n} ${ask.how}`);

test('a report asks what was suggested for it, and then the questions that came from it', () => {
	const bug = report(1001, suggestion(1, { asks: 'Who carried it?', quote: 'why is it lying here' }), suggestion(2, { isOpen: false, isWaiting: false }));
	question(1002, [bug], suggestion(1));
	question(1003, [bug]);
	question(1004, [bug], suggestion(1, said('no'))).closed = { when: '2027-01-02T11:00:00Z' };
	question(1005, [bug]).closed = { when: '2027-01-02T11:00:00Z' };
	assert.deepEqual(asksOf(bug).map(ask => [ask.n, ask.id, ask.title, ask.how]), [[1, 'bug/1001/1', 'Who carried it?', 'open'], [2, 'question/1002/1', 'Number 1002?', 'open'], [3, 'question/1003/0', 'Number 1003?', 'bare'], [4, 'question/1004/1', 'Number 1004?', 'said']]);
	assert.deepEqual(asksOf({ ...bug, first: report(1000) }), []);
});

test('what comes after something else opens with a yes, and is made again after anything else', () => {
	const after = (answer, more = {}) => hows(report(1, suggestion(1, answer), suggestion(2, { after: [1], isWaiting: answer.answer?.says === 'yes', ...more })));
	assert.deepEqual(after({}), ['1 open', '2 after']);
	assert.deepEqual(after(said('yes')), ['1 said', '2 open']);
	assert.deepEqual(after(said('no')), ['1 said', '2 again']);
	assert.deepEqual(after(said('words')), ['1 said', '2 again']);
	assert.deepEqual(after(said('talk')), ['1 talking', '2 after']);
	assert.deepEqual(asksOf(report(1, suggestion(1), suggestion(2, { after: [1], isWaiting: false })))[1].first, [1]);
});

test('a report has nothing to decide any more once all of it was answered and triage has seen that', () => {
	const bug = { ...report(1, suggestion(1, said('yes'))), isHeard: false };
	assert.deepEqual([openAsksOf(bug).length, openAsksOf({ ...bug, isHeard: true }).length, openAsksOf({ ...bug, isHeard: true, suggestions: [...bug.suggestions, suggestion(2)] }).length], [1, 0, 2]);
});

test('only a question that came from one report is asked along with it', () => {
	const one = report(1), two = report(2);
	assert.equal(homeOf(question(3, [one])), one);
	assert.equal(homeOf(question(4, [one, two])), null);
	assert.equal(homeOf(question(5, [])), null);
	assert.equal(homeOf(question(6, [{ ...report(7), closed: {} }])), null);
	assert.equal(homeOf(one), null);
});

test('a question is in the inbox with the report that it came from, and by itself if there are more', () => {
	const bug = { ...report(1), state: 'asked' }, other = { ...report(2), state: 'asked' }, its = (number, ...from) => Object.assign(question(number, from, suggestion(1)), { state: 'decide' });
	const questions = [its(3, bug), its(4, bug, other)], game = { isRun: true, unread: () => [], questions, all: [...questions, bug, other] };
	assert.deepEqual(waitingFor(game).decide.map(one => one.number), [4, 1]);
	assert.deepEqual(waitingFor({ ...game, isRun: false }).decide, []);
});

test('the words that a question came from are marked wherever the lines break, and each word only once', () => {
	const text = 'Why is it here?  Did a\nfrog carry it?';
	assert.deepEqual(quotedIn(text, [{ n: 2, quote: 'Did a frog carry it?' }, { n: 1, quote: 'is it here?' }]), [{ text: 'Why ' }, { text: 'is it here?', n: 1 }, { text: '  ' }, { text: 'Did a\nfrog carry it?', n: 2 }]);
	assert.deepEqual(quotedIn(text, [{ n: 1, quote: 'Did a toad' }, { n: 2 }]), [{ text }]);
	assert.deepEqual(quotedIn(text, [{ n: 1, quote: 'Why is it here?' }, { n: 2, quote: 'it here? Did a' }]).filter(piece => piece.n).length, 1);
	assert.deepEqual(quotedIn('', []), []);
});

test('what somebody wrote over is shown by what goes and what comes, and as another text if little of it stays', () => {
	const was = 'It went down the drain, like the pencil did.', now = 'It went down the well, like the pencil did.', parts = changesIn(was, now);
	assert.equal(parts.filter(part => part.is !== 'comes').map(part => part.text).join(''), was);
	assert.equal(parts.filter(part => part.is !== 'goes').map(part => part.text).join(''), now);
	assert.deepEqual([parts.find(part => part.is === 'goes').text.trim(), parts.find(part => part.is === 'comes').text.trim()], ['drain,', 'well,']);
	assert.equal(changesIn(was, 'A frog has it now, and nobody knows why.'), null);
});

test('what triage suggests is taken until something else is picked, and only for as long as it is the same', () => {
	const game = { name: 'snail' }, bug = report(1, suggestion(1, { title: 'Yes', others: ['By a frog'] })), [ask] = asksOf(bug);
	assert.deepEqual(waysOf(ask).map(way => way.says), ['yes', 'words', 'no']);
	assert.deepEqual(accepted(game, ask), { says: 'yes' });
	choiceOf(game, ask).way = 1;
	assert.deepEqual(accepted(game, ask), { says: 'words', text: 'By a frog' });
	choiceOf(game, ask).way = 2;
	assert.deepEqual(accepted(game, ask), { says: 'no' });
	const [anew] = asksOf(report(1, suggestion(1, { version: 2, others: ['By a toad'] })));
	assert.deepEqual(accepted(game, anew), { says: 'yes' });
	choiceOf(game, ask).way = 0;
});

test('the button for all of it says which those are that can be answered now', () => {
	const of = (...more) => asksOf(report(1, ...more.map((one, i) => suggestion(i + 1, one))));
	assert.equal(acceptAll(of({}, {})), 'Accept both');
	assert.equal(acceptAll(of({}, {}, {})), 'Accept all 3');
	assert.equal(acceptAll(of({}, {}, { after: [2], isWaiting: false })), 'Accept 1 and 2');
	assert.equal(acceptAll(of(said('yes'), {}, {})), 'Accept the other 2');
	assert.equal(openOf(of(said('yes'), {})).length, 1);
});

test('what came of them is said in a line', () => {
	const of = (...all) => sumOf(all.map(says => ({ says })));
	assert.deepEqual([of('yes'), of('yes', 'words'), of('no', 'no', 'no'), of('yes', 'talk', 'no', 'yes')], ['Accepted', 'Both accepted', 'All 3 left as it is', '2 accepted, 1 back with triage, 1 left as it is']);
});
