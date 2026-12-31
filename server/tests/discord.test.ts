import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { once } from 'node:events';
import { mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { createServer, type Server } from 'node:http';
import type { AddressInfo } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { afterEach, beforeEach, describe, it } from 'node:test';
import type { Options } from '../server.ts';
import { ANN, BEN, CID, DEE, identOf, secretOf, serverFile, startPlayers, WORLD } from './helpers.ts';

const BOLLA = '1586015724369871130';
// Whose account an access token is for.
const [ONE, TWO] = ['100000000000000001', '100000000000000002'];
const access = (account: string, application = BOLLA) => `access-${account}-${application}`;
const CONNECT = { status: 403, body: { error: 'connect Discord to share', reason: 'discord' } };
const TAKEN = { status: 403, body: { error: "this character's profile belongs to another install of the plugin", reason: 'taken' } };
const DOWN = { status: 503, body: { error: "Discord can't be reached, try again later", reason: 'discordDown' } };

describe('registering a character with Discord', () => {
  let discord: Server;
  let asked: string[];
  let status: number;
  let dir: string;
  let dbPath: string;
  let s: Awaited<ReturnType<typeof startPlayers>>;

  beforeEach(async () => {
    dir = mkdtempSync(join(tmpdir(), 'bolla-discord-'));
    dbPath = join(dir, 'profiles.db');
    asked = [];
    status = 200;
    discord = createServer((req, res) => {
      asked.push(req.url!);
      const [, account, id] = /^Bearer access-(\d+)-(\d+)$/.exec(req.headers.authorization!) ?? [];
      res.writeHead(status === 200 && !account ? 401 : status, { 'content-type': 'application/json', location: '/' });
      res.end(JSON.stringify({ application: { id, name: 'x' }, scopes: ['identify'], user: { id: account, username: 'discord-name' } }));
    });
    discord.listen(0, '127.0.0.1');
    await once(discord, 'listening');
    s = await open();
  });
  afterEach(async () => {
    await s.close();
    discord.close();
    rmSync(dir, { recursive: true, force: true });
  });

  const open = (options: Options = {}) =>
    startPlayers({ dbPath, requireDiscord: true, discordUrl: `http://127.0.0.1:${(discord.address() as AddressInfo).port}`, ...options });
  // secret: as whom, when not from the player's own PC.
  const register = (who: string, account = access(ONE), secret = secretOf(who), from?: string) =>
    s.call('POST', '/v7/register', { secret, body: { ident: identOf(who), access: account }, from });
  const tool = (...args: string[]) =>
    spawnSync(process.execPath, [serverFile, ...args], {
      env: { ...process.env, DB_PATH: dbPath, NODE_NO_WARNINGS: '1' },
      encoding: 'utf8',
    });

  it('is needed to share, and once is enough', async () => {
    assert.deepEqual(await s.put(ANN), CONNECT);
    assert.equal((await s.poll(ANN)).status, 409);
    assert.equal((await s.watch(ANN, [])).status, 200); // looking on needs nothing
    assert.deepEqual(await register(ANN), { status: 204, body: undefined });
    assert.equal((await s.poll(ANN)).status, 409); // nothing to show yet
    assert.equal((await s.put(ANN, { status: 'here' })).status, 200);
    assert.equal((await s.put(ANN, { status: 'there' })).status, 200);
    assert.equal((await s.poll(ANN)).status, 200);
    assert.deepEqual(asked, ['/api/v10/oauth2/@me']);
    // The profile goes with its registration.
    await s.remove(ANN);
    assert.deepEqual(await s.put(ANN), CONNECT);
  });

  it('believes only Discord, and only about access given to Bolla', async () => {
    const refused = { status: 403, body: { error: "Discord didn't confirm your account, connect again", reason: 'discord' } };
    assert.deepEqual(await register(ANN, access(ONE, '1586015724369871131')), refused);
    assert.deepEqual(await register(ANN, access('1')), refused);
    assert.deepEqual(await register(ANN, 'made-up-access'), refused);
    for (const bad of ['', 'short', 'with space in it', 'x'.repeat(201), 5, null])
      assert.equal((await register(ANN, bad as string)).status, 400);
    assert.equal(asked.length, 3);
    assert.equal((await s.call('POST', '/v7/register', { body: { ident: identOf(ANN), access: access(ONE) } })).status, 401);
    assert.deepEqual(await s.put(ANN), CONNECT);
  });

  it('says so when Discord is down, and nothing else depends on it', async () => {
    await register(ANN);
    for (status of [500, 429, 404, 302]) assert.deepEqual(await register(BEN), DOWN);
    await new Promise((resolve) => discord.close(resolve).closeAllConnections());
    assert.deepEqual(await register(BEN), DOWN);
    assert.equal((await s.put(ANN)).status, 200);
    assert.equal((await s.poll(ANN)).status, 200);
  });

  it('gives a character back on a new PC, with friends and blocks, and puts the old one out', async () => {
    await register(ANN);
    await register(BEN, access(TWO));
    await s.put(ANN, { bio: 'as it was', friendsOnly: ['bio'] });
    await s.put(BEN);
    await s.befriend(ANN, BEN);
    await s.block(ANN, CID);
    const line = await fetch(`http://127.0.0.1:${s.port}/v7/live`, {
      method: 'POST',
      headers: { authorization: `Bearer ${secretOf(ANN)}` },
      body: JSON.stringify({ ident: identOf(ANN) }),
    });

    const newPc = 'new-pc-'.padEnd(43, 'x');
    const { status } = await register(ANN, access(ONE), newPc);
    assert.equal(status, 204);
    await line.text(); // ends
    assert.equal((await s.poll(ANN)).status, 409);
    assert.deepEqual(await s.put(ANN), CONNECT);
    const { friends, blocked } = (await s.call('POST', '/v7/social', { secret: newPc, body: { ident: identOf(ANN) } })).body;
    assert.deepEqual([friends.map((friend: { name: string }) => friend.name), blocked], [[BEN], [identOf(CID)]]);
  });

  it('stores nothing over a profile from another PC before that one is known there', async () => {
    await register(ANN);
    await s.put(ANN, { bio: 'as it was', friendsOnly: ['bio'] });
    const newPc = 'new-pc-'.padEnd(43, 'x');
    const put = (secret: string, profile: object) =>
      s.call('PUT', '/v7/profiles', { secret, body: { ident: identOf(ANN), name: ANN, ...profile } });
    await register(ANN, access(ONE), newPc);
    // As often as it asks, also when it registers again: any answer may get lost.
    for (let i = 0; i < 2; i++) {
      const { status, body } = await put(newPc, {});
      assert.equal(status, 200);
      assert.deepEqual([body.rev, body.returned.bio, body.returned.friendsOnly], [undefined, 'as it was', ['bio']]);
      assert.equal((await register(ANN, access(ONE), newPc)).status, 204);
    }
    assert.equal((await put(newPc, { seen: 'yes' })).status, 400);
    assert.ok((await put(newPc, { bio: 'new', seen: true })).body.rev);
    assert.ok((await put(newPc, {})).body.rev);
    assert.ok((await put(newPc, { bio: 'newer' })).body.rev);
    // And back, where sending the same as what is there says it as well.
    await register(ANN);
    assert.equal((await put(secretOf(ANN), { bio: 'newer' })).body.returned.bio, 'newer');
    assert.ok((await put(secretOf(ANN), { bio: 'newer', seen: true })).body.rev);
    assert.ok((await put(secretOf(ANN), { bio: 'newer' })).body.rev);
  });

  it('does not give a character to another account', async () => {
    await register(ANN);
    await s.put(ANN);
    assert.deepEqual(await register(ANN, access(TWO), secretOf(BEN)), TAKEN);
    assert.equal((await s.put(ANN)).status, 200);
    // Whoever has it may change to another account, and the first one doesn't get it back then.
    assert.equal((await register(ANN, access(TWO))).status, 204);
    assert.deepEqual(await register(ANN, access(ONE), secretOf(BEN)), TAKEN);
    assert.equal((await register(ANN, access(TWO), secretOf(BEN))).status, 204);
  });

  it("keeps a banned person's next characters out, but not anyone else", async () => {
    await register(ANN);
    await register(CID);
    await s.put(ANN);
    await s.put(CID);
    assert.equal(tool('ban', identOf(ANN)).status, 0);
    assert.equal(tool('ban', identOf(ANN)).status, 0); // still knows the account
    assert.deepEqual(await register(ANN), { status: 403, body: { error: 'we removed it' } });
    assert.deepEqual(await register(ANN, access(TWO)), { status: 403, body: { error: 'we removed it' } });
    assert.deepEqual(await register(DEE), { status: 403, body: { error: 'your Discord account is banned' } });
    assert.equal((await register(BEN, access(TWO))).status, 204);
    // One that was registered before has to be banned by itself.
    assert.equal((await s.put(CID)).status, 200);
    assert.equal(tool('unban', identOf(ANN)).status, 0);
    assert.equal((await register(DEE)).status, 204);
  });

  it('works with a character that was given back by hand', async () => {
    await register(ANN, access(TWO), secretOf(BEN));
    assert.deepEqual(await register(ANN), TAKEN);
    const code = createHash('sha256').update(secretOf(ANN)).digest('hex');
    assert.equal(tool('give', `${ANN}@${WORLD}`, code).status, 0);
    assert.deepEqual(await s.put(ANN), CONNECT);
    assert.deepEqual(await register(ANN, access(TWO), secretOf(BEN)), TAKEN);
    assert.equal((await register(ANN)).status, 204);
    assert.equal((await s.put(ANN)).status, 200);
  });

  it('leaves neither the account nor what belongs together in the database, nor in the log', async (t) => {
    const logged = [t.mock.method(console, 'log', () => {}), t.mock.method(console, 'error', () => {})];
    await register(ANN);
    await register(BEN);
    status = 500;
    await register(CID);
    await s.close();
    const file = readFileSync(dbPath);
    for (const text of [ONE, 'discord-name', 'access-', identOf(ANN)]) assert.ok(!file.includes(text), text);
    s = await open();
    const { DatabaseSync } = await import('node:sqlite');
    const db = new DatabaseSync(dbPath, { readOnly: true });
    const codes = db.prepare('select code from profiles').all();
    db.close();
    assert.equal(new Set(codes.map((row) => row.code)).size, 2);
    // The same after a restart.
    status = 200;
    assert.ok((await register(ANN, access(ONE), secretOf(DEE))).status === 204);
    for (const log of logged) assert.equal(log.mock.callCount(), 0);
  });

  it('can be switched off, and on again', async () => {
    await s.close();
    s = await open({ requireDiscord: false });
    assert.equal((await s.put(ANN)).status, 200);
    assert.equal((await register(BEN)).status, 204);
    await s.close();
    s = await open();
    assert.deepEqual(await s.put(ANN), CONNECT);
    assert.equal((await register(ANN)).status, 204);
    assert.equal((await s.put(BEN)).status, 200);
  });

  const TOO_MANY = { status: 403, body: { error: 'too many characters, try again in an hour' } };
  const real = (address: string) => register(ANN, access(ONE), secretOf(ANN), address);
  const junk = (address: string) => register(ANN, 'made-up-access', secretOf(ANN), address);

  it('asks Discord only so often for one address', async () => {
    await s.close();
    s = await open({ signInsPerHour: 2 });
    assert.equal((await real('192.0.2.1')).status, 204);
    assert.equal((await real('192.0.2.1')).status, 204);
    assert.deepEqual(await real('192.0.2.1'), TOO_MANY);
    assert.equal((await real('192.0.2.2')).status, 204);
    assert.equal(asked.length, 3);
  });

  it('lets one address, and all together, have only so many that Discord refuses', async () => {
    await s.close();
    s = await open({ refusedSignInsPerHour: 2, maxRefusedSignInsPerHour: 3 });
    // What Discord confirms does not count.
    for (let i = 0; i < 4; i++) assert.equal((await real('192.0.2.1')).status, 204);
    for (let i = 0; i < 2; i++) assert.equal((await junk('192.0.2.1')).body.reason, 'discord');
    assert.deepEqual(await junk('192.0.2.1'), TOO_MANY);
    assert.deepEqual(await real('192.0.2.1'), TOO_MANY);
    assert.equal((await real('192.0.2.2')).status, 204);
    assert.equal((await junk('192.0.2.2')).body.reason, 'discord');
    // Now nobody may ask any more, or Discord would shut this server out.
    assert.deepEqual(await real('192.0.2.3'), TOO_MANY);
    assert.equal(asked.length, 8);
  });

  it('counts as refused only what Discord counts', async () => {
    await s.close();
    s = await open({ refusedSignInsPerHour: 1 });
    status = 500;
    for (let i = 0; i < 3; i++) assert.deepEqual(await real('192.0.2.1'), DOWN);
    status = 429;
    assert.deepEqual(await real('192.0.2.1'), DOWN);
    status = 200;
    assert.deepEqual(await real('192.0.2.1'), TOO_MANY);
    // Nor one that Discord never got.
    await new Promise((resolve) => discord.close(resolve).closeAllConnections());
    for (let i = 0; i < 2; i++) assert.deepEqual(await real('192.0.2.2'), DOWN);
  });

  it('lets one account have only so many characters', async () => {
    await s.close();
    s = await open({ charactersPerAccount: 2 });
    assert.equal((await register(ANN)).status, 204);
    assert.equal((await register(BEN)).status, 204);
    assert.deepEqual(await register(CID), { status: 403, body: { error: 'your Discord account already has 2 characters' } });
    assert.equal((await register(CID, access(TWO))).status, 204);
    // Those it has go on, also on a new PC.
    assert.equal((await register(ANN)).status, 204);
    const newPc = 'new-pc-'.padEnd(43, 'x');
    assert.equal((await register(BEN, access(ONE), newPc)).status, 204);
    // Nor by way of another account.
    assert.deepEqual(await register(CID, access(ONE)), { status: 403, body: { error: 'your Discord account already has 2 characters' } });
    assert.equal((await register(ANN, access(TWO))).status, 204);
    assert.deepEqual(await register(ANN, access(TWO)), { status: 204, body: undefined });
    assert.deepEqual(await register(BEN, access(TWO), newPc), {
      status: 403,
      body: { error: 'your Discord account already has 2 characters' },
    });
    await s.remove(ANN);
    assert.equal((await register(BEN, access(TWO), newPc)).status, 204);
    assert.equal((await register(DEE)).status, 204);
  });

  it('lets no more through when they come at once', async () => {
    await s.close();
    s = await open({ charactersPerAccount: 2 });
    const all = await Promise.all([ANN, BEN, CID, DEE].map((who) => register(who)));
    assert.deepEqual(all.map((reply) => reply.status).sort(), [204, 204, 403, 403]);
  });

  it('counts those that Discord has not answered yet as refused', async () => {
    await s.close();
    s = await open({ refusedSignInsPerHour: 2 });
    const all = await Promise.all([junk('192.0.2.1'), junk('192.0.2.1'), junk('192.0.2.1'), junk('192.0.2.2')]);
    assert.deepEqual(all.map((reply) => reply.body.reason ?? reply.body.error).sort(), [
      'discord',
      'discord',
      'discord',
      TOO_MANY.body.error,
    ]);
    assert.equal(asked.length, 3);
  });
});
