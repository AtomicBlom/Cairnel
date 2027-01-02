// A plan whose parts are agreed one at a time, in the inbox and on its own page
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { asksOf, homeOf, readPlans, readQuestions, sumOfPlan, toBuild } from '../../BinaryVibrance.Cairnel.Server/Page/counting.js';
import { waitingFor } from '../../BinaryVibrance.Cairnel.Server/Page/inbox.js';
import { howFarIs } from '../../BinaryVibrance.Cairnel.Server/Page/parts.js';
import { plan as planPage } from '../../BinaryVibrance.Cairnel.Server/Page/plan.js';
import { page } from '../../BinaryVibrance.Cairnel.Server/Page/settled.js';
import { cards } from '../../BinaryVibrance.Cairnel.Server/Page/asks.js';
import { show } from '../../BinaryVibrance.Cairnel.Server/Page/html.js';

const when = '2027-01-02T10:00:00Z', edit = (name, ...texts) => ({ name, was: 0, title: 'So', parts: texts.map(text => ({ is: 'comes', text })) });
const asked = (number, names, more = {}) => ({ number, title: `Number ${number}`, text: 'x', when, came: when, suggestions: [{ number: 1, version: 1, at: when, title: 'So', text: 'Because', isOpen: true, isWaiting: true, settles: { pages: names.map(name => edit(name, 'The dam breaks.')) } }], ...more });
const part = (name, step = 'toWrite', page) => ({ name: `the-flood/${name}`, title: `Of ${name}`, step, page }), says = (text, decision) => ({ version: decision, when, parts: [{ is: 'stays', text, decision }] });
const flood = (...parts) => ({ name: 'the-flood', version: 1, title: 'The flood', text: 'The pond runs over.', when, parts });

function gameOf(plans, questions, more = {}) {
	const all = readQuestions(questions, '2027-01-02'), its = readPlans(plans, all);
	return { name: 'snail', path: '/games/snail', isRun: true, isSorted: true, me: {}, unread: () => [], pages: [], decisions: [], openers: [], questions: all, plans: its, groups: [], all: [...its, ...all], pageOf: name => { const one = its.flatMap(plan => plan.parts).find(part => part.name === name); return one && { ...one.page, name, title: one.title }; }, ...more };
}
const textOf = made => { const element = { querySelectorAll: () => [] }; show(element, made); return element.innerHTML; };

test('the parts of a plan that are to be agreed are one thing in the inbox, in their order and with their numbers', () => {
	const game = gameOf([flood(part('dam', 'built', says('So.', 1)), part('heron', 'asked'), part('toad'), part('pond', 'asked'))], [asked(5, ['the-flood/pond', 'the-weather']), asked(6, ['the-flood/heron']), asked(7, ['the-weather'])]);
	const [plan] = game.plans;
	assert.deepEqual(waitingFor(game).decide.map(one => one.number ?? one.name), ['the-flood', 7]);
	assert.deepEqual(asksOf(plan).map(ask => [ask.n, ask.its.number, ask.how]), [[2, 6, 'open'], [4, 5, 'open']]);
	assert.equal(homeOf(game.questions.find(one => one.number === 7)), null);
	assert.deepEqual(sumOfPlan(plan), { all: 4, agreed: 1, built: 1 });
	assert.equal(howFarIs(plan), 'Plan of 4 parts, 1 agreed, 1 in the game');
});

test('two questions about one part have a number each, and one that waits for the other says for which', () => {
	const game = gameOf([flood(part('dam', 'asked'), part('heron', 'asked'))], [asked(5, ['the-flood/dam']), asked(6, ['the-flood/dam']), asked(7, ['the-flood/heron'], { after: [6] })]);
	assert.deepEqual(asksOf(game.plans[0]).map(ask => [ask.n, ask.its.number, ask.how, ask.first]), [[1, 5, 'open', []], [2, 6, 'open', []], [3, 7, 'after', [2]]]);
});

test('a question stands by itself once its plan is closed, and one that was settled isn’t among those of the plan', () => {
	const closed = gameOf([{ ...flood(part('dam', 'built', says('So.', 1))), closed: { when, why: 'Done' } }], [asked(5, ['the-flood/dam'])]);
	assert.deepEqual([homeOf(closed.questions[0]), closed.plans[0].questions.length], [null, 0]);
	const settled = gameOf([flood(part('dam', 'agreed', says('So.', 1)))], [asked(5, ['the-flood/dam'], { closed: { when } })]);
	assert.deepEqual([settled.questions[0].plan, settled.questions[0].nth, settled.plans[0].questions.length], [settled.plans[0], 1, 0]);
});

test('what was agreed about a part is still to be built', () => {
	const decisions = [{ number: 1, overturns: [] }, { number: 2, overturns: [1] }];
	assert.deepEqual(toBuild({ pages: [], plans: [flood(part('dam', 'agreed', says('So.', 1)), part('toad'))], decisions }).map(one => one.number), [1, 2]);
});

test('a plan shows what was agreed, what is asked and what is still to be written', () => {
	const game = gameOf([flood(part('dam', 'agreed', { ...says('The **dam** breaks.', 1), toCheck: [3] }), part('heron', 'asked'), part('toad'))], [asked(6, ['the-flood/heron'])]);
	game.plans[0].parts[1].questions = [6];
	const made = textOf(planPage(game, ['the-flood'], {}).made);
	for (const one of ['The <strong>dam</strong> breaks.', 'It still holds', '#/snail/question/6', 'Nothing has been suggested for it yet', '#/snail/plan/the-flood/dam', 'To decide']) assert.ok(made.includes(one), one);
	assert.ok(textOf(page(game, ['the-flood/dam'], {}).made).includes('The flood'));
	assert.ok(textOf(page(game, ['the-flood/toad'], {}).made).includes('Nothing has been agreed'));
	assert.ok(textOf(planPage(game, ['the-drought'], {}).made).includes('no such plan'));
});

test('what comes back after it was talked about shows what is new before all of it', () => {
	const game = gameOf([flood(part('dam', 'asked'))], [asked(5, ['the-flood/dam'])]), [its] = game.questions, [one] = its.suggestions;
	const made = () => textOf(cards(game, its, asksOf(its), () => false, []));
	assert.ok(!made().includes('New since you answered'));
	one.before = { version: 1, at: when, text: 'Because', pages: [{ name: 'the-flood/dam', was: 0, parts: [{ is: 'stays', text: 'The dam breaks. ' }, { is: 'comes', text: 'The toad swims.' }] }] };
	assert.match(made(), /New since you answered[^]*<ins>The toad swims\.<\/ins>[^]*<summary>All of it/);
	// What else has changed can't be folded away, as nobody would know of it
	one.before.isMore = true;
	assert.match(made(), /New since you answered[^]*All of it, as something else has changed too/);
	assert.ok(!made().includes('<summary>All of it'));
	one.before = { version: 1, at: when, text: 'Because' };
	assert.ok(!made().includes('New since you answered'));
});
