// One game, with everything that the page knows of it
import { ask, askText } from './asking.js';
import { Known, count, read, sorted, whereOf } from './counting.js';

export class Game {
	constructor({ name, title, role }) {
		Object.assign(this, { name, title, role, who: 'all', version: null });
		this.path = `/games/${name}`;
	}

	get isRun() { return this.role === 'run'; }
	get isSorted() { return this.role === 'run' || this.role === 'sort'; }

	async load() {
		this.versions = await ask(`${this.path}/versions`);
		await Promise.all([this.loadPlayed(), this.loadBugs()]);
		this.place();
	}

	/** What was played, held against one version, or against the newest for all of them. If that can't be had, trouble says why, and the rest is there. */
	async loadPlayed() {
		const name = this.version ?? this.versions[0]?.name;
		const file = hash => ask(`${this.path}/files/${hash}`);
		const described = name ? ask(`${this.path}/versions/${encodeURIComponent(name)}`).then(async version => new Known(name, version,
			version.things ? await file(version.things) : [],
			await Promise.all((version.maps ?? []).map(async map => ({ ...map, ...await file(map.file) }))))) : new Known(null, {}, [], []);
		const [known, text] = await Promise.all([described, askText(`${this.path}/sessions/counted${name ? `?against=${encodeURIComponent(name)}` : ''}`).then(text => { this.trouble = null; return text; }, trouble => { this.trouble = trouble; return ''; })]);
		this.known = known;
		this.sessions = read(text, known).sessions;
		this.count();
	}

	async loadBugs() {
		const [bugs, groups] = await Promise.all([ask(`${this.path}/bugs`), ask(`${this.path}/groups`)]);
		this.bugs = sorted(bugs, groups);
		if (this.known) this.place();
	}

	count() { this.now = count(this.known, this.sessions, this.who, this.version); }

	place() {
		for (const bug of this.bugs) {
			Object.assign(bug, whereOf(this.known, bug.bug));
			bug.floor = this.known.pieces.get(bug.piece)?.floor;
			bug.in = this.sessions.find(session => session.id === bug.bug.session);
		}
	}
}
