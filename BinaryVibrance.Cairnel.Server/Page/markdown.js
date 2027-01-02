// The little of Markdown that notes are written in: headings, lists, tables, quotes, code, links, and what is bold or slanted. It is made with html, so
// whatever is in a note is still only text. An end of a line is one here as well, as it is where people write to each other
import { html } from './html.js';

let home = null;
/** Have the pictures in notes, and the links to files, be those of a game from now on. */
export const readFor = game => { home = game; };

const picture = /^picture:([0-9a-f]{64})$/;

const fence = /^\s*(`{3,}|~{3,})/, heading = /^ {0,3}(#{1,6})\s+\S/, rule = /^ {0,3}([-*_])(\s*\1){2,}\s*$/, quote = /^ {0,3}> ?/;
const item = /^(\s*)([-*+]|\d{1,9}[.)])(\s+)(?=\S)/, divider = /^\|?\s*:?-+:?\s*(\|\s*:?-+:?\s*)*\|?$/;
const mostDeep = 12;
// The most that is between two stars, as looking for the second one in a long note takes a while
const inside = '(?=\\S)(?:[^]{0,1999}?\\S)??';
const pieces = new RegExp([
	'(?<tick>`+)(?<code>[^`](?:[^]*?[^`])??)\\k<tick>(?!`)',
	'\\\\(?<plain>[\\\\`*_{}\\[\\]()#+.!|~<>-])',
	'(?<shown>!?)\\[(?<name>[^\\[\\]]*)\\]\\(\\s*<?(?<to>[^\\s()<>]*(?:\\([^\\s()<>]*\\)[^\\s()<>]*)*)>?(?:\\s+"[^"]*")?\\s*\\)',
	'(?<address>\\bhttps?://[^\\s<>]*[^\\s<>.,;:!?\'")\\]*_])',
	'(?<br><br\\s*/?>)',
	`\\*\\*(?<bold>${inside}[^\\s])\\*\\*(?!\\*)`, `(?<!\\w)__(?<strong>${inside}[^\\s])__(?!\\w)`,
	`\\*(?<slanted>(?!\\*)${inside}[^\\s*])\\*(?!\\*)`, `(?<!\\w)_(?<slant>(?!_)${inside}[^\\s_])_(?!\\w)`,
	`~~(?<gone>${inside}[^\\s])~~`,
].join('|'), 'g');

const text = said => said.split('\n').map((line, i) => i ? html`<br>${line}` : line);

/** Where the files of a game are on the web, for the path of one from the top of its repository, or null if that isn't known or the path is none. */
export function addressOf(files, path) {
	const [, its, where = ''] = /^(?:\.\/|\/(?!\/))?([^#?]+)(#.*)?$/.exec(decoded(path)) ?? [];
	return files && its && !/^[a-z][a-z0-9+.-]*:|^\/|(^|\/)\.\.(\/|$)|\\/i.test(its) ? files.replace('{path}', () => encodeURI(its)) + where : null;
}
const decoded = path => { try { return decodeURI(path); } catch { return path; } };

// Only the web is gone to from here, and the files of the game if it says where those are
function link(to, name) {
	const address = /^https?:\/\//i.test(to) ? to : addressOf(home?.files, to);
	return address ? html`<a href="${address}" target="_blank" rel="noopener noreferrer">${name}</a>` : html`<span title="${to}">${name}</span>`;
}

// One that somebody has sent along. Any other would have whoever reads the note ask somebody else for it
function shownAs(to, name) {
	const at = home && picture.exec(to)?.[1];
	return at ? html`<a class="illus" href="${home.path}/pictures/${at}" data-big="${home.path}/pictures/${at}"><img src="${home.path}/pictures/${at}" alt="${name}" loading="lazy">${name && html`<span class="q s">${name}</span>`}</a>` : picture.test(to) ? name : link(to, name || to);
}

function inline(said) {
	const made = [];
	let from = 0;
	for (const found of said.matchAll(pieces)) {
		const { code, plain, shown, name, to, address, br, bold, strong, slanted, slant, gone } = found.groups;
		made.push(text(said.slice(from, found.index)));
		from = found.index + found[0].length;
		made.push(code != null ? html`<code>${code}</code>`
			: plain != null ? plain
			: to != null ? shown ? shownAs(to, name) : link(to, name ? inline(name) : to)
			: address != null ? link(address, address)
			: br ? html`<br>`
			: bold ?? strong ? html`<strong>${inline(bold ?? strong)}</strong>`
			: slanted ?? slant ? html`<em>${inline(slanted ?? slant)}</em>`
			: html`<del>${inline(gone)}</del>`);
	}
	made.push(text(said.slice(from)));
	return made;
}

/** What is between the lines of a table's row. One that is in code, or has a backslash before it, is only a letter. */
function cells(line) {
	const all = [''];
	for (const [part] of line.trim().replace(/^\|/, '').matchAll(/\\\||`[^`]*`|\||[^|`\\]+|[^]/g))
		if (part === '|') all.push(''); else all[all.length - 1] += part === '\\|' ? '|' : part;
	if (all.length > 1 && !all.at(-1).trim()) all.pop();
	return all.map(cell => cell.trim());
}

const isTable = (line, next) => line.includes('|') && !!next?.includes('-') && divider.test(next.trim()) && cells(line).length === cells(next).length;
// A number in the middle of what somebody writes is no list, unless it is the first
const begins = (line, next) => !line.trim() || fence.test(line) || heading.test(line) || rule.test(line) || quote.test(line) || /^\s*([-*+]|1[.)])\s+\S/.test(line) || isTable(line, next);
const indentOf = line => /^\s*/.exec(line)[0].length;

function blocks(lines, deep = 0) {
	if (deep > mostDeep) return html`<p>${text(lines.join('\n'))}</p>`;
	const made = [];
	/** All the lines from here on that are like the first, without it. */
	const taken = (i, isIt) => { let end = i + 1; while (end < lines.length && isIt(lines[end], end)) end++; return lines.slice(i, end); };
	for (let i = 0; i < lines.length;) {
		const line = lines[i];
		let found;
		if (!line.trim()) i++;
		else if ((found = fence.exec(line))) {
			const its = taken(i, next => !next.trim().startsWith(found[1]));
			made.push(html`<pre>${its.slice(1).join('\n')}</pre>`);
			i += its.length + 1;
		} else if ((found = heading.exec(line))) {
			// It can have more of them behind it as well
			const title = inline(line.trim().slice(found[1].length).trim().replace(/\s#+$/, '').trimEnd());
			made.push(found[1].length < 3 ? html`<h4>${title}</h4>` : html`<h5>${title}</h5>`);
			i++;
		} else if (rule.test(line)) {
			made.push(html`<hr>`);
			i++;
		} else if (quote.test(line)) {
			const its = taken(i, next => quote.test(next));
			made.push(html`<blockquote>${blocks(its.map(one => one.replace(quote, '')), deep + 1)}</blockquote>`);
			i += its.length;
		} else if (isTable(line, lines[i + 1])) {
			const its = taken(i, next => next.includes('|') && !!next.trim()), [head, , ...rows] = its.map(cells);
			made.push(html`<div class="wide"><table><thead><tr>${head.map(cell => html`<th>${inline(cell)}</th>`)}</tr></thead><tbody>${rows.map(row => html`<tr>${head.map((_, k) => html`<td>${inline(row[k] ?? '')}</td>`)}</tr>`)}</tbody></table></div>`);
			i += its.length;
		} else if (item.test(line)) {
			const [its, length] = list(lines.slice(i), deep + 1);
			made.push(its);
			i += length;
		} else {
			const its = taken(i, (next, at) => !begins(next, lines[at + 1]));
			made.push(html`<p>${inline(its.map(one => one.trim()).join('\n'))}</p>`);
			i += its.length;
		}
	}
	return made;
}

/** A list at the start of some lines, with what is under each of its items, and how many lines it takes. */
function list(lines, deep) {
	const [, { length: edge }, mark] = item.exec(lines[0]), isNumbered = /\d/.test(mark), items = [];
	let i = 0, isLoose = false;
	for (; i < lines.length; i++) {
		const line = lines[i], found = item.exec(line), isBelow = indentOf(line) > edge;
		if (!line.trim()) {
			const next = lines.slice(i).find(one => one.trim());
			if (next == null || !(indentOf(next) > edge || isNext(item.exec(next)))) break;
			items.at(-1).lines.push('');
			isLoose ||= !(item.exec(next) && indentOf(next) > edge);
		} else if (isNext(found)) items.push({ inner: found[0].length, lines: [line.slice(found[0].length)] });
		else if (isBelow || !begins(line, lines[i + 1]) && lines[i - 1].trim()) items.at(-1).lines.push(line.slice(Math.min(indentOf(line), items.at(-1).inner)));
		else break;
	}
	const its = items.map(({ lines }) => { const first = lines.findIndex((line, at) => at > 0 && begins(line, lines[at + 1])); return html`<li>${isLoose || first === 0 ? blocks(lines, deep) : [inline(lines.slice(0, first < 0 ? undefined : first).map(line => line.trim()).join('\n')), first < 0 ? null : blocks(lines.slice(first), deep)]}</li>`; });
	const start = parseInt(mark);
	return [isNumbered ? start === 1 ? html`<ol>${its}</ol>` : html`<ol start="${start}">${its}</ol>` : html`<ul>${its}</ul>`, i];

	function isNext(found) { return !!found && found[1].length <= edge + 1 && /\d/.test(found[2]) === isNumbered; }
}

/** The words of a note without how they look, for where there is only room for a line of it. */
export const bare = said => (said ?? '').replace(/^\s*(#{1,6}(?=\s)|>|[-*+](?=\s)|`{3,}\w*)\s*/gm, '').replace(/!?\[([^\[\]]*)\]\([^()\s]*\)/g, '$1').replace(/(\*\*|__|~~|`)/g, '').replace(/\s*\n\s*/g, ' ').trim();

/** A note, as whoever wrote it meant it to look. */
export const notes = said => html`<div class="notes">${blocks((said ?? '').replace(/\r\n?/g, '\n').replace(/\t/g, '    ').split('\n'))}</div>`;
