// Little drawings that stand beside a word, and never in place of one
import { html } from './html.js';

const drawn = {
	inbox: html`<path d="M3 13l3-8h12l3 8v6H3z"/><path d="M3 13h5l1.5 3h5L16 13h5"/>`,
	settled: html`<path d="M12 6c-2-1.5-5-2-8-2v14c3 0 6 .5 8 2 2-1.5 5-2 8-2V4c-3 0-6 .5-8 2zM12 6v14"/>`,
	yes: html`<path d="M5 13l4 4L19 7"/>`,
	no: html`<path d="M6 6l12 12M18 6L6 18"/>`,
	talk: html`<path d="M4 5h16v11H11l-5 4v-4H4z"/>`,
	out: html`<path d="M14 4h6v6M20 4l-9 9M18 14v6H4V6h6"/>`,
};

export const icon = name => html`<svg class="icon" viewBox="0 0 24 24" aria-hidden="true">${drawn[name]}</svg>`;
