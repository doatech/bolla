import { mkdirSync } from 'node:fs';
import { readFile, stat } from 'node:fs/promises';
import http, { type IncomingMessage, type ServerResponse } from 'node:http';
import type { Socket } from 'node:net';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { MESSAGE, type Message } from './message.ts';
import { keyPathFor, openDatabase, transaction } from './src/database.ts';
import { createDiscord } from './src/discord.ts';
import { clientKey, createLimits, type Limits } from './src/limits.ts';
import { createLive } from './src/live.ts';
import { logError } from './src/log.ts';
import { ownerTool } from './src/owner.ts';
import { createPresence, PRESENCE_TTL_MS } from './src/presence.ts';
import { createProfiles } from './src/profiles.ts';
import { createStats } from './src/stats.ts';
import {
  ACCESS,
  askersOf,
  bool,
  CHARACTER_NAME,
  HttpError,
  ID,
  identOf,
  int,
  match,
  object,
  ownerHash,
  type PresenceOptions,
  parseProfile,
  presenceOptions,
  requireBlocked,
  requireId,
  requireList,
  requirePrefixes,
  worldsOf,
} from './src/validate.ts';

// A profile at every limit is about 25 KB: most of it text that is all emoji (each one arrives as a 12-byte \u escape pair) and the addresses of
// its connections, the rest whom those are hidden from.
const MAX_BODY_BYTES = 49_152; // the longest profile with the longest list of blocks
const MAX_BATCH = 100;
// The plugin's zip, and a batch for a crowd.
const BIG_REPLY_BYTES = 65_536;

// Raise the version with every change to the schema, which is in src/database.ts: a database of any other version is emptied, not
// converted. The plugins register and publish again by themselves. Only a column that is 0 in all rows from before can do without (ADDED there).
// The deploy script on the box reads the next line: keep its form. It does not hold back a change that keeps the number but
// that the previous version can't read, and can't undo it either: tell the owner before releasing one (server/README.md, What the box relies on).
const SCHEMA_VERSION = 6;

// Set to never expire. The plugin has the same link, for when this server is down (Bolla/Ui/SettingsPane.cs).
const DISCORD_INVITE = 'https://discord.gg/q3MrMVny9Q';

type Reply = [status: number, body?: unknown, type?: string];

export type Options = {
  dbPath?: string;
  keyPath?: string | null;
  now?: () => number;
  requestsPerMinute?: number;
  maxProfiles?: number;
  newProfilesPerDay?: number;
  signInsPerHour?: number;
  refusedSignInsPerHour?: number;
  maxRefusedSignInsPerHour?: number;
  charactersPerAccount?: number;
  watchersPerHour?: number;
  streamsPerClient?: number;
  maxStreams?: number;
  nudgeGapMs?: number;
  nudgeSpreadMs?: number;
  downloadsPerClient?: number;
  maxDownloads?: number;
  bigBatchesPerClient?: number;
  maxBigBatches?: number;
  bigReplyMs?: number;
  requestMs?: number;
  maxBodies?: number;
  profileTtlDays?: number;
  pluginDir?: string;
  publicUrl?: string;
  requireDiscord?: boolean;
  discordUrl?: string;
  message?: Message | null;
  statsSocket?: string;
};

export function createServer({
  dbPath = ':memory:',
  keyPath = dbPath === ':memory:' ? null : keyPathFor(dbPath),
  now = Date.now,
  // Several players behind one address, each in a busy city with a poll every 3 seconds and a download for most of them.
  requestsPerMinute = 300,
  maxProfiles = 20_000,
  newProfilesPerDay = 20,
  // Registering a character asks Discord once. Discord allows 10,000 refused requests in 10 minutes, and those of two hours can all come right before and after the full hour.
  signInsPerHour = 40,
  refusedSignInsPerHour = 5,
  maxRefusedSignInsPerHour = 4500,
  // More than anyone has: the game allows 40 for each of its own accounts.
  charactersPerAccount = 100,
  watchersPerHour = 20,
  // Live connections: each costs about 13 KB of memory. Whoever gets none polls, as everyone did before there were any.
  streamsPerClient = 20,
  maxStreams = 5000,
  // In a crowd something happens all the time. The plugin polls as often by itself while new players keep loading in.
  nudgeGapMs = 3000,
  nudgeSpreadMs = 500,
  // Replies over BIG_REPLY_BYTES that are being read right now. The zip has about 3 MB and a batch at most about 0.6 MB, so all together stay
  // below the 512 MB the service may use. Apart from each other, so that downloads never keep players in a crowd from their profiles.
  downloadsPerClient = 10,
  maxDownloads = 60,
  bigBatchesPerClient = 20,
  maxBigBatches = 300,
  bigReplyMs = 120_000,
  // A request has to arrive in full within this time. The plugin gives up on a call after 10 seconds as well.
  requestMs = 10_000,
  // Bodies that are still arriving, each with up to about twice MAX_BODY_BYTES in memory.
  maxBodies = 1000,
  profileTtlDays = 60,
  pluginDir = fileURLToPath(new URL('../dist/', import.meta.url)),
  publicUrl = 'http://127.0.0.1:8787',
  requireDiscord = true,
  discordUrl = 'https://discord.com',
  message = MESSAGE,
  statsSocket,
}: Options = {}) {
  const { db, vault } = openDatabase(dbPath, keyPath, SCHEMA_VERSION);
  const limits = createLimits({
    now,
    requestsPerMinute,
    watchersPerHour,
    newProfilesPerDay,
    signInsPerHour,
    refusedSignInsPerHour,
    maxRefusedSignInsPerHour,
    streamsPerClient,
    downloadsPerClient,
    maxDownloads,
    bigBatchesPerClient,
    maxBigBatches,
  });
  const presence = createPresence(now);
  const profiles = createProfiles({ db, vault, now, presence, limits, maxProfiles, charactersPerAccount, profileTtlDays, requireDiscord });
  const discord = createDiscord(discordUrl);
  const live = createLive({ streams: limits.streams, maxStreams, nudgeGapMs, nudgeSpreadMs, owns: profiles.owns });

  // Everyone who sees this player online now.
  const audienceOf = (ident: string) => [...profiles.nearAudience(ident), ...profiles.friendAudience(ident)];

  // Goes offline for others. They see it at once instead of with their next poll.
  function leave(ident: string) {
    const audience = audienceOf(ident);
    presence.leave(ident);
    live.nudge(audience);
  }

  // The same for everyone, so it tells nothing about anyone. Missing in the JSON while there is none.
  const { expires, ...shown } = message ?? { expires: '' };
  const end = Date.parse(expires);
  const messageNow = () => (now() < end ? shown : undefined);

  function heartbeat(ident: string, { invisible, ...shown }: PresenceOptions, nearby: Set<string>) {
    if (invisible) return leave(ident);
    const before = presence.presenceOf(ident);
    const around = presence.aroundOf(ident);
    presence.enter(ident, shown, nearby);
    // Those who said before that this player is around them, and were not shown it, because it had not said so yet.
    live.nudge(
      profiles.nearAudience(
        ident,
        [...nearby].filter((prefix) => !around.has(prefix)),
      ),
    );
    if (!before || before.job !== shown.job || before.state !== shown.state) live.nudge(profiles.friendAudience(ident));
  }

  // Oldest first. A body is normally there within milliseconds, so when there are too many, the oldest is one that stopped coming.
  const arriving = new Set<IncomingMessage>();
  async function readJson(req: IncomingMessage): Promise<unknown> {
    if (arriving.size >= maxBodies) {
      const [oldest] = arriving;
      arriving.delete(oldest);
      oldest.socket.resetAndDestroy();
    }
    arriving.add(req);
    // Copied into one piece as it comes: a body can arrive in thousands of them, and each one kept would take far more memory than its bytes.
    let body = Buffer.allocUnsafe(1024);
    let size = 0;
    try {
      for await (const chunk of req as AsyncIterable<Buffer>) {
        if (size + chunk.length > MAX_BODY_BYTES) throw new HttpError(413, 'body too large');
        if (size + chunk.length > body.length) {
          const bigger = Buffer.allocUnsafe(Math.min(MAX_BODY_BYTES, Math.max(2 * body.length, size + chunk.length)));
          body.copy(bigger, 0, 0, size);
          body = bigger;
        }
        size += chunk.copy(body, size);
      }
    } finally {
      arriving.delete(req);
    }
    try {
      return JSON.parse(body.toString('utf8', 0, size));
    } catch {
      throw new HttpError(400, 'invalid JSON');
    }
  }

  async function pluginFile<T>(name: string, read: (path: string) => Promise<T>) {
    try {
      return await read(join(pluginDir, name));
    } catch (error) {
      if ((error as NodeJS.ErrnoException).code === 'ENOENT') throw new HttpError(404, 'no plugin release on this server');
      throw error;
    }
  }

  // One copy for everyone who downloads it. A new release replaces the files while the server runs.
  const kept = new Map<string, { stamp: string; bytes: Promise<Buffer> }>(); // path -> what was in it
  async function readOnce(path: string) {
    // Before reading, so that a file that changes meanwhile is read again the next time.
    const { ctimeMs, size } = await stat(path);
    const stamp = `${ctimeMs} ${size}`;
    let file = kept.get(path);
    if (file?.stamp !== stamp) {
      file = { stamp, bytes: readFile(path) };
      kept.set(path, file);
      file.bytes.catch(() => kept.delete(path));
    }
    return file.bytes;
  }

  // A hand-edited one may have gained a BOM, which JSON.parse refuses.
  const pluginManifest = async () => JSON.parse((await pluginFile('Bolla.json', (path) => readFile(path, 'utf8'))).replace(/^\uFEFF/, ''));

  // A Dalamud custom plugin repository with the one release in pluginDir.
  async function pluginRepo() {
    const manifest = await pluginManifest();
    const zip = await pluginFile('latest.zip', (path) => stat(path));
    const download = `${publicUrl.replace(/\/+$/, '')}/plugin/latest.zip`;
    return [
      {
        ...manifest,
        DownloadLinkInstall: download,
        DownloadLinkUpdate: download,
        DownloadLinkTesting: download,
        LastUpdate: Math.floor(zip.mtimeMs / 1000),
      },
    ];
  }

  // Each has the character it is for in its body, never in its address, because addresses end up in logs.
  type Call = { req: IncomingMessage; res: ServerResponse; client: string | undefined; ident: string; body: Record<string, unknown> };
  const calls: Record<string, (call: Call) => Reply | undefined | Promise<Reply>> = {
    async 'POST register'({ req, client, ident, body }) {
      const access = match(body.access, 'access', ACCESS);
      const notRefused = limits.signIn(client);
      if (!notRefused) throw new HttpError(403, 'too many characters, try again in an hour');
      const account = await discord.accountOf(access, notRefused);
      // If it was on another PC before, that one is out.
      if (await profiles.register(req, client, ident, account)) live.close(ident);
      return [204];
    },

    'POST profiles'({ req, client, ident, body }) {
      const idents = requireList(body.idents, 'idents', 1, MAX_BATCH, ID, '32 hex characters');
      const nearby = requirePrefixes(body.prefixes);
      // A batch can pull up to 100 profiles, so it costs more than one request; the first hit was charged on arrival.
      if (limits.overLimit(client, Math.floor(idents.length / 50))) throw new HttpError(429, 'too many requests');
      profiles.lookingAs(req, client, ident);
      return [200, { profiles: profiles.readProfiles(ident, idents, nearby) }];
    },

    'PUT profiles'({ req, client, ident, body }) {
      const profile = parseProfile(body);
      const blocked = requireBlocked(body);
      const before = profiles.ownedProfile(req, ident)?.rev;
      const audience = audienceOf(ident);
      const isSeen = bool(body.seen ?? false, 'seen');
      const reply = transaction(db, () => profiles.store(req, client, ident, profile, blocked, isSeen));
      // Also those who may not see it any more.
      if ('rev' in reply && reply.rev !== before) live.nudge([...audience, ...audienceOf(ident)]);
      return [200, reply];
    },

    'POST unshare'({ req, ident }) {
      // Nothing to do for someone else's, and the answer is the same as without one.
      if (!profiles.ownedProfile(req, ident)) return [200, { stored: false }];
      const audience = audienceOf(ident);
      const stored = transaction(db, () => profiles.unshare(req, ident));
      presence.leave(ident);
      live.close(ident);
      live.nudge(audience);
      return [200, { stored }];
    },

    'DELETE profiles'({ req, ident }) {
      // Someone else's stays, and the answer is the same as without one.
      const deleted = profiles.ownedProfile(req, ident) !== undefined;
      if (deleted) {
        const audience = audienceOf(ident);
        profiles.remove(ident);
        presence.leave(ident);
        live.close(ident);
        live.nudge(audience);
      }
      return [200, { deleted }];
    },

    'POST presence'({ req, client, ident, body }) {
      const nearby = requirePrefixes(body.prefixes);
      const reply = {};
      if (bool(body.watching ?? false, 'watching')) {
        profiles.lookingAs(req, client, ident);
      } else {
        const options = presenceOptions(body);
        const askers = askersOf(body);
        const profile = profiles.actingAs(req, ident);
        const social = profiles.takeRequestsFrom(ident, profile, askers);
        // Whatever the plugin says: someone who doesn't share is not online for anyone.
        const shared = profiles.isShared(profile);
        if (!shared) options.invisible = true;
        heartbeat(ident, options, nearby);
        live.answered(ident);
        // shared: the plugin sends again what got lost or came late.
        Object.assign(reply, { social, shared, friends: profiles.onlineFriendsOf(ident) });
      }
      return [200, { members: profiles.membersOf(nearby, ident), ttl: PRESENCE_TTL_MS / 1000, message: messageNow(), ...reply }];
    },

    'DELETE presence'({ req, ident }) {
      if (profiles.ownedProfile(req, ident)) leave(ident);
      return [204];
    },

    // Not over yet when this returns, but in the hands of live.
    'POST live'({ req, res, client, ident }) {
      profiles.actingAs(req, ident);
      live.open(ident, ownerHash(req), client, res);
      return undefined;
    },

    'POST social': ({ req, ident, body }) => [200, profiles.socialOf(ident, profiles.actingAs(req, ident), worldsOf(body))],

    'PUT friends'({ req, ident, body }) {
      const other = otherOf(ident, body);
      const name = match(body.name, 'character name', CHARACTER_NAME);
      const world = int(body.world, 'world', 65_535);
      if (world === 0 || identOf(name, world) !== ident) throw new HttpError(400, 'name and world must be those of your own character');
      // Plugins before 0.2.92 don't send them. For a player others can see, the server has them anyway.
      const nearby = body.prefixes === undefined ? presence.aroundOf(ident) : requirePrefixes(body.prefixes);
      const { state, isNews } = transaction(db, () => {
        profiles.actingAs(req, ident);
        return profiles.befriend(ident, other, name, world, nearby);
      });
      if (isNews) live.nudge([other]);
      return [200, { state }];
    },
    'DELETE friends': (call) => change(call, (ident, other, sawBefore) => profiles.unfriend(ident, other) && sawBefore),
    'PUT blocks': (call) =>
      change(call, (ident, other, sawBefore) => {
        profiles.block(ident, other);
        return audienceOf(ident).includes(other) !== sawBefore;
      }),
    'DELETE blocks': (call) =>
      change(call, (ident, other, sawBefore) => {
        profiles.unblock(ident, other);
        return audienceOf(ident).includes(other) !== sawBefore;
      }),
  };

  function otherOf(ident: string, body: Record<string, unknown>) {
    const other = requireId(body.other, 'the other ident');
    if (other === ident) throw new HttpError(400, 'that is your own character');
    return other;
  }

  // run returns whether the other side now sees something else.
  function change({ req, ident, body }: Call, run: (ident: string, other: string, sawBefore: boolean) => boolean): Reply {
    const other = otherOf(ident, body);
    const isNews = transaction(db, () => {
      profiles.actingAs(req, ident);
      return run(ident, other, audienceOf(ident).includes(other));
    });
    // As with every other way to disappear or to come back. A block without a nudge would be the one that gives itself away.
    if (isNews) live.nudge([other]);
    return [204];
  }

  async function route(req: IncomingMessage, res: ServerResponse, client: string | undefined): Promise<Reply | undefined> {
    // A target that is no URL (e.g. "//") parses to null and falls through to 404.
    const path = URL.parse(req.url!, 'http://localhost')?.pathname ?? '';
    const [version, resource, ...rest] = path.split('/').filter(Boolean);
    if (req.method === 'GET' && version === 'healthz' && !resource) return [200, { ok: true }];
    // Exactly as it was sent: written in another way, a file would get past Caddy, which serves the two big ones itself.
    const [target] = req.url!.split('?');
    if (req.method === 'GET') {
      if (target === '/plugin/repo.json') return [200, await pluginRepo()];
      if (target === '/plugin/icon.png') return [200, await pluginFile('icon.png', readOnce), 'image/png'];
      if (target === '/plugin/latest.zip') return [200, await pluginFile('latest.zip', readOnce), 'application/zip'];
    }
    // Also HEAD, which link checkers ask with. Node leaves the body out by itself.
    if ((req.method === 'GET' || req.method === 'HEAD') && target === '/privacy')
      return [200, await readOnce(fileURLToPath(new URL('privacy.html', import.meta.url))), 'text/html; charset=utf-8'];
    if ((req.method === 'GET' || req.method === 'HEAD') && target === '/discord') {
      res.setHeader('location', DISCORD_INVITE);
      return [302];
    }

    const name = `${req.method} ${resource}`;
    if (version !== 'v7' || rest.length > 0 || !Object.hasOwn(calls, name)) throw new HttpError(404, 'not found');
    ownerHash(req);
    // Who owns what is only looked at after the body has arrived: it may have changed while that was being sent.
    const body = object(await readJson(req), 'body');
    return calls[name]({ req, res, client, ident: requireId(body.ident, 'ident'), body });
  }

  // For a reply that is written but not ended: whoever reads it closes the connection when they have all of it. Until then it can take up
  // memory, and nothing else would tell for how long, because an ended one may still be waiting in the system's buffers, which count too.
  function holdUntilRead(socket: Socket, open: Limits['downloads'], client: string | undefined) {
    if (!open.enter(client)) throw new HttpError(429, 'too many downloads at once; try again in a moment');
    // Reset, not closed: that also drops what is still in the buffers.
    const late = setTimeout(() => socket.resetAndDestroy(), bigReplyMs);
    late.unref();
    socket.on('close', () => {
      clearTimeout(late);
      open.leave(client);
    });
  }

  const json = (value: unknown) => Buffer.from(JSON.stringify(value));

  // Node answers a request that takes longer with 408 and closes the connection. It looks for those only every so often.
  const patience = { requestTimeout: requestMs, headersTimeout: requestMs, connectionsCheckingInterval: requestMs / 4 };
  const server = http.createServer(patience, async (req, res) => {
    let status = 500;
    let body: Buffer | undefined = json({ error: 'internal error' });
    let type: string | undefined;
    let isBig = false;
    try {
      // Behind Caddy the socket is always 127.0.0.1; the last X-Forwarded-For entry is the one Caddy added.
      const forwarded = (req.headers['x-forwarded-for'] as string | undefined)?.split(',').pop()?.trim();
      const client = clientKey(forwarded || req.socket.remoteAddress);
      if (limits.overLimit(client)) throw new HttpError(429, 'too many requests');
      const reply = await route(req, res, client);
      if (!reply || req.socket.destroyed) return;
      const [, content] = reply;
      const bytes = content === undefined || Buffer.isBuffer(content) ? content : json(content);
      if (bytes && bytes.length > BIG_REPLY_BYTES) {
        holdUntilRead(req.socket, Buffer.isBuffer(content) ? limits.downloads : limits.bigBatches, client);
        isBig = true;
      }
      [status, , type] = reply;
      body = bytes;
    } catch (error) {
      // The client hung up mid-body: no one to answer. req.errored is only set by such an abort, not by a normal end.
      if (req.errored && error === req.errored) return;
      if (error instanceof HttpError) {
        status = error.status;
        body = json({ error: error.message, reason: error.reason });
      } else {
        logError(error);
      }
    }
    const headers: http.OutgoingHttpHeaders = {
      'content-type': type ?? 'application/json',
      'cache-control': 'no-store',
      'x-content-type-options': 'nosniff',
    };
    // A rejected request may still have unread body bytes on the socket.
    if (status >= 400 || isBig) headers.connection = 'close';
    if (isBig) headers['content-length'] = body!.length;
    res.writeHead(status, headers);
    if (isBig) res.write(body!);
    else res.end(body);
  });

  // Above Caddy's 2-minute idle time for upstream connections: if Node closed first, a POST Caddy sent on the closing
  // connection would fail with 502, since the proxy does not retry non-idempotent requests.
  server.keepAliveTimeout = 130_000;

  const stats = createStats({
    db,
    now,
    presence,
    version: async () => {
      try {
        return (await pluginManifest()).AssemblyVersion;
      } catch {
        return ''; // none here, or just being replaced
      }
    },
  });
  // Only once it has the port, so that a second one started by mistake doesn't take the socket from the one that runs.
  if (statsSocket) server.on('listening', () => stats.open(statsSocket));

  // It would wait for the live connections to end by themselves.
  const close = server.close.bind(server);
  server.close = (done) => {
    live.closeAll();
    stats.close();
    return close(done);
  };

  // Often, because the plugin's privacy page says that what was around a player is gone 40 seconds after they last said it.
  const sweep = setInterval(() => {
    presence.sweep();
    limits.forget();
  }, 10_000);
  sweep.unref();
  const expiry = setInterval(() => {
    try {
      profiles.expire();
    } catch (error) {
      // Another process may hold the database lock; the next hour does it.
      logError(`could not remove expired profiles: ${(error as Error).message}`);
    }
  }, 3_600_000);
  expiry.unref();
  server.on('close', () => {
    clearInterval(sweep);
    clearInterval(expiry);
    db.close();
  });
  return server;
}

const isMain = process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href;
const mainDbPath = process.env.DB_PATH ?? fileURLToPath(new URL('./data/profiles.db', import.meta.url));
const mainKeyPath = process.env.KEY_PATH ?? keyPathFor(mainDbPath);

const [command, target, code] = process.argv.slice(2);

if (isMain && process.argv.length > 2) {
  try {
    console.log(ownerTool(mainDbPath, mainKeyPath, SCHEMA_VERSION, command, target, code));
  } catch (error) {
    console.error((error as Error).message);
    process.exitCode = 1;
  }
} else if (isMain) {
  const host = process.env.HOST ?? '127.0.0.1';
  const port = Number(process.env.PORT ?? 8787);
  mkdirSync(dirname(mainDbPath), { recursive: true });
  const publicUrl = process.env.PUBLIC_URL || `http://${host}:${port}`;
  const limit = (name: string) => {
    const value = process.env[name];
    if (value === undefined) return undefined;
    if (!/^\d+$/.test(value)) throw new Error(`${name} must be a whole number`);
    return Number(value);
  };
  const server = createServer({
    dbPath: mainDbPath,
    keyPath: mainKeyPath,
    maxProfiles: limit('MAX_PROFILES'),
    newProfilesPerDay: limit('NEW_PROFILES_PER_DAY'),
    profileTtlDays: limit('PROFILE_TTL_DAYS'),
    pluginDir: process.env.PLUGIN_DIR,
    // Off when Discord is down for long: then characters can be shared without it.
    requireDiscord: process.env.REQUIRE_DISCORD !== '0',
    publicUrl,
    // Windows has no socket files.
    statsSocket: process.platform === 'win32' ? undefined : join(dirname(mainDbPath), 'stats.sock'),
  });
  server.listen(port, host, () =>
    console.log(`profile server listening on http://${host}:${port}, data in ${mainDbPath}, plugin links on ${publicUrl}`),
  );
  for (const signal of ['SIGINT', 'SIGTERM']) {
    process.on(signal, () => {
      server.close(() => process.exit(0));
      // It takes no new connections from here on, but would wait for one that never sent its request.
      setTimeout(() => server.closeAllConnections(), 3000).unref();
    });
  }
}
