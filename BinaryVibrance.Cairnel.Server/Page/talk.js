// What is said about a bug report, a group of them or a question: how it is sent, and how it looks
import { change, Trouble } from './asking.js';
import { calledOf, idOf, pathOf } from './counting.js';
import { html } from './html.js';
import { icon } from './icons.js';
import { notes } from './markdown.js';
import { changesOf } from './parts.js';

// What it goes by, so that one that is sent twice is said once
const newId = () => [...crypto.getRandomValues(new Uint8Array(16))].map(byte => byte.toString(16).padStart(2, '0')).join('');

// What couldn't be sent, or so it seemed. The same once more goes by the same, as it may have come through
const tried = new Map();

/**
 * Say something about a bug report or a group.
 * @param what has text, answers and comments, of which at least one says something
 * @returns what it goes by, for whoever wants to take it back
 */
export async function say(game, its, what) {
	const path = `${game.path}/${pathOf(its)}/thread`, body = JSON.stringify(what), was = tried.get(path), id = was?.body === body ? was.id : newId();
	tried.set(path, { body, id });
	try { game.take(await change('PUT', `${path}/${id}`, what)); } catch (e) { throw e instanceof Trouble ? new Trouble(`${calledOf(its)}: ${e.message}`, e.status) : e; }
	tried.delete(path);
	return id;
}

export async function takeBack(game, its, id) { game.take(await change('DELETE', `${game.path}/${pathOf(its)}/thread/${id}`)); }

/** An answer to a suggestion, as the server takes it. */
export const answerTo = ({ number, version }, says, text) => ({ suggestion: number, version, says, ...text && { text } });

/**
 * Keeps somebody from saying yes to what came in just as they pressed. Whoever shows what there is to decide about something says each time what that is,
 * and asks before any of it is answered.
 */
export class Steady {
	#shown = new Map();
	#isDrawn = false;

	/** Say that what there was when somebody came here is all shown. Whatever else comes after that is new to them. */
	drawn() { this.#isDrawn = true; }

	show(its, waiting) {
		const was = this.#shown.get(idOf(its)), what = new Set(waiting.map(one => `${one.number}.${one.version}`));
		this.#shown.set(idOf(its), { what, when: (was || this.#isDrawn) && !what.isSubsetOf(was?.what ?? new Set()) ? Date.now() : was?.when ?? 0 });
	}

	check(its) { if (Date.now() - (this.#shown.get(idOf(its))?.when ?? 0) < 1000) throw new Trouble(`${calledOf(its)} changed just as you pressed. Look at it again, and then say it once more.`); }
}

/** What each answer is called, and what comes of it. */
export const words = { yes: 'Accepted', no: 'Left as it is', words: 'Another way', talk: 'To discuss' };
export const next = (its, says, isAlone = true) => says === 'talk' ? 'It is with triage, and comes back with an answer.' : its.isQuestion ? its.closed ? its.decisions ? 'It is settled.' : 'It stays as it is.' : says === 'yes' ? 'That is settled.' : says === 'no' ? 'That stays as it is.' : 'Triage goes by that.' : its.numbers ? says === 'no' ? 'Triage leaves that as it is.' : 'Triage goes by that.' : says === 'no' ? !isAlone ? 'That stays as it is.' : its.isVouchedFor ? 'It stays as it is, and triage closes it.' : 'It stays as it is, and is closed.' : 'Triage has it put right.';

/** Who said something. What a program calls itself is only what it says. */
export const nameOf = ({ by, as }) => by ?? as ?? 'Triage';
export const faceOf = (one, size = '') => html`<span class="face ${!one.by && 'bot'} ${size}" aria-hidden="true">${nameOf(one).replace(/[^a-z0-9]/gi, '').slice(0, one.by ? 2 : 1).toUpperCase() || '?'}</span>`;

/** A suggestion that nobody has to answer any more, with what it would have changed in what is settled, and the other ways that there were. */
export const suggested = (game, one) => html`<div class="sug">${one.title && html`<p class="b">${one.title}</p>`}${notes(one.text)}${one.settles && changesOf(game, one.settles)}${Object.entries(one.otherSettles ?? {}).map(([other, its]) => html`<details class="more-of" data-is="${one.number}${other}"><summary>What &ldquo;${other}&rdquo; would change</summary>${notes(its.why)}${changesOf(game, its)}</details>`)}${one.others?.length > 0 && html`<p class="alts"><span>or</span>${one.others.map(other => html`<span class="alt">${other}</span>`)}</p>`}</div>`;

/** What opens a suggestion somewhere else, and the link that does, or null if nothing is there for its kind. */
export function openedBy(openers, number, { kind, number: suggestion }) {
	const its = kind && openers.find(one => one.kind === kind);
	return its ? { title: its.title, link: its.link.replaceAll('{report}', number).replaceAll('{suggestion}', suggestion) } : null;
}

/**
 * The same to be pressed, for what was suggested about a report. One that is for a program stays on this page, as the browser only hands it on.
 * @param c what it looks like
 */
export function opening(game, { number, bug }, one, { says = 'Open', c = 'ac out' } = {}) {
	const its = bug && openedBy(game.openers, number, one);
	return its && html`<a class="${c}" href="${its.link}" ${its.link.startsWith('https:') && html`target="_blank" rel="noopener noreferrer"`}>${icon('out')}${says} in ${its.title}</a>`;
}
