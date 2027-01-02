// One game, with everything that the page knows of it
import { ask, askText, change } from './asking.js';
import { Known, count, idOf, isIn, pathOf, read, readGroups, readPlans, readQuestions, sorted, unreadOf, whereOf } from './counting.js';

export class Game {
	#bugs = []; #written = []; #asked = []; #planned = []; #pieces = []; #read = {}; #sessions = new Map();
	/** What is settled, and every decision that it comes from, the oldest first. */
	pages = []; decisions = [];
	/** What is too big to be settled at once. */
	plans = [];
	/** What is written about what is built, the newest first, and the computers that it is built on. */
	log = []; computers = [];
	/** Which program opens which kind of suggestion. */
	openers = [];

	/** @param me who is looking */
	constructor({ name, title, role, files }, me = {}) {
		Object.assign(this, { name, title, role, files, me, who: 'all', version: null, readAt: 0 });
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
		const [bugs, written, asked, readBugs, readGroups, readQuestions, openers] = await Promise.all(['bugs', 'groups?all=true', 'questions', 'bugs/read', 'groups/read', 'questions/read', 'openers'].map(path => ask(`${this.path}/${path}`)));
		await Promise.all([this.loadSettled(), this.loadWork()]);
		const read = [['bug', readBugs], ['group', readGroups], ['question', readQuestions]].flatMap(([what, all]) => Object.entries(all).map(([its, until]) => [`${what}/${its}`, until]));
		[this.#bugs, this.#written, this.#asked, this.#read, this.openers] = [bugs, written, asked, Object.fromEntries(read), openers];
		this.#sort();
	}

	/** Look at what is settled and what is planned again. */
	async loadSettled() {
		[this.pages, this.decisions, this.#planned] = await Promise.all(['settled', 'decisions', 'plans'].map(path => ask(`${this.path}/${path}`)));
		this.#sort();
	}

	/** Look again at what is being built, and at what waits for what. */
	async loadWork() {
		[this.#pieces, this.log, this.computers] = await Promise.all(['pieces', 'log', 'computers'].map(path => ask(`${this.path}/${path}`)));
		this.#sort();
	}

	/** A page of what is settled or what a part of a plan says, by its name. It has parts if anything was ever decided about it. */
	pageOf(name) {
		const part = this.plans.flatMap(plan => plan.parts).find(one => one.name === name);
		return part ? { ...part.page, name, title: part.title } : this.pages.find(one => one.name === name);
	}

	/** The plans, the questions, the groups and the bug reports. */
	get all() { return [...this.plans, ...this.questions, ...this.groups, ...this.bugs]; }

	/**
	 * Look at some bug reports, groups and questions again, any of which may be gone. What could be had is there even if there was trouble with the rest.
	 * @param ids what they go by, as from idOf, settled for only what is settled and planned, or log for only what is being built
	 */
	async loadSome(ids) {
		// Whatever is settled is so by a question
		const isSettled = ids.some(id => /^(settled|question|plan)\b/.test(id)) ? this.loadSettled() : null, isWork = this.loadWork();
		const all = await Promise.allSettled(ids.filter(id => !/^(settled|plan|log)\b/.test(id)).map(async id => [id, await ask(`${this.path}/${id.replace('/', 's/')}`).catch(trouble => { if (trouble.status === 404) return null; throw trouble; })]));
		const now = new Map(all.filter(one => one.status === 'fulfilled').map(one => one.value));
		if (now.size) {
			const [bugs, groups, questions] = [[], [], []];
			for (const [id, one] of now) if (one) ({ group: groups, question: questions }[id.split('/', 1)[0]] ?? bugs).push(one);
			this.#bugs = [...this.#bugs.filter(one => !now.has(`bug/${one.number}`)), ...bugs];
			this.#written = [...this.#written.filter(one => !now.has(`group/${one.name}`)), ...groups];
			this.#asked = [...this.#asked.filter(one => !now.has(`question/${one.number}`)), ...questions];
			this.#sort();
		}
		await Promise.all([isSettled, isWork]);
		const failed = all.find(one => one.status === 'rejected');
		if (failed) throw failed.reason;
	}

	/** A bug report, a group, a question or a plan, by what idOf says. */
	find(id) { return this.all.find(one => idOf(one) === id); }

	/** Have a bug report, a group or a question be as the server says that it is now. */
	take(one) {
		if (one.number == null) this.#written = [...this.#written.filter(other => other.name !== one.name), one];
		else if (!one.bug) this.#asked = [...this.#asked.filter(other => other.number !== one.number), one];
		else this.#bugs = [...this.#bugs.filter(other => other.number !== one.number), one];
		this.#sort();
	}

	/** What others have said about a bug report or a group that whoever looks hasn't read. */
	unread(its) { return unreadOf(its, this.#read[idOf(its)], { name: this.me.name, isRun: this.isRun }); }

	/** Have whoever looks have read all that is said about one. */
	async haveRead(its) {
		const until = its.thread?.at(-1)?.at;
		if (!until || !this.unread(its).length) return;
		await change('PUT', `${this.path}/${pathOf(its)}/read`, { until });
		this.#read = { ...this.#read, [idOf(its)]: until };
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
		this.groups = readGroups(this.#written, this.#pieces).sort((a, b) => a.title.localeCompare(b.title));
		this.questions = readQuestions(this.#asked, new Date().toISOString().slice(0, 10), name => isIn(this.groups.find(one => one.name === name)));
		this.plans = readPlans(this.#planned, this.questions).sort((a, b) => a.title.localeCompare(b.title));
		this.bugs = sorted(this.#bugs, this.groups, this.questions);
		if (this.known) this.place();
	}
}
