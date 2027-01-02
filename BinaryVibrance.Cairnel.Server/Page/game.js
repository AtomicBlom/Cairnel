// One game, with everything that the page knows of it
import { ask, askText, change } from './asking.js';
import { Known, count, read, readGroups, sorted, unreadOf, whereOf } from './counting.js';

export class Game {
	#bugs = []; #written = []; #read = {}; #sessions = new Map();
	/** Which program opens which kind of suggestion. */
	openers = [];

	/** @param me who is looking */
	constructor({ name, title, role }, me = {}) {
		Object.assign(this, { name, title, role, me, who: 'all', version: null, readAt: 0 });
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
		this.readAt = Date.now();
		const name = this.version ?? this.versions[0]?.name;
		const file = hash => ask(`${this.path}/files/${hash}`);
		const described = name ? ask(`${this.path}/versions/${encodeURIComponent(name)}`).then(async version => new Known(name, version,
			version.things ? await file(version.things) : [],
			await Promise.all((version.maps ?? []).map(async map => ({ ...map, ...await file(map.file) }))))) : new Known(null, {}, [], []);
		const [known, text] = await Promise.all([described, askText(`${this.path}/sessions/counted${name ? `?against=${encodeURIComponent(name)}` : ''}`).then(text => { this.trouble = null; return text; }, trouble => { this.trouble = trouble; return ''; })]);
		this.known = known;
		this.sessions = read(text, known).sessions;
		this.#sessions = new Map(this.sessions.map(session => [session.id, session]));
		this.count();
	}

	/**
	 * People play on while the page is open. So what was played is read again for whoever looks at a bug report from after it was, as its session may have
	 * begun since.
	 * @returns whether there is anything new
	 */
	async catchUp(number) {
		const its = this.bugs.find(one => one.number === number);
		if (!its?.bug.session || Date.now() - this.readAt < 30_000 || its.in?.seconds >= (its.bug.time ?? 0)) return false;
		this.readAt = Date.now();
		this.versions = await ask(`${this.path}/versions`);
		await this.loadPlayed();
		this.place();
		return true;
	}

	async loadBugs() {
		[this.#bugs, this.#written, this.#read, this.openers] = await Promise.all([ask(`${this.path}/bugs`), ask(`${this.path}/groups`), ask(`${this.path}/bugs/read`), ask(`${this.path}/openers`)]);
		this.#sort();
	}

	async loadGroups() {
		this.#written = await ask(`${this.path}/groups`);
		this.#sort();
	}

	/** Look at some bug reports again, any of which may be gone. What could be had is there even if there was trouble with the rest. */
	async loadSome(numbers) {
		const all = await Promise.allSettled(numbers.map(async number => [number, await ask(`${this.path}/bugs/${number}`).catch(trouble => { if (trouble.status === 404) return null; throw trouble; })]));
		const now = new Map(all.filter(one => one.status === 'fulfilled').map(one => one.value));
		if (now.size) {
			this.#bugs = [...this.#bugs.filter(one => !now.has(one.number)), ...[...now.values()].filter(Boolean)];
			this.#sort();
		}
		const failed = all.find(one => one.status === 'rejected');
		if (failed) throw failed.reason;
	}

	/** Have a bug report be as the server says that it is now. */
	take(bug) {
		this.#bugs = [...this.#bugs.filter(one => one.number !== bug.number), bug];
		this.#sort();
	}

	/** What others have said about a bug report that whoever looks hasn't read. */
	unread(bug) { return unreadOf(bug, this.#read[bug.number], { name: this.me.name, isRun: this.isRun }); }

	/** Have whoever looks have read all that is said about a bug report. */
	async haveRead(bug) {
		const until = bug.thread?.at(-1)?.at;
		if (!until || !this.unread(bug).length) return;
		await change('PUT', `${this.path}/bugs/${bug.number}/read`, { until });
		this.#read = { ...this.#read, [bug.number]: until };
	}

	count() { this.now = count(this.known, this.sessions, this.who, this.version); }

	place() {
		for (const bug of this.bugs) {
			Object.assign(bug, whereOf(this.known, bug.bug));
			bug.floor = this.known.pieces.get(bug.piece)?.floor;
			bug.in = this.#sessions.get(bug.bug.session);
		}
	}

	#sort() {
		this.bugs = sorted(this.#bugs, this.#written);
		this.groups = readGroups(this.#written);
		if (this.known) this.place();
	}
}
