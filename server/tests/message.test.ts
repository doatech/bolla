import assert from 'node:assert/strict';
import { test } from 'node:test';
import { MESSAGE, type Message, TYPES } from '../message.ts';
import { ALICE, ALICE_SECRET, start } from './helpers.ts';

const message: Message = { type: 'info', title: 'Hello', body: 'To everyone.', expires: '2027-01-07T00:00:00Z' };
const end = Date.parse(message.expires);

test('everyone who asks gets the message, also without sharing, until it expires', async (t) => {
  let time = end - 1;
  const s = await start({ message, now: () => time });
  t.after(s.close);
  await s.publish(ALICE, ALICE_SECRET);
  const expected = { type: 'info', title: 'Hello', body: 'To everyone.' };
  assert.deepEqual((await s.heartbeat(ALICE, ALICE_SECRET)).body.message, expected);
  assert.deepEqual((await s.look([])).body.message, expected);
  time = end;
  assert.equal('message' in (await s.look([])).body, false);
});

test('without a message the reply has none', async (t) => {
  const s = await start({ message: null });
  t.after(s.close);
  assert.equal('message' in (await s.look([])).body, false);
});

// The plugin cuts what is longer. A date the server can't read would mean that the message never shows.
test('the message of this version can be shown', () => {
  if (!MESSAGE) return;
  assert.ok(TYPES.includes(MESSAGE.type));
  assert.ok(MESSAGE.title.trim().length > 0 && MESSAGE.title.length <= 60);
  assert.ok(MESSAGE.body.length <= 240);
  assert.match(MESSAGE.expires, /^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\dZ$/);
  assert.ok(Number.isFinite(Date.parse(MESSAGE.expires)));
});
