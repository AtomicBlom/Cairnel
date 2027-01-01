// What a player drew over a picture: thin lines and a number, as what they wrote is beside the picture, where it hides nothing
import { html, show } from './html.js';

// In pixels of the page, however large the picture is shown
const radius = 10, head = 13, spread = 0.5;

const between = (at, least, most) => Math.max(least, Math.min(most, at));

/** Where each mark and its number go on a picture of this size, of which so many pixels are one of the page's. */
export function laidOut(marks, width, height, scale) {
	const r = radius * scale, numbers = [];
	return marks.map(({ shape, x, y, toX, toY }, i) => {
		const [left, top, wide, high] = [Math.min(x, toX), Math.min(y, toY), Math.abs(toX - x), Math.abs(toY - y)];
		// The corner of a circle has nothing drawn in it
		const inward = shape === 'circle' ? 0.5 - Math.SQRT1_2 / 2 : 0;
		let [across, down] = shape === 'arrow' ? [x, y] : [left + wide * inward, top + high * inward];
		[across, down] = [between(across, r, Math.max(r, width - r)), between(down, r, Math.max(r, height - r))];
		// Beside the number of another mark that begins in the same place
		for (let tries = 0; tries < marks.length && numbers.some(([a, b]) => Math.hypot(a - across, b - down) < 2 * r); tries++) across += 2.1 * r;
		numbers.push([across, down]);
		return { shape, left, top, wide, high, line: lineOf(shape, x, y, toX, toY, left, top, wide, high, head * scale), number: i + 1, across, down, r };
	});
}

function lineOf(shape, x, y, toX, toY, left, top, wide, high, length) {
	if (shape === 'circle') return `M${left} ${top + high / 2}a${wide / 2} ${high / 2} 0 1 0 ${wide} 0a${wide / 2} ${high / 2} 0 1 0 ${-wide} 0`;
	if (shape !== 'arrow') return `M${left} ${top}h${wide}v${high}h${-wide}z`;
	const way = Math.atan2(y - toY, x - toX), side = turn => `${toX + Math.cos(way + turn) * length} ${toY + Math.sin(way + turn) * length}`;
	return `M${x} ${y}L${toX} ${toY}M${side(-spread)}L${toX} ${toY}L${side(spread)}`;
}

/** Draw marks over a picture, which may not have come yet. */
export function drawOver(svg, picture, marks) {
	const { naturalWidth: width, naturalHeight: height, clientWidth: shown } = picture;
	if (!marks.length || !width || !shown) { show(svg, html``); return; }
	const all = laidOut(marks, width, height, width / shown);
	svg.setAttribute('viewBox', `0 0 ${width} ${height}`);
	[svg.style.width, svg.style.height] = [`${shown}px`, `${picture.clientHeight}px`];
	show(svg, html`${all.map(one => html`<path class="under" d="${one.line}"/><path d="${one.line}"/>`)}${all.map(one => html`<circle cx="${one.across}" cy="${one.down}" r="${one.r}"/><text x="${one.across}" y="${one.down}" font-size="${one.r * 1.25}">${one.number}</text>`)}`);
}
