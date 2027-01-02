// Little drawings that stand beside a word, and never in place of one
import { html } from './html.js';

const drawn = {
	inbox: html`<path d="M3 13l3-8h12l3 8v6H3z"/><path d="M3 13h5l1.5 3h5L16 13h5"/>`,
	yes: html`<path d="M5 13l4 4L19 7"/>`,
	no: html`<path d="M6 6l12 12M18 6L6 18"/>`,
	talk: html`<path d="M4 5h16v11H11l-5 4v-4H4z"/>`,
	out: html`<path d="M14 4h6v6M20 4l-9 9M18 14v6H4V6h6"/>`,
	pen: html`<path d="M4 20l1-4L16.5 4.5a2.1 2.1 0 0 1 3 3L8 19z"/><path d="M14 7l3 3"/>`,
};

export const icon = name => html`<svg class="icon" viewBox="0 0 24 24" aria-hidden="true">${drawn[name]}</svg>`;
