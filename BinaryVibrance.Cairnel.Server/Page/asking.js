// How the page asks the server for things, always as whoever is signed in

/** Something that the server wouldn't do, said so that it can be shown. */
export class Trouble extends Error {
	/** @param status what the server answered, if it did */
	constructor(text, status) {
		super(text);
		this.status = status;
	}
}

const meanings = {
	401: "You aren't signed in any more, or that isn't for you to do.",
	404: "That isn't there any more.",
	409: 'There is one of that name already, or somebody else was quicker.',
	413: 'That is too big.',
	429: 'That was a lot at once. Try again in a while.',
	507: 'There is no room left for it.',
};

async function check(answer) {
	if (answer.ok) return answer;
	const said = answer.headers.get('Content-Type')?.includes('json') ? await answer.json().catch(() => null) : null;
	throw new Trouble(said?.problems?.join(' ') ?? meanings[answer.status] ?? `That didn't work, and the server only says ${answer.status}.`, answer.status);
}

const fetched = (path, how) => fetch(path, how).catch(() => { throw new Trouble("The server doesn't answer. Look whether you are online."); }).then(check);

export const ask = async path => (await fetched(path)).json();

export const askText = async path => (await fetched(path)).text();

/** Have the server keep a text as it is. */
export async function changeText(method, path, text) { await fetched(path, { method, headers: { 'Content-Type': 'text/markdown' }, body: text }); }

/** Have the server change something. */
export async function change(method, path, what) {
	const answer = await fetched(path, { method, ...what && { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(what) } });
	return answer.headers.get('Content-Type')?.includes('json') ? answer.json() : null;
}
