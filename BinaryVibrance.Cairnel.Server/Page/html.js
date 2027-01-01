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
	// The page lets no style be written in HTML
	for (const bar of element.querySelectorAll('[data-width]')) bar.style.width = `${bar.dataset.width}%`;
}

export const $ = id => document.getElementById(id);

export const plural = (n, word) => `${n} ${word}${n === 1 ? '' : 's'}`;

/** A day and a time, as whoever looks has them. */
export const dated = when => new Date(when).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' });
export const day = when => new Date(when).toLocaleDateString(undefined, { dateStyle: 'medium' });

export const size = bytes => bytes < 1e6 ? `${Math.ceil(bytes / 1e3)} KB` : bytes < 1e9 ? `${(bytes / 1e6).toFixed(bytes < 1e7 ? 1 : 0)} MB` : `${(bytes / 1e9).toFixed(1)} GB`;
