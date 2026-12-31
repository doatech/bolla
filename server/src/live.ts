import type { ServerResponse } from 'node:http';
import type { Limits } from './limits.ts';
import { logError } from './log.ts';
import { HttpError } from './validate.ts';

// Lets things that happen together, such as a group arriving, count as one.
const NUDGE_DELAY_MS = 50;
// Shorter than what the plugin waits before it takes a silent connection for dead (SilentFor in RelayClient.Live.cs).
const PING_MS = 20_000;

type Stream = { res: ServerResponse; hash: string; client: string | undefined; lastNudge: number; due?: NodeJS.Timeout };

export type Live = ReturnType<typeof createLive>;

// The connections that players who share keep open. The only thing ever said over one is "look again", without what or who: the plugin then
// sends a normal presence call, and that decides what the player gets to see. Losing one costs nothing but time, because the plugin polls anyway.
// Still, a nudge tells that something happened. So callers may only pass on those who get to see it in their next presence call.
// nudgeGapMs: between two nudges to one player. nudgeSpreadMs: by how much they are put off at random.
export function createLive({
  streams: allowed,
  maxStreams,
  nudgeGapMs,
  nudgeSpreadMs,
  owns,
}: {
  streams: Limits['streams'];
  maxStreams: number;
  nudgeGapMs: number;
  nudgeSpreadMs: number;
  owns: (ident: string, hash: string) => boolean;
}) {
  const streams = new Map<string, Stream>(); // ident -> its connection, only one each

  function close(ident: string) {
    const stream = streams.get(ident);
    if (!stream) return;
    clearTimeout(stream.due);
    streams.delete(ident);
    allowed.leave(stream.client);
    stream.res.end();
  }

  function open(ident: string, hash: string, client: string | undefined, res: ServerResponse) {
    // After a lost connection the old one can still look open from here.
    close(ident);
    if (streams.size >= maxStreams || !allowed.enter(client)) throw new HttpError(429, 'too many open connections');
    const stream: Stream = { res, hash, client, lastNudge: -Infinity };
    streams.set(ident, stream);
    res.on('close', () => {
      if (streams.get(ident) === stream) close(ident);
    });
    // A write to a connection that is already gone. 'close' follows.
    res.on('error', () => {});
    // connection: nothing else comes over it, and the server need not wait for it when it stops.
    res.writeHead(200, {
      'content-type': 'text/event-stream',
      'cache-control': 'no-store',
      'x-content-type-options': 'nosniff',
      connection: 'close',
    });
    write(stream, ': open\n\n');
  }

  function write({ res }: Stream, text: string) {
    // Whoever does not even take these few bytes is not reading.
    if (res.writableNeedDrain) res.destroy();
    else res.write(text);
  }

  // Not after the owner's tools have given the character to someone else, or deleted the profile: they run in another process.
  // False when it could not find out.
  function writeToOwner(ident: string, stream: Stream, text: string) {
    try {
      if (owns(ident, stream.hash)) write(stream, text);
      else close(ident);
      return true;
    } catch (error) {
      // Such as a database locked for too long. From a timer it would end the whole server, and the player's next poll makes up for it.
      logError(`could not write to a live connection: ${(error as Error).message}`);
      return false;
    }
  }

  function nudge(idents: Iterable<string>) {
    for (const ident of idents) {
      const stream = streams.get(ident);
      if (!stream || stream.due) continue;
      // Spread, so that a whole crowd does not come back in the same moment. Always by as much: if it went by how many are told, one of them
      // could work out from the delay who else is connected, invisible friends included.
      const wait = Math.max(NUDGE_DELAY_MS + Math.random() * nudgeSpreadMs, stream.lastNudge + nudgeGapMs - performance.now());
      stream.due = setTimeout(() => {
        stream.due = undefined;
        stream.lastNudge = performance.now();
        writeToOwner(ident, stream, 'data:\n\n');
      }, wait);
      stream.due.unref();
    }
  }

  // They have just been told everything there is.
  function answered(ident: string) {
    const stream = streams.get(ident);
    if (!stream) return;
    clearTimeout(stream.due);
    stream.due = undefined;
  }

  const ping = setInterval(() => {
    // A locked database makes each look wait for seconds, and everyone else with it. So one that fails is the last until the next time.
    let checking = true;
    for (const [ident, stream] of streams) {
      if (checking) checking = writeToOwner(ident, stream, ':\n\n');
      else write(stream, ':\n\n');
    }
  }, PING_MS);
  ping.unref();

  function closeAll() {
    clearInterval(ping);
    for (const ident of [...streams.keys()]) close(ident);
  }

  return { open, close, closeAll, nudge, answered };
}
