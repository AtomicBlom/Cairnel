import assert from 'node:assert/strict';
import { test } from 'node:test';
import { show } from '../../BinaryVibrance.Cairnel.Server/Page/html.js';
import { notes } from '../../BinaryVibrance.Cairnel.Server/Page/markdown.js';

const made = (...lines) => { const element = { querySelectorAll: () => [] }; show(element, notes(lines.join('\n'))); return element.innerHTML.replace(/^<div class="notes">|<\/div>$/g, ''); };

test('a table is a table, with what is bold or code in it', () => {
	assert.equal(made('| Where | What she says |', '| --- | :---: |', '| The pond | **Hm.** `a|b` |', '| By the \\| wall |', '', 'After'),
		'<div class="wide"><table><thead><tr><th>Where</th><th>What she says</th></tr></thead><tbody><tr><td>The pond</td><td><strong>Hm.</strong> <code>a|b</code></td></tr><tr><td>By the | wall</td><td></td></tr></tbody></table></div><p>After</p>');
	assert.equal(made('The one | the other', '- | -', 'a | b'), '<div class="wide"><table><thead><tr><th>The one</th><th>the other</th></tr></thead><tbody><tr><td>a</td><td>b</td></tr></tbody></table></div>');
});

test('headings, quotes, code and lines between', () => {
	assert.equal(made('## What is so now', 'One', 'two', '', '> The heron: Hm.', '> The snail: Yes?', '', '---', '```js', 'a < b', '  **c**', '```', '#### Smaller'),
		'<h4>What is so now</h4><p>One<br>two</p><blockquote><p>The heron: Hm.<br>The snail: Yes?</p></blockquote><hr><pre>a &#60; b\n  **c**</pre><h5>Smaller</h5>');
	assert.equal(made('```', 'never ended'), '<pre>never ended</pre>');
});

test('lists, in each other and with more than a line in an item', () => {
	assert.equal(made('- One', '  more of it', '- Two', '  - Under it', '  - And this', '- Three', '', 'After'), '<ul><li>One<br>more of it</li><li>Two<ul><li>Under it</li><li>And this</li></ul></li><li>Three</li></ul><p>After</p>');
	assert.equal(made('3. Three', '4. Four', '', '   More of four'), '<ol start="3"><li><p>Three</p></li><li><p>Four</p><p>More of four</p></li></ol>');
	assert.equal(made('1. One', '```', 'code', '```', '2. Two'), '<ol><li>One</li></ol><pre>code</pre><ol start="2"><li>Two</li></ol>');
	assert.equal(made('- One', '1. Two'), '<ul><li>One</li></ul><ol><li>Two</li></ol>');
});

test('what only looks like it is left alone', () => {
	assert.equal(made('It was the winter of', '218. Nobody came'), '<p>It was the winter of<br>218. Nobody came</p>');
	assert.equal(made('snake_case_name and 2 * 3 * 4, a ** b, *'), '<p>snake_case_name and 2 * 3 * 4, a ** b, *</p>');
	assert.equal(made('\\*not slanted\\*, #1005 and -5'), '<p>*not slanted*, #1005 and -5</p>');
	assert.equal(made('Nothing | here'), '<p>Nothing | here</p>');
	assert.equal(made(''), '');
});

test('what is bold, slanted, both, or gone', () => {
	assert.equal(made('**Bold**, *slanted*, _so_, __this__, **with *both* in it**, ***all***, ~~gone~~ and `**code**`'),
		'<p><strong>Bold</strong>, <em>slanted</em>, <em>so</em>, <strong>this</strong>, <strong>with <em>both</em> in it</strong>, <strong><em>all</em></strong>, <del>gone</del> and <code>**code**</code></p>');
	assert.equal(made('**a** and **b**'), '<p><strong>a</strong> and <strong>b</strong></p>');
});

test('links go to the web and nowhere else, and nothing in a note is HTML', () => {
	assert.equal(made('[the **page**](https://example.com/a_(b)) and https://example.com/c.'), '<p><a href="https://example.com/a_(b)" target="_blank" rel="noopener noreferrer">the <strong>page</strong></a> and <a href="https://example.com/c" target="_blank" rel="noopener noreferrer">https://example.com/c</a>.</p>');
	assert.equal(made('[x](javascript:alert(1)) [y](../docs/heron.md)'), '<p><span title="javascript:alert(1)">x</span> <span title="../docs/heron.md">y</span></p>');
	assert.equal(made('<img src=x onerror=alert(1)> [<b>](https://example.com/"onclick="x)'), '<p>&#60;img src=x onerror=alert(1)&#62; <a href="https://example.com/&#34;onclick=&#34;x" target="_blank" rel="noopener noreferrer">&#60;b&#62;</a></p>');
});

test('a long note that never ends what it begins is read at once', () => {
	const began = performance.now();
	for (const bad of ['*a ', '**a ', '`', '[a](', '_a ', '- ', '> ', '| - ']) made(bad.repeat(50_000 / bad.length));
	assert.ok(performance.now() - began < 5000, `${performance.now() - began} ms`);
});
