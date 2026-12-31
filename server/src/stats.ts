import { rmSync } from 'node:fs';
import http from 'node:http';
import { totalmem } from 'node:os';
import type { DatabaseSync } from 'node:sqlite';
import { setImmediate } from 'node:timers/promises';
import { DAY_MS } from './limits.ts';
import { errorCount, logError } from './log.ts';
import type { Presence } from './presence.ts';
import { NEVER_PUBLISHED, NOT_SHARED } from './profiles.ts';

// The counts read whole tables.
const COUNT_EVERY_MS = 60_000;
// In full tables, counting the friends takes seconds, and nobody else is served meanwhile. So it goes by the first two characters of other,
// which is encrypted and so spreads evenly, and lets others in between. By id it would take several times as long.
const SLICES = Array.from({ length: 256 }, (_, n) => n.toString(16).padStart(2, '0'));

// What the owner gets to see of how Bolla is used: totals, never anything about one player. It has a socket file of its own, which only the
// service's user and root can open. The port won't do: Caddy passes everything on to it, and all of that comes from 127.0.0.1.
export function createStats({
  db,
  now,
  presence,
  version,
}: {
  db: DatabaseSync;
  now: () => number;
  presence: Presence;
  version: () => Promise<string>;
}) {
  const countProfiles = db.prepare(`
    select count(*) filter (where hidden = 0) as everyone, count(*) filter (where hidden = 1) as friendsOnly,
      count(*) filter (where hidden = ${NOT_SHARED}) as notShared, count(*) filter (where last_seen >= ?) as thisWeek
    from profiles where rev <> ${NEVER_PUBLISHED}`);
  // Friends have a row on each side, an open request only on one.
  const countFriends = db.prepare(`
    select count(*) as sides, count(*) filter (where exists (select 1 from friends f where f.id = friends.other and f.other = friends.id)) as mutual
    from friends where other >= ? and other < ? || 'g'`);
  const countRest = db.prepare(`
    select (select count(*) from blocks) as blocks, (select count(*) from bans) as bans,
      (select page_count from pragma_page_count) * (select page_size from pragma_page_size) as databaseBytes`);

  async function count() {
    const { thisWeek, ...profiles } = countProfiles.get(now() - 7 * DAY_MS) as Record<string, number>;
    let friends = 0;
    let requests = 0;
    for (const slice of SLICES) {
      const { sides, mutual } = countFriends.get(slice, slice) as { sides: number; mutual: number };
      friends += mutual;
      requests += sides - mutual;
      await setImmediate();
    }
    // Rounded, because one side may have gone before its slice came.
    return { profiles, thisWeek, friendConnections: Math.round(friends / 2), requests, ...countRest.get() };
  }

  let counted: ReturnType<typeof count> | undefined;
  let countedAt = 0;
  async function read() {
    if (!counted || now() - countedAt >= COUNT_EVERY_MS) {
      // Kept at once, so that whoever asks meanwhile waits for the same count.
      counted = count();
      countedAt = now();
      counted.catch(() => {
        counted = undefined;
      });
    }
    return {
      ...(await counted),
      // Without those who appear offline: next to the others' number, theirs would show.
      online: presence.count(),
      version: await version(),
      uptimeSeconds: Math.floor(process.uptime()),
      memoryBytes: process.memoryUsage.rss(),
      // Of the systemd unit. Without a limit it is 0 or more than there is.
      memoryLimitBytes: Math.min(process.constrainedMemory() || Infinity, totalmem()),
      errors: errorCount(),
    };
  }

  const server = http.createServer(async (_req, res) => {
    try {
      const body = JSON.stringify(await read());
      res.writeHead(200, { 'content-type': 'application/json' }).end(body);
    } catch (error) {
      if (!server.listening) return; // stopped while it counted
      logError(error);
      res.writeHead(500).end();
    }
  });
  // Players must not notice when it can't start.
  const failed = (error: Error) => logError(`no stats: ${error.message}`);
  server.on('error', failed);

  return {
    open(path: string) {
      try {
        // Left behind when the service was killed.
        rmSync(path, { force: true });
        // Whatever the service's own umask is.
        const umask = process.umask(0o177);
        try {
          server.listen(path);
        } finally {
          process.umask(umask);
        }
      } catch (error) {
        failed(error as Error);
      }
    },
    close() {
      server.close();
      server.closeAllConnections();
    },
  };
}
