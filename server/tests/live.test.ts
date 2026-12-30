import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { once } from 'node:events';
import { mkdtempSync, rmSync } from 'node:fs';
import { request } from 'node:http';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { DatabaseSync } from 'node:sqlite';
import { afterEach, describe, it } from 'node:test';
import type { Options } from '../server.ts';
import { ANN, BEN, CID, DEE, EVE, EVERYONE, identOf, secretOf, serverFile, startPlayers, WORLD } from './helpers.ts';

describe('live connections', () => {
  let s: Awaited<ReturnType<typeof startPlayers>>;
  type Line = { status: number; type?: string; text: string; ended: boolean; stop: () => void };
  let lines: Line[] = [];
  let running = false;
  const stop = async () => {
    if (running) await s.close();
    running = false;
  };
  const setup = async (options: Options = {}) => {
    s = await startPlayers({ nudgeGapMs: 0, nudgeSpreadMs: 0, ...options });
    running = true;
    for (const who of [ANN, BEN, CID]) await s.put(who);
  };
  afterEach(async () => {
    for (const line of lines) line.stop();
    lines = [];
    await stop();
  });
  const pause = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms));

  // As the plugin does it: counts how often it is told to look again.
  async function listen(who: string, { ident = identOf(who), from = '192.0.2.1' } = {}) {
    const req = request({
      port: s.port,
      method: 'POST',
      path: '/v7/live',
      agent: false,
      headers: { authorization: `Bearer ${secretOf(who)}`, 'x-forwarded-for': from },
    });
    req.end(JSON.stringify({ ident }));
    const [res] = await once(req, 'response');
    const line: Line = { status: res.statusCode, type: res.headers['content-type'], text: '', ended: false, stop: () => req.destroy() };
    req.on('error', () => {});
    res.on('error', () => {});
    res.on('close', () => {
      line.ended = true;
    });
    res.setEncoding('utf8').on('data', (text: string) => {
      line.text += text;
    });
    lines.push(line);
    return line;
  }
  // Runs an action and says which of those listening were nudged because of it.
  async function nudges(action: () => Promise<unknown>, listening = { [ANN]: lines[0], [BEN]: lines[1], [CID]: lines[2] }) {
    const count = () => Object.values(listening).map((line) => line.text.split('data:').length);
    await pause(100); // for those still on their way
    const before = count();
    await action();
    await pause(150);
    const after = count();
    return Object.keys(listening).filter((_, i) => after[i] !== before[i]);
  }
  const listenAll = async () => {
    for (const who of [ANN, BEN, CID]) await listen(who);
  };

  it('is only for the owner of a profile', async () => {
    await setup();
    const line = await listen(ANN);
    assert.deepEqual([line.status, line.type], [200, 'text/event-stream']);
    const refused = async (who: string, ident?: string) => (await listen(who, { ident })).status;
    assert.equal(await refused(BEN, identOf(ANN)), 409); // the same as without a profile
    assert.equal(await refused(DEE), 409);
    assert.equal(await refused(ANN, 'x'), 400);
    assert.equal((await s.call('POST', '/v7/live', { body: { ident: identOf(ANN) } })).status, 401);
    assert.equal((await s.as(ANN, 'GET', '/v7/live')).status, 404);
    assert.equal(await s.lists(EVE, ANN), false); // it does not make anyone online
  });

  it('nudges those who said first that someone is around them, once that one says so as well', async () => {
    await setup();
    await listenAll();
    const near = (...others: string[]) => ({ prefixes: others.map((who) => identOf(who).slice(0, 4)) });
    assert.deepEqual(await nudges(() => s.poll(ANN, near(BEN))), []); // Ben has not said so, and must not learn it
    assert.deepEqual(await nudges(() => s.poll(CID, near(ANN))), []); // nor Ann, of Cid
    assert.deepEqual(await nudges(() => s.poll(BEN, near(ANN))), [ANN]);
    assert.deepEqual(await nudges(() => s.poll(BEN, near(ANN))), []); // nothing new
    assert.deepEqual(await nudges(() => s.poll(BEN, near())), []);
    assert.deepEqual(await nudges(() => s.poll(BEN, near(ANN))), []); // only dropped out for one call
  });

  it('nudges those who see a player when the profile changes or the player leaves', async () => {
    await setup();
    await listenAll();
    for (const who of [ANN, BEN]) await s.poll(who);
    assert.deepEqual(await nudges(() => s.put(ANN, { bio: 'new' })), [BEN]);
    assert.deepEqual(await nudges(() => s.put(ANN, { bio: 'new' })), []);
    assert.deepEqual(await nudges(() => s.poll(ANN, { job: 3, state: 'away' })), []); // for friends only
    assert.deepEqual(await nudges(() => s.poll(ANN, { invisible: true })), [BEN]);
    assert.deepEqual(await nudges(() => s.put(ANN, { bio: 'unseen' })), []);
    assert.deepEqual(await nudges(() => s.poll(ANN, { invisible: true })), []);
    assert.deepEqual(await nudges(() => s.poll(ANN)), [BEN]);
    assert.deepEqual(await nudges(() => s.as(ANN, 'DELETE', '/v7/presence', { ident: identOf(ANN) })), [BEN]);
    await s.poll(ANN);
    assert.deepEqual(await nudges(() => s.put(ANN, { audience: 'friends' })), [BEN]); // gone for him
    assert.deepEqual(await nudges(() => s.put(ANN, { audience: 'friends', bio: 'secret' })), []);
    await s.put(ANN);
    assert.deepEqual(await nudges(() => s.unshare(ANN)), [BEN]);
    assert.deepEqual(await nudges(() => s.poll(ANN)), []);
    await s.put(ANN);
    await s.poll(ANN);
    assert.deepEqual(await nudges(() => s.remove(ANN)), [BEN]);
    assert.equal(lines[0].ended, true);
  });

  it('nudges friends about what they see of a player, and only then', async () => {
    await setup();
    await s.befriend(ANN, BEN);
    await s.ask(ANN, CID); // to whom she is still nobody
    await listenAll();
    const far = { prefixes: [] };
    assert.deepEqual(await nudges(() => s.poll(ANN, far)), [BEN]);
    assert.deepEqual(await nudges(() => s.poll(ANN, far)), []);
    assert.deepEqual(await nudges(() => s.poll(ANN, { ...far, job: 24 })), [BEN]);
    assert.deepEqual(await nudges(() => s.poll(ANN, { ...far, job: 24, state: 'rp' })), [BEN]);
    assert.deepEqual(await nudges(() => s.put(ANN, { bio: 'new' })), [BEN]);

    assert.deepEqual(await nudges(() => s.poll(ANN, { ...far, invisible: true })), [BEN]); // offline from here on
    assert.deepEqual(await nudges(() => s.poll(ANN, { ...far, invisible: true, job: 5, state: 'busy' })), []);
    assert.deepEqual(await nudges(() => s.as(ANN, 'DELETE', '/v7/presence', { ident: identOf(ANN) })), []);
    assert.deepEqual(await nudges(() => s.put(ANN, { bio: 'invisible' })), []);
    assert.deepEqual(await nudges(() => s.poll(ANN, far)), [BEN]);
  });

  it('never nudges across a block, in either direction', async () => {
    for (const [blocker, blocked] of [
      [ANN, BEN],
      [BEN, ANN],
    ]) {
      await setup();
      await s.befriend(ANN, BEN);
      await listenAll();
      for (const who of [ANN, BEN]) await s.poll(who);
      // As when she goes offline: without it he could tell that it was a block.
      assert.deepEqual(await nudges(() => s.block(blocker, blocked)), [blocked]);
      assert.deepEqual(await nudges(() => s.block(blocker, blocked)), []);
      assert.deepEqual(
        await nudges(async () => {
          await s.put(ANN, { bio: 'new' });
          await s.poll(ANN, { state: 'rp' });
          await s.poll(ANN, { invisible: true });
          await s.poll(ANN);
          await s.ask(ANN, BEN);
        }),
        [],
      );
      assert.deepEqual(await nudges(() => s.unblock(blocker, blocked)), [blocked]); // and as when she comes online
      assert.deepEqual(await nudges(() => s.unblock(blocker, blocked)), []);
      await s.block(blocker, blocked);
      assert.deepEqual(await nudges(() => s.remove(ANN)), []);
      if (blocker === ANN) {
        for (const line of lines) line.stop();
        lines = [];
        await stop();
      }
    }
  });

  it('nudges about a friend request and its acceptance, once', async () => {
    await setup();
    await listenAll();
    assert.deepEqual(await nudges(() => s.ask(ANN, BEN)), [BEN]);
    assert.deepEqual(await nudges(() => s.ask(ANN, BEN)), []);
    assert.deepEqual(await nudges(() => s.ask(BEN, ANN)), [ANN]);
    assert.deepEqual(await nudges(() => s.unfriend(BEN, ANN)), []); // she doesn't see him online
    await s.befriend(ANN, BEN);
    await s.poll(BEN, { prefixes: [] });
    assert.deepEqual(await nudges(() => s.unfriend(BEN, ANN)), [ANN]); // or it would differ from a block
    assert.deepEqual(await nudges(() => s.unfriend(BEN, ANN)), []);
  });

  it('says nothing about a request that the other player does not take', async () => {
    await setup();
    await listenAll();
    await s.poll(BEN, { requests: 'near' });
    assert.deepEqual(await nudges(() => s.ask(ANN, BEN)), []);
    await s.poll(BEN, { requests: 'near' });
    assert.deepEqual(await nudges(() => s.ask(CID, BEN, { prefixes: EVERYONE })), [BEN]);
    await s.poll(BEN, { requests: 'nobody' });
    await s.unfriend(CID, BEN);
    await s.poll(CID); // so that Ben has him in sight, and would hear of a request taken back
    assert.deepEqual(await nudges(() => s.ask(CID, BEN, { prefixes: EVERYONE })), []);
    assert.deepEqual(await nudges(() => s.unfriend(CID, BEN)), []);
    await s.ask(CID, BEN);
    assert.deepEqual(await nudges(() => s.ask(BEN, CID)), [CID]);
  });

  it('survives a database that is locked for too long', async (t) => {
    const dir = mkdtempSync(join(tmpdir(), 'bolla-live-'));
    try {
      const dbPath = join(dir, 'profiles.db');
      const logged = t.mock.method(console, 'error', () => {});
      await setup({ dbPath, nudgeGapMs: 400 });
      await listenAll();
      for (const who of [ANN, BEN]) await s.poll(who);
      await nudges(() => s.put(ANN, { bio: '1' }));
      await s.put(ANN, { bio: '2' }); // Ben's nudge is due in a moment
      const other = new DatabaseSync(dbPath);
      other.exec('begin exclusive');
      await pause(500); // the server waits 5 seconds for it, and with it this process
      other.exec('rollback');
      other.close();
      assert.match(logged.mock.calls[0].arguments[0], /locked/);
      assert.deepEqual(await nudges(() => s.put(ANN, { bio: '3' })), [BEN]);
    } finally {
      await stop();
      rmSync(dir, { recursive: true, force: true });
    }
  });

  it('leaves a gap between two, and none for what a call has answered', async () => {
    await setup({ nudgeGapMs: 800 });
    await listenAll();
    for (const who of [ANN, BEN]) await s.poll(who);
    assert.deepEqual(await nudges(() => s.put(ANN, { bio: '1' })), [BEN]);
    const count = () => lines[1].text.split('data:').length - 1;
    const before = count();
    for (const bio of ['2', '3', '4']) await s.put(ANN, { bio });
    await pause(200);
    assert.equal(count(), before);
    await pause(800);
    assert.equal(count(), before + 1);
    await s.put(ANN, { bio: '5' });
    await s.poll(BEN);
    await pause(1000);
    assert.equal(count(), before + 1);
  });

  it('takes as long for one listener as for many, or the delay would tell how many there are', async (t) => {
    await setup({ nudgeSpreadMs: 500 });
    await listenAll();
    await s.poll(BEN);
    await s.poll(CID);
    await pause(600); // what they were told about each other
    const waits = t.mock.method(globalThis, 'setTimeout');
    t.mock.method(Math, 'random', () => 0.5);
    const put = () => waits.mock.calls.filter((call) => call.arguments[1] === 50 + 0.5 * 500).length;
    await s.poll(ANN); // Ben and Cid
    assert.equal(put(), 2);
    await pause(400);
    await s.ask(ANN, BEN); // Ben alone
    assert.equal(put(), 3);
  });

  it('keeps one for each player, and a limited number for each address and in all', async () => {
    await setup({ streamsPerClient: 2, maxStreams: 3 });
    await s.put(DEE);
    const first = await listen(ANN);
    for (let i = 0; i < 5; i++) assert.equal((await listen(ANN)).status, 200);
    await pause(50);
    assert.equal(first.ended, true);
    const ben = await listen(BEN);
    assert.equal(ben.status, 200);
    assert.equal((await listen(CID)).status, 429);
    ben.stop();
    await pause(50);
    assert.equal((await listen(CID)).status, 200);
    assert.equal((await listen(BEN, { from: '192.0.2.2' })).status, 200);
    assert.equal((await listen(DEE, { from: '192.0.2.3' })).status, 429);
  });

  it('ends when the owner gives the character to someone else', async () => {
    const dir = mkdtempSync(join(tmpdir(), 'bolla-live-'));
    try {
      const dbPath = join(dir, 'profiles.db');
      await setup({ dbPath });
      await listenAll();
      for (const who of [ANN, BEN]) await s.poll(who);
      const code = createHash('sha256').update(secretOf(DEE)).digest('hex');
      const { status } = spawnSync(process.execPath, [serverFile, 'give', `${BEN}@${WORLD}`, code], {
        env: { ...process.env, DB_PATH: dbPath },
        encoding: 'utf8',
      });
      assert.equal(status, 0);
      assert.deepEqual(await nudges(() => s.put(ANN, { bio: 'new' })), []);
      assert.equal(lines[1].ended, true);
    } finally {
      await stop();
      rmSync(dir, { recursive: true, force: true });
    }
  });

  it('does not keep the server from stopping', async () => {
    await setup();
    await listenAll();
    const started = performance.now();
    await stop();
    assert.ok(performance.now() - started < 1000);
    await pause(50);
    assert.ok(lines.every((line) => line.ended));
  });
});
