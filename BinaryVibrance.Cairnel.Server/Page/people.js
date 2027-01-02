// Who has to do with what: the people and the keys of a game, everybody who may sign in, and the games
import { ask, change } from './asking.js';
import { day, html, plural, size } from './html.js';
import { face, select, to } from './parts.js';

const roles = [['look', 'May look'], ['sort', 'May look and sort'], ['run', 'Runs it']];
const mine = { look: 'You can look', sort: 'You can look and sort', run: 'Yours' };
const rights = [['', 'Only what they are invited to'], ['adds', 'May add games'], ['owns', 'Runs the server']];
// What a key can do, one thing at a time
const scopes = {
	send: 'Sends sessions and bug reports, as a stranger', trusted: 'Sends them as yours, and answers for you', version: 'Uploads versions', read: 'Reads everything',
	report: 'Reports what a program found', sort: 'Says what reports are about, and closes them', suggest: 'Suggests and talks', group: 'Takes on what is to be built, and writes groups and the log', delete: 'Deletes sessions and reports',
};
// What keys are usually for
const uses = [
	['send', 'In the game', ['send'], 'It goes out with the game, so anybody can find it. What comes with it is a stranger’s word.'],
	['trusted', 'On your own computers', ['trusted'], 'What comes with it is taken for yours. Keep it out of every copy that you give away.'],
	['version', 'Where versions are built', ['version'], 'Uploads versions.'],
	['work', 'Sorting and fixing', ['read', 'report', 'sort', 'suggest', 'group'], 'For programs that deal with bug reports. What they report or suggest waits for you.'],
	['read', 'Only looking', ['read'], 'Reads everything, and changes nothing.'],
];
const useOf = its => uses.find(([, , all]) => all.length === its.length && all.every(one => its.includes(one)));
const nameOfKey = its => useOf(its)?.[1] ?? 'For a program';

/**
 * A new key as the file that programs look for, so that nobody has to know how that is written: the server's address on one line, and the key on the next.
 * @param its what the key can do
 * @param at the address of the server
 */
export const fileOfKey = (its, key, at) => ({ name: `${useOf(its)?.[0] ?? 'work'}-server.txt`, text: `${at}\n${key}\n` });

function newKey(game, { key, scopes: its, for: what }) {
	const { name, text } = fileOfKey(its, key, location.origin);
	return html`<div class="asked"><p>This is the key (${what}). Keep it now, as nobody can be shown it again.</p><p><code class="key">${key}</code></p>
		<p><a class="btn main" href="data:text/plain;charset=utf-8,${encodeURIComponent(text)}" download="${name}">Download ${name}</a> <button class="btn" data-do="copy">Copy only the key</button> <button class="btn" data-do="done">I have it</button></p>
		<p class="q s">The file has the address of this server and the key. ${name === 'work-server.txt' ? html`The command cairnel looks for it in <code>%LOCALAPPDATA%\\BinaryVibrance\\Cairnel\\${game.name}</code> on Windows, and in <code>~/.local/share/BinaryVibrance/Cairnel/${game.name}</code> on Linux.` : 'Put it where the program that it is for looks for it.'}</p></div>`;
}

const invite = (options, value) => html`<form class="invite" data-submit="invite"><input name="name" required autocomplete="off" spellcheck="false" placeholder="Somebody's name on GitHub" aria-label="Somebody's name on GitHub">${select('What they may do', 'may', value, options)}<button class="btn">Invite</button></form>`;

export async function crew(game, me, memory) {
	const openersAt = `${game.path}/openers`, [people, keys, openers] = await Promise.all([ask(`${game.path}/people`), ask(`${game.path}/keys`), ask(openersAt)]);
	game.openers = openers;
	// Somebody else may have changed them meanwhile
	const putOpeners = async (but, ...more) => change('PUT', openersAt, [...(await ask(openersAt)).filter(one => one.kind !== but), ...more]);
	const make = async (its, note) => { memory.key = { ...await change('POST', `${game.path}/keys`, { scopes: its, ...note.trim() && { note: note.trim() } }), scopes: its, for: nameOfKey(its).toLowerCase() }; };
	return {
		title: 'People and keys',
		made: html`<h2>People and keys</h2><p class="sum">Who can see ${game.title} here, and what sends to it.</p>
			<div class="head"><h3>People</h3></div>
			<div class="lot">${people.map(person => html`<div>${face(person.name)}<span class="grow">${person.name}<span>${person.name === me.name ? 'You' : person.hasBeenIn ? '' : "Hasn't signed in yet"}</span></span>${select(`What ${person.name} may do`, 'role', person.role, roles, html`data-change="role" data-id="${person.id}"`)}<button class="btn" data-do="remove" data-id="${person.id}" data-sure="Yes, remove">Remove</button></div>`)}
				${!people.length && html`<div><span class="grow">Nobody has been asked in yet<span>It is run by whoever has the server.</span></span></div>`}</div>
			${invite(roles, 'look')}
			<div class="head"><h3>Keys, for programs</h3></div>
			<div class="lot">${keys.map(key => html`<div><span class="grow">${nameOfKey(key.scopes)}${key.note && html`, ${key.note}`}<span>${useOf(key.scopes)?.[3] ?? `${key.scopes.map(scope => scopes[scope]).join('. ')}.`} Made on ${day(key.made)}${key.by && html` by ${key.by}`}.</span></span><button class="btn" data-do="delete" data-id="${key.id}" data-sure="Yes, delete">Delete</button></div>`)}${!keys.length && html`<div><span class="grow">There are none yet.</span></div>`}</div>
			${memory.key ? newKey(game, memory.key)
				: html`<form class="invite" data-submit="make">${select('What the key is for', 'use', 'trusted', uses.map(([id, name]) => [id, name]))}<input name="note" maxlength="200" placeholder="Where it goes, if you like" aria-label="Where it goes"><button class="btn">Make a key</button></form>
				<details class="more-of"><summary>Choose what a key can do</summary><form data-submit="makeWith">${Object.entries(scopes).map(([scope, what]) => html`<label class="scope"><input type="checkbox" name="${scope}"><span><b>${scope}</b> <span class="q">${what}</span></span></label>`)}<div class="invite"><input name="note" maxlength="200" placeholder="Where it goes, if you like" aria-label="Where it goes"><button class="btn">Make a key</button></div></form></details>`}
			<div class="head"><h3>Links to the files of the game</h3></div>
			<p class="sum">What is written here often names a file of the game's repository, such as <code>docs/the-pond.md</code>. If you say where those can be seen, it becomes a link.</p>
			<form class="invite" data-submit="files"><input name="files" type="text" maxlength="300" autocomplete="off" spellcheck="false" value="${game.files}" placeholder="https://github.com/somebody/a-game/blob/main/{path}" aria-label="Where the files can be seen, with {path} where the name of one goes"><button class="btn">Save</button></form>
			<div class="head"><h3>Opening suggestions in another program</h3></div>
			<p class="sum">A suggestion can say of what kind it is. If a program of yours shows that kind in its own way, whoever looks at one gets a link that opens it there, if they have it on their computer.</p>
			<div class="lot">${openers.map(({ kind, title, link }) => html`<div><span class="grow">${title}<span>Opens what is of the kind <b>${kind}</b>, with <code>${link}</code></span></span><button class="btn" data-do="close" data-kind="${kind}" data-sure="Yes, remove">Remove</button></div>`)}</div>
			<form class="invite" data-submit="open"><input name="kind" required maxlength="40" autocomplete="off" spellcheck="false" placeholder="The kind" aria-label="The kind of suggestion"><input name="title" required maxlength="40" autocomplete="off" placeholder="What the program is called" aria-label="What the program is called"><input name="link" required maxlength="300" autocomplete="off" spellcheck="false" placeholder="my-program://{report}/{suggestion}" aria-label="The link that opens it"><button class="btn">${openers.length ? 'Add or change' : 'Add it'}</button></form>`,
		does: {
			role: ({ id }, { value }) => change('PUT', `${game.path}/people/${id}`, { role: value }),
			remove: ({ id }) => change('DELETE', `${game.path}/people/${id}`),
			invite: ({ name, may }) => change('POST', `${game.path}/people`, { name: name.trim(), role: may }),
			delete: ({ id }) => change('DELETE', `${game.path}/keys/${id}`),
			make: ({ use, note }) => make(uses.find(([id]) => id === use)[2], note),
			makeWith: ({ note, ...its }) => make(Object.keys(its), note),
			files: async ({ files }) => { await change('PUT', game.path, { title: game.title, files: files.trim() }); game.files = files.trim() || null; },
			copy: () => navigator.clipboard.writeText(memory.key.key),
			done: () => { memory.key = null; },
			open: ({ kind, title, link }) => putOpeners(kind.trim(), { kind: kind.trim(), title: title.trim(), link: link.trim() }),
			close: ({ kind }) => putOpeners(kind),
		},
	};
}

export async function guests(me) {
	const people = await ask('/people');
	const rightOf = person => person.isOwner ? 'owns' : person.addsGames ? 'adds' : '';
	const said = may => ({ isOwner: may === 'owns', addsGames: may === 'adds' });
	return {
		title: 'Who can sign in',
		made: html`<h2>Who can sign in</h2><p class="sum">Only those who run the server see this page. Somebody who may add games runs those themselves. You only see that they are there, and how much room they take.</p>
			<div class="lot">${people.map(person => html`<div>${face(person.name)}<span class="grow">${person.name}<span>${[person.games > 0 && `${plural(person.games, 'game')}, ${size(person.length)}`, !person.lastIn && "Hasn't signed in yet"].filter(Boolean).join('. ')}</span></span>${person.name === me.name ? html`<span class="small">You</span>` : html`${select(`What ${person.name} may do`, 'may', rightOf(person), rights, html`data-change="may" data-id="${person.id}"`)}<button class="btn" data-do="remove" data-id="${person.id}" data-sure="Yes, remove">Remove</button>`}</div>`)}</div>
			${invite(rights, 'adds')}`,
		does: {
			may: ({ id }, { value }) => change('PUT', `/people/${id}`, said(value)),
			remove: ({ id }) => change('DELETE', `/people/${id}`),
			invite: ({ name, may }) => change('POST', '/people', { name: name.trim(), ...said(may) }),
		},
	};
}

const nameFrom = title => title.toLowerCase().normalize('NFD').replace(/[^a-z0-9]+/g, '-').replace(/^[^a-z]+|-+$/g, '').slice(0, 40);

export async function games(me, memory) {
	const all = await ask('/games');
	return {
		title: 'Games', games: all,
		made: html`<div class="head first"><h2>Games</h2>${me.addsGames && !memory.isAdding && html`<button class="btn" data-do="add">Add a game</button>`}</div>
			${memory.isAdding && html`<form class="invite" data-submit="make"><input name="title" required maxlength="80" placeholder="What it is called" aria-label="What the game is called"><button class="btn">Add it</button></form>`}
			<div class="lot">${all.map(game => {
				const inside = html`<span class="grow"><b>${game.title}</b><span>${[plural(game.bugs, 'bug report'), game.played ? `last played on ${day(game.played)}` : 'never played', !game.role && size(game.length)].filter(Boolean).join(', ')}</span></span><span class="small">${mine[game.role] ?? "Somebody else's"}</span>`;
				return game.role ? html`<a class="game" href="${to(game)}">${inside}</a>` : html`<div>${inside}</div>`;
			})}</div>${!all.length && html`<p class="sum">There are none for you yet. ${me.addsGames ? 'Add one, or ask' : 'Ask'} somebody who runs one to let you see it.</p>`}`,
		does: {
			add: () => { memory.isAdding = true; },
			make: async ({ title }) => { const name = nameFrom(title); await change('PUT', `/games/${name}`, { title: title.trim() }); memory.isAdding = false; return `${to({ name }, 'people')}`; },
		},
	};
}
