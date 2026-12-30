import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { createHash } from 'node:crypto';
import { once } from 'node:events';
import type { AddressInfo } from 'node:net';
import { fileURLToPath } from 'node:url';
import { createServer, type Options } from '../server.ts';

// biome-ignore lint/suspicious/noExplicitAny: whatever the server answered, for the tests to look into
export type Reply = { status: number; body: any };
export type Ident = { ident: string };

export const serverFile = fileURLToPath(new URL('../server.ts', import.meta.url));

export const ALICE = 'a'.repeat(32);
export const BOB = 'b'.repeat(32);
export const CAROL = 'a1'.padEnd(32, '0');
// Looks on without sharing; everyone who heartbeats has this one around.
export const WATCHER = 'd'.repeat(32);
export const CAROL_SECRET = 'carol-secret-'.padEnd(43, 'x');
export const ALICE_SECRET = 'alice-secret-'.padEnd(43, 'x');
export const BOB_SECRET = 'bob-secret-'.padEnd(43, 'x');

export const DAY = 86_400_000;
export const ident = (n: number) => n.toString(16).padStart(32, '0');

// Without Discord and a message, unless a test is about that.
export async function start(options: Options) {
  const server = createServer({ requireDiscord: false, message: null, ...options });
  await new Promise<void>((resolve) => server.listen(0, '127.0.0.1', resolve));
  const base = `http://127.0.0.1:${(server.address() as AddressInfo).port}`;
  async function call(
    method: string,
    path: string,
    { secret, body, from }: { secret?: string; body?: unknown; from?: string } = {},
  ): Promise<Reply> {
    const headers: Record<string, string> = {};
    if (secret) headers.authorization = `Bearer ${secret}`;
    if (from) headers['x-forwarded-for'] = from;
    const response = await fetch(base + path, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) });
    const text = await response.text();
    return { status: response.status, body: text ? JSON.parse(text) : undefined };
  }
  return {
    server,
    port: (server.address() as AddressInfo).port,
    call,
    publish: (id: string, secret: string, from = '203.0.113.1') =>
      call('PUT', '/v7/profiles', { secret, body: { ident: id, name: 'x' }, from }),
    heartbeat: (id: string, secret: string, prefixes = ['dddd']) => call('POST', '/v7/presence', { secret, body: { ident: id, prefixes } }),
    look: (prefixes: unknown) => call('POST', '/v7/presence', { secret: BOB_SECRET, body: { ident: WATCHER, prefixes, watching: true } }),
    // The owner's own profile, undefined when there is none.
    own: async (id: string, secret: string) =>
      (await call('POST', '/v7/profiles', { secret, body: { ident: id, idents: [id], prefixes: [] } })).body.profiles[0],
    close: () => new Promise((resolve) => server.close(resolve)),
  };
}

// The way the service starts it.
export async function run(dbPath: string) {
  // It prints the port it was given, so it can't be left to the system.
  // Below 32768, where Linux starts to hand them out to the tests that run at the same time.
  const port = 20_000 + Math.floor(Math.random() * 12_000);
  const child = spawn(process.execPath, [serverFile], {
    env: { ...process.env, DB_PATH: dbPath, HOST: '127.0.0.1', PORT: String(port), NODE_NO_WARNINGS: '1', REQUIRE_DISCORD: '0' },
    stdio: ['ignore', 'pipe', 'inherit'],
  });
  await Promise.race([once(child.stdout, 'data'), once(child, 'exit').then(() => assert.fail('it did not start'))]);
  return { child, port };
}

export const WORLD = 21;
export const identOf = (who: string, world = WORLD) => createHash('sha256').update(`ident:${who}@${world}`).digest('hex').slice(0, 32);
export const secretOf = (who: string) => who.replace(' ', '-').padEnd(43, 'x');

// Players known by character name, each with an own token.
export async function startPlayers(options: Options = {}) {
  const s = await start({ requestsPerMinute: 1e6, newProfilesPerDay: 1e6, ...options });
  const as = (who: string, method: string, path: string, body?: unknown) => s.call(method, path, { secret: secretOf(who), body });
  const social = async (who: string) => (await as(who, 'POST', '/v7/social', { ident: identOf(who) })).body;
  const players = {
    ...s,
    as,
    social,
    put: (who: string, profile: object = {}) => as(who, 'PUT', '/v7/profiles', { ident: identOf(who), name: who, ...profile }),
    remove: (who: string) => as(who, 'DELETE', '/v7/profiles', { ident: identOf(who) }),
    unshare: (who: string) => as(who, 'POST', '/v7/unshare', { ident: identOf(who) }),
    ask: (who: string, other: string, extra: object = {}) =>
      as(who, 'PUT', '/v7/friends', { ident: identOf(who), other: identOf(other), name: who, world: WORLD, ...extra }),
    unfriend: (who: string, other: string) => as(who, 'DELETE', '/v7/friends', { ident: identOf(who), other: identOf(other) }),
    block: (who: string, other: string) => as(who, 'PUT', '/v7/blocks', { ident: identOf(who), other: identOf(other) }),
    unblock: (who: string, other: string) => as(who, 'DELETE', '/v7/blocks', { ident: identOf(who), other: identOf(other) }),
    befriend: async (a: string, b: string) => {
      await players.ask(a, b);
      assert.deepEqual((await players.ask(b, a)).body, { state: 'friends' });
    },
    poll: (who: string, extra: object = {}) => as(who, 'POST', '/v7/presence', { ident: identOf(who), prefixes: EVERYONE, ...extra }),
    watch: (who: string, prefixes: unknown) => as(who, 'POST', '/v7/presence', { ident: identOf(who), prefixes, watching: true }),
    // How one player's profile looks to another: undefined when left out.
    see: async (viewer: string, who: string, prefixes = EVERYONE) =>
      (await as(viewer, 'POST', '/v7/profiles', { ident: identOf(viewer), idents: [identOf(who)], prefixes })).body.profiles[0]?.profile,
    lists: async (viewer: string, who: string) => {
      const { body } = await (viewer === EVE ? players.watch(EVE, EVERYONE) : players.poll(viewer));
      return body.members.some((m: Ident) => m.ident === identOf(who));
    },
  };
  return players;
}

export const PLAIN = { status: '', bio: '', tags: [], color: 0x5865f2, icon: 0 };
export const AVATAR = `https://cdn.discordapp.com/avatars/${'1'.repeat(20)}/a_${'f'.repeat(32)}.png`;
export const GUILD_BANNER = `https://cdn.discordapp.com/guilds/${'1'.repeat(20)}/users/${'2'.repeat(20)}/banners/a_${'f'.repeat(32)}.png`;
export const [ANN, BEN, CID, DEE, EVE] = ['Ann A', 'Ben B', 'Cid C', 'Dee D', 'Eve E']; // Eve does not share
export const EVERYONE = [ANN, BEN, CID, DEE, EVE].map((who) => identOf(who).slice(0, 4)); // as prefixes
