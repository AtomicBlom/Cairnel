// What the server says is only ever put in as text, as much of it comes from players
const $ = id => document.getElementById(id);
const roles = { look: 'You can look', sort: 'You can look and sort', run: 'You run it' };
const problems = {
	uninvited: "GitHub knows who you are, but nobody has invited you here. Ask whoever runs this server to, with your name on GitHub.",
	failed: "That didn't work, or you changed your mind at GitHub. You can try again.",
};

async function get(path) {
	const answer = await fetch(path);
	if (!answer.ok) throw new Error(`${path} answered ${answer.status}`);
	return answer.json();
}

function showAway(me) {
	const [why] = new URLSearchParams(location.search).keys();
	const problem = me.canSignIn ? problems[why] : "Nobody can sign in here yet. Whoever runs this server has to tell it what it is to GitHub first.";
	$('problem').textContent = problem ?? '';
	$('problem').hidden = !problem;
	$('in').hidden = !me.canSignIn;
	$('away').hidden = false;
}

async function showHome(me) {
	$('name').textContent = me.name;
	const games = await get('/games');
	$('games').replaceChildren(...games.map(game => {
		const line = document.createElement('li'), title = document.createElement('b'), role = document.createElement('span');
		title.textContent = game.title;
		role.textContent = roles[game.role] ?? "Somebody else's";
		role.className = 'small';
		line.append(title, role);
		return line;
	}));
	$('games').hidden = !games.length;
	$('none').hidden = games.length > 0;
	document.querySelector('header').hidden = $('home').hidden = false;
}

$('out').addEventListener('click', async () => {
	await fetch('/sign-out', { method: 'POST' });
	location.replace('/');
});

const me = await get('/me');
if (me.name) await showHome(me); else showAway(me);
// It has been said, so it isn't again after the next look
if (location.search) history.replaceState(null, '', '/');
