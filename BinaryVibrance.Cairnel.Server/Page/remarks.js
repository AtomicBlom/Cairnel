// Comments on a few words of what somebody wrote: finding those words again, and showing what is said about them before it is sent

/** The words without what is between them, as a selection has other spaces and lines than the page. */
const bare = text => text.replace(/\s+/g, '');

/** Where some words are in an element, or null if they aren't there any more. */
export const rangeOf = (element, quote) => rangesOf(element, [quote])[0];

/** Where each of some words are, which come one after the other. */
export function rangesOf(element, quotes) {
	const at = [], walk = document.createTreeWalker(element, NodeFilter.SHOW_TEXT);
	let all = '';
	for (let node; (node = walk.nextNode());) {
		if (node.parentElement.closest('.remark')) continue;
		for (let i = 0; i < node.data.length; i++) if (!/\s/.test(node.data[i])) { all += node.data[i]; at.push([node, i]); }
	}
	let until = 0;
	return quotes.map(quote => {
		const wanted = bare(quote), from = wanted ? all.indexOf(wanted, until) : -1;
		if (from < 0) return null;
		until = from + wanted.length;
		const range = document.createRange(), [end, last] = at[until - 1];
		range.setStart(...at[from]);
		range.setEnd(end, last + 1);
		return range;
	});
}

/** What is selected, if it is some words of one thing that can be commented on. */
export function picked(panel) {
	const selection = getSelection(), quote = selection.toString().trim();
	if (selection.isCollapsed || !quote || quote.length > 2000) return null;
	const range = selection.getRangeAt(0), of = node => (node.nodeType === 1 ? node : node.parentElement).closest('[data-on]');
	const on = of(range.startContainer);
	return on && panel.contains(on) && on === of(range.endContainer) ? { on: on.dataset.on || null, quote, range } : null;
}

// What some words are in. Those of a suggestion go by nothing of their own once they are said, so they are looked for in each that is shown
function placeOf(panel, { on, quote }) {
	const places = [...panel.querySelectorAll(`[data-on="${on ?? ''}"]${on ? '' : ', [data-on^="suggested/"]'}`)], its = places.find(one => rangeOf(one, quote));
	return { its: its ?? places[0], range: its && rangeOf(its, quote) };
}

/** What the server takes for where some words are: the message, or nothing if they are in the note or in a suggestion. */
export const sentOn = on => on && !on.startsWith('suggested/') ? { on } : {};

/** Mark the words that somebody has said something about, where the browser can. */
export function highlight(panel, comments) {
	if (!globalThis.CSS?.highlights) return;
	const ranges = comments.map(comment => placeOf(panel, comment).range).filter(Boolean);
	CSS.highlights.set('said', new Highlight(...ranges));
}

/** Put an element below the part of the text that some words end in, or at its end. */
export function putBelow(panel, comment, element) {
	const { its, range } = placeOf(panel, comment);
	if (!its) return;
	let block = range?.endContainer.parentElement;
	while (block && block !== its && !block.parentElement.matches('.notes, .notes > :is(ul, ol), [data-on]')) block = block.parentElement;
	// Several about one part stand in the order that they were made in
	while (block?.nextElementSibling?.matches('.remark')) block = block.nextElementSibling;
	if (block && block !== its) block.after(element); else its.append(element);
}
