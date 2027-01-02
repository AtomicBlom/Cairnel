// Makes HTML in which whatever is put in is only ever text, as much of it comes from players

class Made { constructor(text) { this.text = text; } }

const put = value => value instanceof Made ? value.text
	: Array.isArray(value) ? value.map(put).join('')
	: value == null || value === false ? ''
	: String(value).replace(/[&<>"'`]/g, letter => `&#${letter.charCodeAt(0)};`);

/** What is between the quotes is HTML, and what is in ${} is text, unless this made it as well. */
export const html = (parts, ...values) => new Made(parts.reduce((all, part, i) => all + put(values[i - 1]) + part));

export function show(element, made) {
	element.innerHTML = put(made);
	stretch(element);
	parts.delete(element);
}

// The page lets no style be written in HTML
function stretch(element) { for (const bar of element.querySelectorAll('[data-width]')) bar.style.width = `${bar.dataset.width}%`; }

// What the parts of an element were last made from
const parts = new WeakMap();

// All that is in no part, with only the name of each part in its place
function aroundParts(template) {
	const all = template.cloneNode(true);
	for (const one of all.content.querySelectorAll('[data-part]')) one.replaceWith(`[${one.dataset.part}]`);
	return all.innerHTML;
}

/**
 * Show the same as before, as it is now. Of what has parts, by the name in data-part, only those that are different are made anew, so that a film plays on
 * and nothing flickers. If anything is different that is in none of them, all of it is made anew.
 * @param isAgain whether it is about the same thing as before
 * @returns whether anything is different
 */
export function renew(element, made, isAgain = true) {
	// What is about something else is made anew, whatever it looks like, as somebody may have pressed or typed something in it
	if (!isAgain) parts.delete(element);
	const text = put(made), was = parts.get(element);
	if (was?.text === text) return false;
	const next = document.createElement('template');
	next.innerHTML = text;
	const now = new Map([...next.content.querySelectorAll('[data-part]')].map(one => [one.dataset.part, one.outerHTML])), around = aroundParts(next);
	const there = was && new Map([...element.querySelectorAll('[data-part]')].map(one => [one.dataset.part, one]));
	if (there && was.around === around && there.size === now.size && [...now.keys()].every(name => there.has(name))) {
		for (const one of next.content.querySelectorAll('[data-part]')) {
			const name = one.dataset.part;
			if (was.by.get(name) === now.get(name)) continue;
			stretch(one);
			there.get(name).replaceWith(one);
		}
	} else {
		element.replaceChildren(next.content);
		stretch(element);
	}
	parts.set(element, { text, by: now, around });
	return true;
}

export const $ = id => document.getElementById(id);

export const plural = (n, word) => `${n} ${word}${n === 1 ? '' : 's'}`;

/** A day and a time, as whoever looks has them. */
export const dated = when => new Date(when).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' });
const spoken = new Intl.RelativeTimeFormat(undefined, { numeric: 'auto' });
/** How long ago that was, in as many of the largest thing that fits. */
export function ago(when) {
	const seconds = (new Date(when) - Date.now()) / 1000, [unit, length] = [['day', 86400], ['hour', 3600], ['minute', 60]].find(([, length]) => -seconds >= length) ?? [];
	return !unit ? 'just now' : -seconds > 14 * 86400 ? day(when) : spoken.format(Math.round(seconds / length), unit);
}

export const day = when => new Date(when).toLocaleDateString(undefined, { dateStyle: 'medium' });

export const size = bytes => bytes < 1e6 ? `${Math.ceil(bytes / 1e3)} KB` : bytes < 1e9 ? `${(bytes / 1e6).toFixed(bytes < 1e7 ? 1 : 0)} MB` : `${(bytes / 1e9).toFixed(1)} GB`;
