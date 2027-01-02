// The map. Places are in whatever the game measures in, counting to the right and up
import { greatest, least } from './counting.js';

const names = ['page', 'ink', 'quiet', 'surface', 'line', 'accent', 'missed', 'way', 'ground', 'air', 'thing', 'sharp'];
const middleOf = numbers => [...numbers].sort((a, b) => a - b)[numbers.length >> 1] ?? 1;
const cornersOf = pieces => pieces.flatMap(p => [[p.x, p.y], [p.x + p.width, p.y + p.height]]);

export class Chart {
	#canvas; #pen; #tip; #choose;
	#view = { x: 0, y: 0, zoom: 1 };
	#floor = null; #layer = {}; #colours = {}; #pictures = new Map(); #room = 1;
	#isAsked = false; #isHome = true;
	// The pins as they are seen, those that are in one place together
	#stuck = [];

	/**
	 * @param tip what shows the name of what is pointed at
	 * @param choose is told where somebody goes who chooses something
	 */
	constructor(canvas, tip, choose) {
		[this.#canvas, this.#pen, this.#tip, this.#choose] = [canvas, canvas.getContext('2d'), tip, choose];
		this.#listen();
		matchMedia('(prefers-color-scheme: dark)').addEventListener('change', () => this.#paint());
		new ResizeObserver(() => this.#isHome ? this.whole() : this.draw()).observe(canvas);
	}

	/** Show a floor of a map. */
	set floor(floor) {
		if (this.#floor === floor) return;
		this.#floor = floor;
		this.#room = middleOf(floor?.pieces.map(piece => Math.max(piece.width, piece.height)) ?? []);
		this.#paint();
		this.whole();
	}

	/**
	 * What to show on it, all of which can be left out:
	 * tint (a number for each piece by its name), says (what that is), marks ({ place, title, tip, isMissed, to }), areMarksNamed,
	 * pins ({ place, title, tip, to, around, isIt }, where around is where to go for all that are in that place), way (steps, each with time, x and y), until, crosses (places), spot (a place),
	 * piece (the one that it is about), and joined ({ line } each, two places that belong together)
	 */
	set layer(layer) {
		this.#layer = layer;
		this.draw();
	}

	draw() {
		if (!this.#isAsked) requestAnimationFrame(() => this.#paintNow());
		this.#isAsked = true;
	}

	/** Have all of some places be seen, no closer than a room being so many pixels wide. */
	look(places, closest = 340) {
		if (!places.length) return;
		const xs = places.map(at => at[0]), ys = places.map(at => at[1]), [left, right, bottom, top] = [least(xs, Infinity), greatest(xs, -Infinity), least(ys, Infinity), greatest(ys, -Infinity)], beside = this.#room / 2;
		[this.#view.x, this.#view.y] = [(left + right) / 2, (bottom + top) / 2];
		this.#view.zoom = Math.min(closest / this.#room, this.#canvas.clientWidth / (right - left + beside), this.#canvas.clientHeight / (top - bottom + beside)) || 1;
		this.#isHome = false;
		this.draw();
	}

	lookAtPieces(pieces) { this.look(cornersOf(pieces)); }

	/** Everything, or the largest lot of pieces that lie together, as one that is far from the rest makes everything else small. */
	whole(isAll = false) {
		const pieces = this.#floor?.pieces ?? [];
		this.lookAtPieces(isAll ? pieces : this.#together(pieces));
		this.#isHome = true;
	}

	zoom(by, x = this.#canvas.clientWidth / 2, y = this.#canvas.clientHeight / 2) {
		const view = this.#view, next = Math.min(1200 / this.#room, Math.max(5 / this.#room, view.zoom * by));
		view.x += (x - this.#canvas.clientWidth / 2) * (1 / view.zoom - 1 / next);
		view.y -= (y - this.#canvas.clientHeight / 2) * (1 / view.zoom - 1 / next);
		view.zoom = next;
		this.#isHome = false;
		this.draw();
	}

	#across = x => (x - this.#view.x) * this.#view.zoom + this.#canvas.clientWidth / 2;
	#up = y => (this.#view.y - y) * this.#view.zoom + this.#canvas.clientHeight / 2;

	#together(pieces) {
		const left = new Set(pieces), lots = [], gap = this.#room * 1.25;
		const isNear = (a, b) => a.x < b.x + b.width + gap && b.x < a.x + a.width + gap && a.y < b.y + b.height + gap && b.y < a.y + a.height + gap;
		while (left.size) {
			const lot = [[...left][0]];
			left.delete(lot[0]);
			for (const piece of lot)
				for (const other of left)
					if (isNear(piece, other)) { lot.push(other); left.delete(other); }
			lots.push(lot);
		}
		return lots.sort((a, b) => b.length - a.length)[0] ?? [];
	}

	// Each piece is painted once, a pixel to a letter, and stretched from then on
	#paint() {
		const style = getComputedStyle(document.documentElement);
		const colours = this.#colours = Object.fromEntries(names.map(name => [name, style.getPropertyValue(`--${name}`).trim()]));
		const of = { ' ': colours.air, '#': colours.ground, '^': colours.sharp };
		this.#pictures = new Map((this.#floor?.pieces ?? []).filter(piece => piece.draw?.rows[0]?.length).map(piece => {
			const { rows } = piece.draw, picture = new OffscreenCanvas(rows[0].length, rows.length), brush = picture.getContext('2d');
			rows.forEach((row, down) => {
				for (let from = 0, to; from < row.length; from = to) {
					for (to = from + 1; row[to] === row[from]; to++);
					brush.fillStyle = of[row[from]] ?? colours.thing;
					brush.fillRect(from, down, to - from, 1);
				}
			});
			return [piece.name, picture];
		}));
		this.draw();
	}

	#write(text, x, y, size, weight = 400, width = Infinity) {
		const pen = this.#pen;
		pen.font = `${weight} ${size}px "Segoe UI", system-ui, sans-serif`;
		let cut = text;
		for (let n = text.length; n > 1 && pen.measureText(cut).width > width; n--) cut = `${text.slice(0, n - 1).trimEnd()}…`;
		[pen.lineWidth, pen.lineJoin, pen.strokeStyle, pen.fillStyle] = [4, 'round', this.#colours.surface, this.#colours.ink];
		pen.strokeText(cut, x, y);
		pen.fillText(cut, x, y);
	}

	#dot([x, y], size, fill, line, wide) {
		const pen = this.#pen;
		pen.beginPath();
		pen.arc(this.#across(x), this.#up(y), size, 0, 7);
		[pen.fillStyle, pen.strokeStyle, pen.lineWidth] = [fill, line, wide];
		pen.fill();
		pen.stroke();
	}

	#paintNow() {
		this.#isAsked = false;
		const canvas = this.#canvas, pen = this.#pen, colours = this.#colours, zoom = this.#view.zoom;
		const sharp = devicePixelRatio || 1, width = canvas.clientWidth, height = canvas.clientHeight;
		if (canvas.width !== Math.round(width * sharp) || canvas.height !== Math.round(height * sharp)) [canvas.width, canvas.height] = [Math.round(width * sharp), Math.round(height * sharp)];
		pen.setTransform(sharp, 0, 0, sharp, 0, 0);
		pen.clearRect(0, 0, width, height);
		const { tint, marks = [], areMarksNamed, pins = [], way, until = Infinity, crosses = [], spot, piece: about, joined = [] } = this.#layer;
		const pieces = this.#floor?.pieces ?? [], most = tint ? greatest(pieces.map(piece => tint.get(piece.name) ?? 0), 1) : 1, room = this.#room * zoom;
		const box = p => [this.#across(p.x), this.#up(p.y + p.height), p.width * zoom, p.height * zoom];

		for (const p of pieces) {
			const picture = this.#pictures.get(p.name), n = tint?.get(p.name) ?? 0;
			if (picture) {
				pen.imageSmoothingEnabled = p.width * zoom * sharp < picture.width;
				pen.drawImage(picture, ...box(p));
			} else {
				pen.fillStyle = colours.air;
				pen.fillRect(...box(p));
			}
			if (tint) {
				pen.globalAlpha = n ? 0.16 + 0.6 * n / most : 0.55;
				pen.fillStyle = n ? colours.accent : colours.page;
				pen.fillRect(...box(p));
				pen.globalAlpha = 1;
			}
			[pen.strokeStyle, pen.lineWidth] = [picture ? colours.surface : colours.ground, room > 150 ? 2 : 1];
			pen.strokeRect(...box(p));
		}
		const its = pieces.find(p => p.name === about);
		if (its) { [pen.strokeStyle, pen.lineWidth] = [colours.ink, 2.5]; pen.strokeRect(...box(its)); }

		const size = areMarksNamed ? 6.5 : Math.min(6.5, Math.max(3, room * 0.027));
		for (const { place, isMissed } of marks) this.#dot(place, size, isMissed ? colours.surface : colours.accent, isMissed ? colours.missed : colours.surface, isMissed ? 2 : 1.5);

		for (const [colour, wide] of [[colours.surface, 5], [colours.missed, 2]]) for (const { line } of joined) this.#line(...line, colour, wide);
		if (way) this.#paintWay(way.filter(step => step.time <= until));
		for (const [x, y] of crosses) this.#write('×', this.#across(x) - 6, this.#up(y) + 6, 20, 700);

		pen.textAlign = 'center';
		if (room > 150)
			for (const p of pieces) {
				this.#write(p.title || p.name, this.#across(p.x + p.width / 2), this.#up(p.y + p.height) + 17, 13, 600, p.width * zoom - 10);
				if (tint?.get(p.name) && !about && p.height * zoom > 64) this.#write(`${tint.get(p.name)}`, this.#across(p.x + p.width / 2), this.#up(p.y + p.height / 2) + 8, 20, 700);
			}
		else if (!areMarksNamed)
			for (const [name, mine] of Map.groupBy(pieces.filter(p => p.group), p => p.group))
				this.#write(name, this.#across(mine.reduce((sum, p) => sum + p.x + p.width / 2, 0) / mine.length), this.#up(mine.reduce((sum, p) => sum + p.y + p.height / 2, 0) / mine.length), 14, 600);
		pen.textAlign = 'left';

		this.#stuck = this.#stick(pins);
		// What they are beside is paler, if they are only there for one of them
		const isOne = pins.some(pin => pin.isIt), rest = pin => isOne && !pin.isIt;
		for (const pin of pins.toReversed()) {
			pen.globalAlpha = rest(pin) ? 0.7 : 1;
			this.#dot(pin.place, pin.isIt ? 9 : rest(pin) ? 5 : 6.5, colours.missed, colours.surface, 2);
		}
		for (const pin of this.#stuck) {
			pen.globalAlpha = rest(pin) ? 0.7 : 1;
			this.#write(pin.title, this.#across(pin.place[0]) + 12, this.#up(pin.place[1]) + 5, 13, rest(pin) ? 400 : 600);
		}
		pen.globalAlpha = 1;
		if (areMarksNamed) for (const { place, title } of marks) this.#write(title, this.#across(place[0]) + 11, this.#up(place[1]) + 5, 13, 600, 260);
		if (spot)
			for (const [colour, wide] of [[colours.surface, 6], [colours.ink, 3]]) {
				pen.beginPath();
				pen.arc(this.#across(spot[0]), this.#up(spot[1]), 15, 0, 7);
				[pen.strokeStyle, pen.lineWidth] = [colour, wide];
				pen.stroke();
			}
	}

	/** Put pins together whose names would lie over each other. */
	#stick(pins) {
		const lots = [];
		for (const pin of pins) {
			const [x, y] = [this.#across(pin.place[0]), this.#up(pin.place[1])];
			const lot = lots.find(lot => Math.abs(lot.x - x) < 66 && Math.abs(lot.y - y) < 20);
			if (lot) lot.pins.push(pin); else lots.push({ x, y, pins: [pin] });
		}
		return lots.map(({ pins: [first, ...rest] }) => !rest.length ? first : {
			...first, title: `${first.title} +${rest.length}`, to: first.around ?? first.to,
			tip: [first, ...rest.slice(0, 4)].map(pin => `${pin.title}: ${pin.tip}`).join('\n') + (rest.length > 4 ? '\n…' : ''),
		});
	}

	#paintWay(steps) {
		const pen = this.#pen, colours = this.#colours;
		for (const [colour, wide] of [[colours.surface, 5.5], [colours.way, 2.5]])
			for (let i = 1; i < steps.length; i++) {
				const [from, to] = [steps[i - 1], steps[i]];
				// Nobody walks that far in between, so they were brought there
				const isBrought = Math.hypot(to.x - from.x, to.y - from.y) > this.#room * 1.25;
				if (isBrought && wide > 3) continue;
				pen.setLineDash(isBrought ? [2, 5] : []);
				this.#line([from.x, from.y], [to.x, to.y], colour, isBrought ? 1 : wide);
			}
		pen.setLineDash([]);
		const last = steps.at(-1);
		if (last) this.#dot([last.x, last.y], 7, colours.way, colours.surface, 2);
	}

	#line(from, to, colour, wide) {
		const pen = this.#pen;
		[pen.strokeStyle, pen.lineWidth, pen.lineCap] = [colour, wide, 'round'];
		pen.beginPath();
		pen.moveTo(this.#across(from[0]), this.#up(from[1]));
		pen.lineTo(this.#across(to[0]), this.#up(to[1]));
		pen.stroke();
	}

	/** What is there: a pin, a mark or a piece. */
	#under(x, y) {
		const { marks = [] } = this.#layer;
		const near = all => all.map(one => [Math.hypot(this.#across(one.place[0]) - x, this.#up(one.place[1]) - y), one]).filter(([far]) => far < 14).sort((a, b) => a[0] - b[0])[0]?.[1];
		const [atX, atY] = [(x - this.#canvas.clientWidth / 2) / this.#view.zoom + this.#view.x, this.#view.y - (y - this.#canvas.clientHeight / 2) / this.#view.zoom];
		return { mark: near(this.#stuck) ?? near(marks), piece: this.#floor?.pieces.find(p => atX >= p.x && atY >= p.y && atX < p.x + p.width && atY < p.y + p.height) };
	}

	#point(e) {
		const { mark, piece } = this.#under(e.offsetX, e.offsetY), { tint, says } = this.#layer;
		const text = mark ? `${mark.title}\n${mark.tip}` : piece ? `${piece.title || piece.name}${tint ? `\n${says}: ${tint.get(piece.name) ?? 0}` : ''}` : '';
		this.#tip.textContent = text;
		this.#tip.hidden = !text;
		Object.assign(this.#tip.style, { left: `${Math.min(e.clientX + 14, innerWidth - 330)}px`, top: `${e.clientY + 16}px` });
	}

	#listen() {
		const canvas = this.#canvas, held = new Map();
		let moved = 0;
		canvas.addEventListener('pointerdown', e => {
			canvas.setPointerCapture(e.pointerId);
			held.set(e.pointerId, e);
			if (held.size === 1) moved = 0;
			canvas.classList.add('held');
			this.#tip.hidden = true;
		});
		const letGo = e => {
			held.delete(e.pointerId);
			if (!held.size) canvas.classList.remove('held');
		};
		canvas.addEventListener('pointercancel', letGo);
		canvas.addEventListener('pointerup', e => {
			letGo(e);
			if (moved > 4 || held.size) return;
			const { mark, piece } = this.#under(e.offsetX, e.offsetY);
			if (mark ?? piece) this.#choose(mark?.to ?? `piece/${encodeURIComponent(piece.name)}`);
		});
		canvas.addEventListener('pointermove', e => {
			if (!held.has(e.pointerId)) {
				if (e.pointerType === 'mouse') this.#point(e);
				return;
			}
			const spread = () => { const [a, b] = [...held.values()]; return b ? Math.hypot(a.clientX - b.clientX, a.clientY - b.clientY) : 0; };
			const was = held.get(e.pointerId), before = spread();
			held.set(e.pointerId, e);
			moved += Math.hypot(e.clientX - was.clientX, e.clientY - was.clientY);
			this.#view.x -= (e.clientX - was.clientX) / this.#view.zoom / held.size;
			this.#view.y += (e.clientY - was.clientY) / this.#view.zoom / held.size;
			if (held.size === 2 && before) {
				const [a, b] = [...held.values()], edge = canvas.getBoundingClientRect();
				this.zoom(spread() / before, (a.clientX + b.clientX) / 2 - edge.left, (a.clientY + b.clientY) / 2 - edge.top);
			}
			this.#isHome = false;
			this.draw();
		});
		canvas.addEventListener('pointerleave', () => this.#tip.hidden = true);
		canvas.addEventListener('wheel', e => { e.preventDefault(); this.zoom(Math.exp(-e.deltaY / 400), e.offsetX, e.offsetY); }, { passive: false });
		canvas.addEventListener('keydown', e => {
			const way = { ArrowLeft: [-60, 0], ArrowRight: [60, 0], ArrowUp: [0, 60], ArrowDown: [0, -60] }[e.key];
			if (way) { this.#view.x += way[0] / this.#view.zoom; this.#view.y += way[1] / this.#view.zoom; this.#isHome = false; this.draw(); }
			else if (e.key === '+' || e.key === '=') this.zoom(1.5);
			else if (e.key === '-') this.zoom(1 / 1.5);
			else return;
			e.preventDefault();
		});
	}
}
