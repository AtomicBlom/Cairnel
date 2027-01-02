import assert from 'node:assert/strict';
import { test } from 'node:test';
import { fileOfKey } from '../../BinaryVibrance.Cairnel.Server/Page/people.js';

test('a new key is a file that programs find the server by', () => {
	assert.deepEqual(fileOfKey(['suggest', 'read', 'sort', 'group', 'report'], 'a-key', 'https://cairnel.example.com'), { name: 'work-server.txt', text: 'https://cairnel.example.com\na-key\n' });
	assert.equal(fileOfKey(['version'], 'a-key', 'https://cairnel.example.com').name, 'version-server.txt');
	assert.equal(fileOfKey(['read', 'suggest'], 'a-key', 'https://cairnel.example.com').name, 'work-server.txt');
});
