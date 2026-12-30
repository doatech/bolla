import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { once } from 'node:events';
import { existsSync, mkdtempSync, readFileSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { connect } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { DatabaseSync } from 'node:sqlite';
import { afterEach, beforeEach, describe, it } from 'node:test';
import { createServer } from '../server.ts';
import { ANN, BEN, CID, DAY, DEE, EVE, EVERYONE, type Ident, identOf, run, secretOf, serverFile, startPlayers, WORLD } from './helpers.ts';

describe('friends across restarts and owner tools', () => {
  let dir: string;
  let dbPath: string;
  beforeEach(() => {
    dir = mkdtempSync(join(tmpdir(), 'bolla-friends-'));
    dbPath = join(dir, 'profiles.db');
  });
  afterEach(() => rmSync(dir, { recursive: true, force: true }));

  it('drops the friendship when a profile expires, and tells the other side', async () => {
    let clock = 100 * DAY;
    let s = await startPlayers({ dbPath, now: () => clock });
    let before: number;
    try {
      for (const who of [ANN, BEN]) await s.put(who);
      await s.befriend(ANN, BEN);
      before = (await s.social(BEN)).social;
      clock += 59 * DAY;
      await s.social(BEN);
    } finally {
      await s.close();
    }

    clock += 2 * DAY;
    s = await startPlayers({ dbPath, now: () => clock });
    try {
      assert.equal(await s.own(identOf(ANN), secretOf(ANN)), undefined);
      const { social, friends } = await s.social(BEN);
      assert.deepEqual(friends, []);
      assert.notEqual(social, before);
    } finally {
      await s.close();
    }
  });

  it('goes on with a database from before players could choose who may ask them', async () => {
    let s = await startPlayers({ dbPath });
    try {
      for (const who of [ANN, BEN, CID]) await s.put(who);
      await s.befriend(ANN, BEN);
      await s.ask(CID, ANN);
    } finally {
      await s.close();
    }
    const db = new DatabaseSync(dbPath);
    db.exec('alter table profiles drop column requests; alter table friends drop column near');
    db.close();
    for (const expected of [1, 0]) {
      s = await startPlayers({ dbPath });
      try {
        const { friends, incoming } = await s.social(ANN);
        assert.deepEqual([friends.length, incoming.length], [1, expected]);
        await s.poll(ANN, { requests: 'nobody' });
      } finally {
        await s.close();
      }
    }
  });

  it('leaves out what is damaged, and takes a new profile in its place', async (t) => {
    const logged = t.mock.method(console, 'error', () => {});
    let s = await startPlayers({ dbPath });
    try {
      for (const who of [ANN, BEN, CID, DEE]) await s.put(who);
      for (const who of [ANN, CID]) await s.befriend(who, BEN);
      await s.ask(DEE, BEN);
    } finally {
      await s.close();
    }
    const db = new DatabaseSync(dbPath);
    // Two profiles, one changed and one cut short, and the name of one of Ben's friends.
    const bodies = db.prepare('select id, body from profiles order by rev limit 2').all();
    const damage = db.prepare('update profiles set body = ? where id = ?');
    const changed = Uint8Array.from(bodies[0].body as Uint8Array, (byte, i) => (i === 20 ? byte ^ 1 : byte));
    damage.run(changed, bodies[0].id);
    damage.run(new Uint8Array(3), bodies[1].id);
    db.exec(`update friends set person = x'00' where id = '${bodies[0].id}'`);
    // As if Ann had just come to another PC, which gets the profile from before first when there is one.
    db.exec(`update profiles set returned = 1 where id = '${bodies[0].id}'`);
    db.close();

    s = await startPlayers({ dbPath });
    try {
      for (const who of [ANN, BEN, CID]) await s.poll(who);
      const batch = async () =>
        (
          await s.as(EVE, 'POST', '/v7/profiles', {
            ident: identOf(EVE),
            idents: [ANN, BEN, CID].map((who) => identOf(who)),
            prefixes: EVERYONE,
          })
        ).body.profiles
          .map((p: Ident) => p.ident)
          .sort();
      assert.deepEqual(await batch(), [identOf(CID)]);
      const { friends, incoming } = await s.social(BEN);
      const names = (list: (Ident & { name?: string })[]) => Object.fromEntries(list.map((p) => [p.ident, p.name]));
      assert.deepEqual(names(friends), { [identOf(ANN)]: undefined, [identOf(CID)]: CID }); // still a friend
      assert.deepEqual(names(incoming), { [identOf(DEE)]: DEE });
      await batch();
      // Each once. Node itself may warn as well.
      assert.equal(logged.mock.calls.filter((call) => /damaged/.test(call.arguments[0])).length, 3);

      for (const who of [ANN, BEN]) assert.ok((await s.put(who)).body.rev);
      assert.deepEqual(await batch(), [ANN, BEN, CID].map((who) => identOf(who)).sort());
    } finally {
      await s.close();
    }
  });

  it('keeps the friends and blocks of everyone else when an id is damaged', async () => {
    let s = await startPlayers({ dbPath });
    try {
      for (const who of [ANN, BEN, CID, DEE]) await s.put(who);
      await s.block(ANN, EVE);
      await s.ask(ANN, DEE);
      await s.befriend(BEN, CID);
      await s.block(BEN, EVE);
    } finally {
      await s.close();
    }
    const db = new DatabaseSync(dbPath);
    const [ann] = db.prepare('select id from profiles order by rev').all();
    for (const table of ['blocks', 'friends']) {
      db.prepare(`update ${table} set other = substr(other, 1, 2) || '!' || substr(other, 4) where id = ?`).run(ann.id);
    }
    db.close();

    s = await startPlayers({ dbPath });
    try {
      for (const who of [ANN, BEN, CID]) await s.poll(who);
      await s.social(ANN);
      const { friends, blocked } = await s.social(BEN);
      assert.deepEqual([friends.map((p: Ident) => p.ident), blocked], [[identOf(CID)], [identOf(EVE)]]);
      assert.equal((await s.poll(BEN)).body.friends.length, 1);
    } finally {
      await s.close();
    }
  });

  it('keeps whether two were near each other only while a request is open', async () => {
    const s = await startPlayers({ dbPath });
    const near = () => {
      const db = new DatabaseSync(dbPath, { readOnly: true });
      const rows = db.prepare('select near from friends order by near').all();
      db.close();
      return rows.map((row) => row.near);
    };
    try {
      for (const who of [ANN, BEN]) {
        await s.put(who);
        await s.poll(who);
      }
      await s.ask(ANN, BEN, { prefixes: EVERYONE });
      assert.deepEqual(near(), [1]);
      await s.ask(BEN, ANN, { prefixes: EVERYONE });
      assert.deepEqual(near(), [0, 0]);
    } finally {
      await s.close();
    }
  });

  it('neither starts nor changes anything without the right key', async () => {
    const keyPath = join(dir, 'elsewhere.key');
    let s = await startPlayers({ dbPath, keyPath });
    await s.put(ANN);
    await s.close();
    const [data, key] = [readFileSync(dbPath), readFileSync(keyPath)];
    assert.match(key.toString(), /^[0-9a-f]{64}\n$/);
    if (process.platform !== 'win32') assert.equal(statSync(keyPath).mode & 0o777, 0o600);
    for (const who of [ANN, identOf(ANN)]) assert.ok(!data.includes(who), who);
    const refused = (message: RegExp) => {
      assert.throws(() => createServer({ dbPath, keyPath }), message);
      assert.deepEqual(readFileSync(dbPath), data);
    };
    rmSync(keyPath);
    refused(/elsewhere\.key is missing/);
    assert.equal(existsSync(keyPath), false);
    writeFileSync(keyPath, 'f'.repeat(64));
    refused(/not the one this database was encrypted with/);
    writeFileSync(keyPath, '');
    refused(/holds no key/);
    writeFileSync(keyPath, key);
    s = await startPlayers({ dbPath, keyPath });
    try {
      assert.ok(await s.see(ANN, ANN));
    } finally {
      await s.close();
    }
  });

  it('leaves nothing of a deleted profile in the file, not even encrypted', async () => {
    const s = await startPlayers({ dbPath });
    try {
      await s.put(ANN, { bio: 'x'.repeat(500) });
      await s.put(BEN);
      await s.befriend(ANN, BEN);
      const db = new DatabaseSync(dbPath, { readOnly: true });
      const traces = [
        ...db
          .prepare('select body from profiles')
          .all()
          .map((row) => row.body),
        ...db
          .prepare('select person from friends')
          .all()
          .map((row) => row.person),
      ].map((blob) => Buffer.from((blob as Uint8Array).subarray(0, 40)));
      db.close();
      const left = () => traces.filter((trace) => readFileSync(dbPath).includes(trace)).length;
      assert.equal(left(), 4);
      for (const who of [ANN, BEN]) await s.remove(who);
      assert.equal(left(), 0);
    } finally {
      await s.close();
    }
  });

  it('leaves nothing of what someone wrote who stopped sharing', async () => {
    const s = await startPlayers({ dbPath });
    try {
      await s.put(ANN, { bio: 'x'.repeat(500) });
      const db = new DatabaseSync(dbPath, { readOnly: true });
      const trace = Buffer.from((db.prepare('select body from profiles').get()!.body as Uint8Array).subarray(0, 40));
      db.close();
      assert.ok(readFileSync(dbPath).includes(trace));
      await s.unshare(ANN);
      assert.ok(!readFileSync(dbPath).includes(trace));
    } finally {
      await s.close();
    }
  });

  it('has owner tools that work next to the running server', async () => {
    const tool = (...args: string[]) => {
      const { status, stdout, stderr } = spawnSync(process.execPath, [serverFile, ...args], {
        env: { ...process.env, DB_PATH: dbPath, NODE_NO_WARNINGS: '1' },
        encoding: 'utf8',
      });
      return { status, out: stdout + stderr };
    };
    assert.equal(tool('remove', identOf(ANN)).status, 1);
    assert.equal(existsSync(dbPath), false);

    const s = await startPlayers({ dbPath });
    try {
      for (const who of [ANN, BEN]) await s.put(who);
      await s.befriend(ANN, BEN);
      await s.poll(ANN);
      const before = (await s.poll(BEN)).body;
      assert.equal(before.friends.length, 1);

      assert.deepEqual(tool('remove', `${ANN}@${WORLD}`), { status: 0, out: `${identOf(ANN)}: profile removed\n` });
      const after = (await s.poll(BEN)).body;
      assert.deepEqual([after.friends, after.members.map((m: Ident) => m.ident)], [[], [identOf(BEN)]]);
      assert.notEqual(after.social, before.social);
      assert.equal((await s.poll(ANN)).status, 409);
      assert.equal((await s.put(ANN)).status, 200);

      assert.deepEqual(tool('ban', identOf(ANN)), { status: 0, out: `${identOf(ANN)}: profile removed, banned\n` });
      assert.deepEqual(await s.put(ANN), { status: 403, body: { error: 'we removed it' } });
      assert.equal(await s.see(BEN, ANN), undefined);
      assert.equal(tool('ban', identOf(ANN)).status, 0);
      assert.equal(tool('unban', identOf(ANN)).status, 0);
      assert.equal((await s.put(ANN)).status, 200);

      // Ben's plugin came first with Ann's character, and is as fast to take it again as it wants.
      await s.remove(ANN);
      const annId = identOf(ANN);
      const taken = { status: 403, body: { error: "this character's profile belongs to another install of the plugin", reason: 'taken' } };
      const code = createHash('sha256').update(secretOf(ANN)).digest('hex');
      const steal = () => s.as(BEN, 'PUT', '/v7/profiles', { ident: annId, name: 'Not Ann' });
      assert.equal((await steal()).status, 200);
      await s.as(BEN, 'PUT', '/v7/friends', { ident: annId, other: identOf(BEN), name: ANN, world: WORLD });
      assert.deepEqual(await s.put(ANN), taken);
      await s.as(BEN, 'POST', '/v7/presence', { ident: annId, prefixes: EVERYONE }); // still online when it is taken away
      assert.equal(tool('ban', annId).status, 0);
      assert.deepEqual(tool('give', `${ANN}@${WORLD}`, code), {
        status: 0,
        out: `${annId}: unbanned, kept for the player with this code\n`,
      });
      assert.deepEqual(await steal(), taken);
      assert.equal(await s.see(BEN, ANN), undefined);
      assert.equal(await s.lists(BEN, ANN), false);
      assert.equal((await s.put(ANN, { blocked: [identOf(CID)] })).status, 200);
      assert.deepEqual([(await s.social(ANN)).outgoing, (await s.social(BEN)).incoming], [[], []]);
      assert.deepEqual((await s.social(ANN)).blocked, [identOf(CID)]); // whom she had blocked before all this
      await s.unblock(ANN, CID);
      await s.put(ANN, { blocked: [identOf(CID)] });
      assert.deepEqual((await s.social(ANN)).blocked, []);
      await s.poll(ANN);
      const kept = await s.see(BEN, ANN);
      assert.equal(kept.name, ANN);
      assert.match(tool('give', `${ANN}@${WORLD}`, code).out, /nothing changed/);
      assert.deepEqual(await s.see(BEN, ANN), kept);
      assert.match(tool('give', `Anna A@${WORLD}`, code).out, /no profile stored and not banned, nothing changed/);

      for (const args of [
        ['remove'],
        ['remove', 'Ann A'],
        ['drop', identOf(ANN)],
        ['give', `${ANN}@${WORLD}`],
        ['give', annId, code],
        ['give', `${ANN}@${WORLD}`, secretOf(ANN)],
        ['give', `${ANN}@0`, code],
        ['give', `${ANN}@65536`, code],
        ['give', `Ann@${WORLD}`, code],
        ['ban', annId, code],
      ]) {
        const { status, out } = tool(...args);
        assert.equal(status, 1);
        assert.match(out, /^usage:/);
      }
    } finally {
      await s.close();
    }
  });

  it('stops within a few seconds, also for a connection that never sent anything', { timeout: 20_000 }, async () => {
    const { child, port } = await run(dbPath);
    try {
      const silent = connect(port, '127.0.0.1');
      silent.on('error', () => {});
      await once(silent, 'connect');
      assert.equal((await fetch(`http://127.0.0.1:${port}/healthz`)).status, 200);
      const exited = once(child, 'exit');
      child.kill('SIGTERM');
      assert.deepEqual(await exited, [0, null]);
    } finally {
      child.kill('SIGKILL');
    }
  });
});
