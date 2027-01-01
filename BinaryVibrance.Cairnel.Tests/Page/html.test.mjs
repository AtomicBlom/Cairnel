import assert from 'node:assert/strict';
import { test } from 'node:test';
import { html, show } from '../../BinaryVibrance.Cairnel.Server/Page/html.js';

const made = what => { const element = { querySelectorAll: () => [] }; show(element, what); return element.innerHTML; };

test('what somebody else wrote is only ever text', () => {
	const said = `<img src=x onerror="alert('1')">\`&`;
	assert.equal(made(html`<a title="${said}">${said}</a>`), '<a title="&#60;img src=x onerror=&#34;alert(&#39;1&#39;)&#34;&#62;&#96;&#38;">&#60;img src=x onerror=&#34;alert(&#39;1&#39;)&#34;&#62;&#96;&#38;</a>');
	// Not even if it looks like something that was made here
	assert.equal(made(html`${{ text: '<b>' }}${JSON.parse('{"text":"<b>"}')}`), '[object Object][object Object]');
});

test('parts can be put into each other, and nothing is left out as nothing', () => {
	assert.equal(made(html`${[1, 2].map(n => html`<i>${n}</i>`)}${null}${false}${undefined}${0}${''}`), '<i>1</i><i>2</i>0');
});
