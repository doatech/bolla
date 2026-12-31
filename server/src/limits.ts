import { isIPv4, isIPv6 } from 'node:net';

const HOUR_MS = 3_600_000;
export const DAY_MS = 86_400_000;

// The address the limits count against. One IPv6 machine usually gets a whole /64, so that is what counts.
export function clientKey(address: string | undefined) {
  if (typeof address !== 'string') return address;
  const ip = address.split('%')[0].toLowerCase();
  if (isIPv4(ip) || !isIPv6(ip)) return ip;
  const [head, tail] = ip.split('::');
  const groups = (part: string | undefined) =>
    (part ? part.split(':') : []).flatMap((g) => {
      if (!g.includes('.')) return [parseInt(g, 16)];
      const [a, b, c, d] = g.split('.').map(Number);
      return [(a << 8) | b, (c << 8) | d];
    });
  const left = groups(head);
  const right = groups(tail);
  const all = tail === undefined ? left : [...left, ...Array<number>(8 - left.length - right.length).fill(0), ...right];
  if (all.slice(0, 5).every((g) => g === 0) && all[5] === 0xffff) {
    return [all[6] >> 8, all[6] & 0xff, all[7] >> 8, all[7] & 0xff].join('.');
  }
  return `${all
    .slice(0, 4)
    .map((g) => g.toString(16))
    .join(':')}::/64`;
}

export type Limits = ReturnType<typeof createLimits>;

export function createLimits({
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
}: {
  now: () => number;
  requestsPerMinute: number;
  watchersPerHour: number;
  newProfilesPerDay: number;
  signInsPerHour: number;
  refusedSignInsPerHour: number;
  maxRefusedSignInsPerHour: number;
  streamsPerClient: number;
  downloadsPerClient: number;
  maxDownloads: number;
  bigBatchesPerClient: number;
  maxBigBatches: number;
}) {
  // Clears what was counted as soon as another minute, hour or day begins, also when the clock was set back.
  function clearedEvery(period: number, counted: Map<unknown, unknown>) {
    let current = Math.floor(now() / period);
    return () => {
      const latest = Math.floor(now() / period);
      if (latest !== current) counted.clear();
      current = latest;
    };
  }

  // An IPv6 /64 also counts against its /48: a routed /48, free from a tunnel broker, holds 65,536 of them.
  function budgetsOf(client: string | undefined, max: number) {
    const budgets: [client: string | undefined, max: number][] = [[client, max]];
    if (typeof client === 'string' && client.endsWith('::/64')) {
      budgets.push([`${client.split(':', 3).join(':')}::/48`, 5 * max]);
    }
    return budgets;
  }

  const hits = new Map<string | undefined, number>();
  const forgetHits = clearedEvery(60_000, hits);
  function overLimit(client: string | undefined, cost = 1) {
    forgetHits();
    const budgets = budgetsOf(client, requestsPerMinute);
    // What is refused does not count, or one /64 could use up what its whole /48 has.
    if (budgets.some(([key, limit]) => (hits.get(key) ?? 0) + cost > limit)) return true;
    for (const [key] of budgets) hits.set(key, (hits.get(key) ?? 0) + cost);
    return false;
  }

  // At most max different idents per client address in the current hour or UTC day. The same ones again are free, which is
  // what a plugin sends all the time.
  function identLimit(max: number, period: number) {
    const asked = new Map<string | undefined, Set<string>>(); // address -> idents
    const forget = clearedEvery(period, asked);
    function allows(client: string | undefined, ident: string) {
      forget();
      const budgets = budgetsOf(client, max).map(([key, limit]) => {
        const seen = asked.get(key) ?? new Set<string>();
        asked.set(key, seen);
        return [seen, limit] as const;
      });
      if (!budgets.every(([seen, limit]) => seen.has(ident) || seen.size < limit)) return false;
      for (const [seen] of budgets) seen.add(ident);
      return true;
    }
    return { allows, forget };
  }

  // Both answers below have to tell a caller that a character is someone else's, and so that it has a profile. Counted before
  // that is looked at, so that past the limit the answer says nothing any more.
  // watchers: also so that nobody can try out as whom they would get to see someone.
  const watchers = identLimit(watchersPerHour, HOUR_MS);
  // claims: also so that one address cannot fill the table.
  const claims = identLimit(newProfilesPerDay, DAY_MS);

  // Each one makes this server ask Discord, which shuts out an address that sends too many requests it has to refuse (401, 403 and 429). So
  // those have a limit for all together as well. An access that Discord doesn't know (401) has a small limit for each address, or a few
  // addresses could use up what is there for everyone. The others say nothing about who asked.
  const signIns = new Map<string | undefined, number>(); // address -> how many this hour
  const refusedSignIns = new Map<string | undefined, number>(); // address -> how many of them Discord refused, or has not answered yet
  const forgetSignIns = clearedEvery(HOUR_MS, signIns);
  const forgetRefusedSignIns = clearedEvery(HOUR_MS, refusedSignIns);
  // Returns what to call with the status of Discord's answer, 0 when there was none. Nothing when Discord may not be asked.
  function signIn(client: string | undefined) {
    forgetSignIns();
    forgetRefusedSignIns();
    const calls = budgetsOf(client, signInsPerHour);
    const unknown = budgetsOf(client, refusedSignInsPerHour);
    const refusals = [...unknown, ['all', maxRefusedSignInsPerHour] as const];
    const isOver = (counted: typeof signIns, budgets: typeof refusals) => budgets.some(([key, limit]) => (counted.get(key) ?? 0) >= limit);
    if (isOver(signIns, calls) || isOver(refusedSignIns, refusals)) return undefined;
    for (const [key] of calls) signIns.set(key, (signIns.get(key) ?? 0) + 1);
    for (const [key] of refusals) refusedSignIns.set(key, (refusedSignIns.get(key) ?? 0) + 1);
    const hour = Math.floor(now() / HOUR_MS);
    return (status: number) => {
      // In another hour it is no longer counted.
      if (Math.floor(now() / HOUR_MS) !== hour) return;
      const kept = status === 401 ? refusals : status === 403 || status === 429 ? [refusals.at(-1)!] : [];
      for (const [key] of refusals) {
        const counted = refusedSignIns.get(key);
        if (counted && !kept.some(([k]) => k === key)) refusedSignIns.set(key, counted - 1);
      }
    };
  }

  // At most max per client address at the same time, and total in all.
  function openLimit(max: number, total = Infinity) {
    let all = 0;
    const open = new Map<string | undefined, number>(); // address -> how many
    return {
      enter(client: string | undefined) {
        const budgets = budgetsOf(client, max);
        if (all >= total || budgets.some(([key, limit]) => (open.get(key) ?? 0) >= limit)) return false;
        all++;
        for (const [key] of budgets) open.set(key, (open.get(key) ?? 0) + 1);
        return true;
      },
      // Once for every time enter said yes.
      leave(client: string | undefined) {
        all--;
        for (const [key] of budgetsOf(client, max)) {
          const left = open.get(key)! - 1;
          if (left > 0) open.set(key, left);
          else open.delete(key);
        }
      },
    };
  }

  const streams = openLimit(streamsPerClient);
  const downloads = openLimit(downloadsPerClient, maxDownloads);
  const bigBatches = openLimit(bigBatchesPerClient, maxBigBatches);

  function forget() {
    forgetHits();
    watchers.forget();
    claims.forget();
    forgetSignIns();
    forgetRefusedSignIns();
  }

  return { overLimit, watchers, claims, signIn, streams, downloads, bigBatches, forget };
}
