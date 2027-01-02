// What is said about a bug report: how it is sent, and how it looks
import { change } from './asking.js';
import { html } from './html.js';
import { notes } from './markdown.js';

// What it goes by, so that one that is sent twice is said once
const newId = () => [...crypto.getRandomValues(new Uint8Array(16))].map(byte => byte.toString(16).padStart(2, '0')).join('');

/**
 * Say something about a bug report.
 * @param what has text, answers and comments, of which at least one says something
 * @returns what it goes by, for whoever wants to take it back
 */
export async function say(game, number, what) {
	const id = newId();
	game.take(await change('PUT', `${game.path}/bugs/${number}/thread/${id}`, what));
	return id;
}

export async function takeBack(game, number, id) { game.take(await change('DELETE', `${game.path}/bugs/${number}/thread/${id}`)); }

/** An answer to a suggestion, as the server takes it. */
export const answerTo = ({ number, version }, says, text) => ({ suggestion: number, version, says, ...text && { text } });

/** What each answer is called, and what comes of it. */
export const words = { yes: 'Yes', no: 'No', words: 'Another way', talk: 'Discuss' };
export const next = (bug, says) => says === 'talk' ? 'It is with triage, and comes back with an answer.' : says === 'no' ? bug.sender?.isTrusted ? 'It stays as it is, and triage closes it.' : 'It stays as it is, and is closed.' : 'Triage has it put right.';

/** Who said something. What a program calls itself is only what it says. */
export const nameOf = ({ by, as }) => by ?? as ?? 'Triage';
export const faceOf = (one, size = '') => html`<span class="face ${!one.by && 'bot'} ${size}" aria-hidden="true">${nameOf(one).replace(/[^a-z0-9]/gi, '').slice(0, one.by ? 2 : 1).toUpperCase() || '?'}</span>`;

/** A suggestion, and the other ways that there are, each of which can be chosen if it can be answered here. */
export const suggested = (bug, one, choose) => html`<div class="sug">${one.title && html`<p class="b">${one.title}</p>`}${notes(one.text)}${one.others?.length > 0 && html`<p class="alts"><span>or</span>${one.others.map(other => choose ? html`<button class="alt" data-do="${choose}" data-number="${bug.number}" data-suggestion="${one.number}" data-text="${other}">${other}</button>` : html`<span class="alt">${other}</span>`)}</p>`}</div>`;
