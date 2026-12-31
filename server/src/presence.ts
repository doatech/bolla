import type { PresenceOptions } from './validate.ts';

export const PRESENCE_TTL_MS = 30_000;
const MAX_MEMBERS = 2000;
// Of the others around a player in a crowd, how many are enough from a viewer whose game shows only a few characters. Fewer could be guessed.
const ENOUGH_SHARED = 8;

type Shown = Omit<PresenceOptions, 'invisible'>;
type Around = { prefixes: Set<string>; expires: number };
// around: the prefixes a player last said are around it, and the ones before if there are any. Each list has its own end, 30 seconds after it was sent.
type Member = Shown & { expires: number; around: Around[] };

export type Presence = ReturnType<typeof createPresence>;

export function createPresence(now: () => number) {
  // Presence lives in memory only: who is online right now, grouped by the first four characters of the ident.
  const online = new Map<string, Map<string, Member>>(); // prefix -> ident -> member
  const prefixOf = (ident: string) => ident.slice(0, 4);

  function leave(ident: string) {
    const group = online.get(prefixOf(ident));
    group?.delete(ident);
    if (group?.size === 0) online.delete(prefixOf(ident));
  }

  function enter(ident: string, shown: Shown, nearby: Set<string>) {
    const prefix = prefixOf(ident);
    const [before] = presenceOf(ident)?.around ?? [];
    const group = online.get(prefix) ?? new Map<string, Member>();
    online.set(prefix, group);
    const expires = now() + PRESENCE_TTL_MS;
    const latest = { prefixes: nearby, expires };
    group.set(ident, { ...shown, around: before ? [latest, before] : [latest], expires });
  }

  function presenceOf(ident: string) {
    const member = online.get(prefixOf(ident))?.get(ident);
    return member && member.expires > now() ? member : undefined;
  }

  function dropExpired(prefix: string) {
    const group = online.get(prefix);
    if (!group) return;
    const t = now();
    for (const [ident, member] of group) {
      if (member.expires <= t) group.delete(ident);
      else if (member.around[1]?.expires <= t) member.around.pop();
    }
    if (group.size === 0) online.delete(prefix);
  }

  // Whether the viewer may know that a member is online: only if the member has the viewer around it as well. Anyone can claim to be a
  // character the target may be with, so the viewer must also know some of the others around the target. A quarter,
  // because two players never have exactly the same ones loaded. In a crowd a quarter of the viewer's own is enough too, but not fewer than
  // ENOUGH_SHARED: whoever sends a long list of guesses has to get more of them right. One of the last two lists is enough: in a crowd the
  // game drops people now and then.
  function meets(member: Member, viewer: string, nearby: Set<string>) {
    const me = prefixOf(viewer);
    const enough = Math.max(ENOUGH_SHARED, Math.floor(nearby.size / 4));
    return member.around.some(({ prefixes: theirs, expires }) => {
      if (!theirs.has(me) || expires <= now()) return false;
      let shared = 0;
      for (const prefix of theirs) if (prefix !== me && nearby.has(prefix)) shared++;
      return shared >= Math.min(enough, Math.floor((theirs.size - 1) / 4));
    });
  }

  function isNear(ident: string, viewer: string, nearby: Set<string>) {
    const member = nearby.has(prefixOf(ident)) && presenceOf(ident);
    return member ? meets(member, viewer, nearby) : false;
  }

  // What a player said is around it, as far as it still counts.
  const aroundOf = (ident: string) =>
    new Set(presenceOf(ident)?.around.flatMap(({ prefixes, expires }) => (expires > now() ? [...prefixes] : [])));

  // The other way round: those who would get to see this member in their next call, going by the players they last said are around them.
  // Only: the prefixes to look among, instead of all those around the member.
  function seenNearBy(ident: string, only?: Iterable<string>) {
    const viewers: string[] = [];
    for (const prefix of only ?? aroundOf(ident)) {
      for (const [
        viewer,
        {
          around: [latest],
          expires,
        },
      ] of online.get(prefix) ?? []) {
        if (viewer !== ident && expires > now() && isNear(ident, viewer, latest.prefixes)) viewers.push(viewer);
      }
    }
    return viewers;
  }

  // Over the cap the order stays fixed (prefixes sorted, then arrival order), so the same idents are left out on every
  // poll instead of flickering; the client treats a missing ident as offline.
  function playersNear(nearby: Set<string>, viewer: string) {
    const idents = presenceOf(viewer) ? [viewer] : [];
    for (const prefix of nearby) {
      dropExpired(prefix);
      for (const [ident, member] of online.get(prefix) ?? []) {
        if (ident !== viewer && idents.length < MAX_MEMBERS && meets(member, viewer, nearby)) idents.push(ident);
      }
    }
    return idents;
  }

  function count() {
    let n = 0;
    for (const group of online.values()) for (const { expires } of group.values()) if (expires > now()) n++;
    return n;
  }

  const sweep = () => [...online.keys()].forEach(dropExpired);

  return { enter, leave, presenceOf, isNear, aroundOf, seenNearBy, playersNear, count, sweep };
}
