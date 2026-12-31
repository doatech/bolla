import assert from 'node:assert/strict';
import { existsSync, mkdirSync, mkdtempSync, rmSync, statSync, writeFileSync } from 'node:fs';
import http from 'node:http';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { afterEach, beforeEach, describe, it } from 'node:test';
import type { Options } from '../server.ts';
import { ANN, BEN, CID, DAY, DEE, EVE, EVERYONE, identOf, run, startPlayers } from './helpers.ts';

function ask(socketPath: string): Promise<{ status: number; text: string }> {
  return new Promise((resolve, reject) => {
    http
      .get({ socketPath, path: '/', agent: false }, async (res) => {
        let text = '';
        for await (const chunk of res) text += chunk;
        resolve({ status: res.statusCode!, text });
      })
      .on('error', reject);
  });
}

describe('stats for the owner', { skip: process.platform === 'win32' }, () => {
  let dir: string;
  let statsSocket: string;
  let clock: number;
  beforeEach(() => {
    dir = mkdtempSync(join(tmpdir(), 'bolla-stats-'));
    statsSocket = join(dir, 'stats.sock');
    clock = 100 * DAY;
  });
  afterEach(() => rmSync(dir, { recursive: true, force: true }));

  const startWithStats = (options: Options = {}) => startPlayers({ statsSocket, now: () => clock, pluginDir: dir, ...options });
  const stats = async () => JSON.parse((await ask(statsSocket)).text);

  it('counts players, profiles, friend connections, requests and blocks', async () => {
    writeFileSync(join(dir, 'Bolla.json'), JSON.stringify({ AssemblyVersion: '1.2.3.0' }));
    const s = await startWithStats();
    try {
      await s.put(ANN);
      clock += 8 * DAY;
      await s.put(BEN);
      await s.put(CID, { audience: 'friends' });
      await s.put(DEE);
      await s.befriend(BEN, CID);
      await s.ask(DEE, BEN);
      await s.block(CID, DEE);
      await s.unshare(DEE);
      await s.poll(BEN);
      await s.poll(CID);

      const { uptimeSeconds, memoryBytes, memoryLimitBytes, databaseBytes, errors, ...counts } = await stats();
      assert.deepEqual(counts, {
        online: 2,
        profiles: { everyone: 2, friendsOnly: 1, notShared: 1 },
        thisWeek: 3,
        friendConnections: 1,
        requests: 1,
        blocks: 1,
        bans: 0,
        version: '1.2.3.0',
      });
      for (const n of [uptimeSeconds, errors]) assert.ok(Number.isInteger(n) && n >= 0);
      assert.ok(databaseBytes > 0 && memoryBytes > 0 && memoryBytes < memoryLimitBytes);
    } finally {
      await s.close();
    }
  });

  it('says nothing about players who appear offline, only look, or are gone', async () => {
    const s = await startWithStats();
    try {
      for (const who of [ANN, BEN, CID]) await s.put(who);
      await s.poll(ANN);
      await s.poll(BEN, { invisible: true });
      await s.watch(EVE, EVERYONE);
      await s.poll(CID);
      assert.equal((await stats()).online, 2);
      await s.as(CID, 'DELETE', '/v7/presence', { ident: identOf(CID) });
      assert.equal((await stats()).online, 1);
      clock += 31_000;
      assert.equal((await stats()).online, 0);
    } finally {
      await s.close();
    }
  });

  it('counts the stored ones at most once a minute', async () => {
    const s = await startWithStats();
    try {
      assert.equal((await stats()).profiles.everyone, 0);
      await s.put(ANN);
      assert.equal((await stats()).profiles.everyone, 0);
      clock += 60_000;
      assert.equal((await stats()).profiles.everyone, 1);
    } finally {
      await s.close();
    }
  });

  it('lets players in while it counts, and counts once for everyone who asks', async () => {
    const s = await startWithStats();
    try {
      let done = false;
      const counting = Promise.all([stats(), stats()]).finally(() => {
        done = true;
      });
      let served = 0;
      while (!done) {
        await s.put(ANN);
        served++;
      }
      const [first, second] = await counting;
      assert.deepEqual(first.profiles, second.profiles);
      assert.ok(served > 10); // about 2 when it counts in one go
    } finally {
      await s.close();
    }
  });

  it('stops quietly in the middle of a count', async (t) => {
    const logged = t.mock.method(console, 'error', () => {});
    const s = await startWithStats();
    const asked = ask(statsSocket).catch(() => {});
    while (!(await s.call('GET', '/healthz')).body.ok);
    await s.close();
    await asked;
    await new Promise((resolve) => setTimeout(resolve, 50));
    assert.equal(logged.mock.callCount(), 0);
  });

  it('gives numbers only, and the version', async () => {
    const s = await startWithStats();
    try {
      await s.put(ANN);
      await s.poll(ANN);
      const { version, profiles, ...rest } = await stats();
      assert.equal(version, '');
      for (const value of [...Object.values(profiles), ...Object.values(rest)]) assert.equal(typeof value, 'number');
    } finally {
      await s.close();
    }
  });

  it('counts unexpected errors, not refused requests', async (t) => {
    const logged = t.mock.method(console, 'error', () => {});
    const s = await startWithStats();
    try {
      const { errors } = await stats();
      assert.equal((await s.call('GET', '/nothing')).status, 404);
      assert.equal((await stats()).errors, errors);
      writeFileSync(join(dir, 'Bolla.json'), 'not JSON');
      assert.equal((await s.call('GET', '/plugin/repo.json')).status, 500);
      assert.equal((await stats()).errors, errors + 1);
      assert.equal(logged.mock.callCount(), 1);
    } finally {
      await s.close();
    }
  });

  it('is not on the port that players reach', async () => {
    const s = await startWithStats();
    try {
      for (const path of ['/', '/stats', '/stats.sock', '/v7/stats', '/healthz/stats']) {
        for (const from of [undefined, '127.0.0.1', '203.0.113.1']) assert.equal((await s.call('GET', path, { from })).status, 404, path);
      }
      assert.deepEqual((await s.call('GET', '/healthz')).body, { ok: true });
    } finally {
      await s.close();
    }
  });

  it('serves players all the same when it cannot start', async (t) => {
    const logged = t.mock.method(console, 'error', () => {});
    mkdirSync(statsSocket);
    for (const path of [statsSocket, join(dir, 'missing', 'stats.sock')]) {
      const s = await startWithStats({ statsSocket: path });
      try {
        assert.equal((await s.put(ANN)).status, 200);
      } finally {
        await s.close();
      }
    }
    assert.equal(logged.mock.callCount(), 2);
  });

  it('is there with the service, also after it was killed, and gone after it was stopped', async () => {
    const dbPath = join(dir, 'profiles.db');
    for (const signal of ['SIGKILL', 'SIGTERM'] as const) {
      const { child } = await run(dbPath);
      const ended = new Promise((resolve) => child.once('exit', resolve));
      try {
        assert.equal((await ask(statsSocket)).status, 200);
        assert.equal(statSync(statsSocket).mode & 0o777, 0o600);
      } finally {
        child.kill(signal);
        await ended;
      }
      assert.equal(existsSync(statsSocket), signal === 'SIGKILL');
    }
  });
});
