import type { IncomingMessage } from 'node:http';
import type { DatabaseSync } from 'node:sqlite';
import { transaction, type Vault } from './database.ts';
import { DAY_MS, type Limits } from './limits.ts';
import { logError } from './log.ts';
import type { Presence } from './presence.ts';
import { type Askers, HttpError, MAX_BLOCKS, ownerHash, type Profile, parseProfile } from './validate.ts';

const MAX_FRIENDS = 300;
const MAX_INCOMING = 100;
// Registrations that wait for their turn to count an account's characters. In a full table each takes about 80 ms, and the plugin gives up
// on a call after 10 seconds.
const MAX_WAITING = 50;
// The rev of a profile that registering or the owner's give has made for a player, until they publish. It is hidden like one for friends only,
// and has none: whoever had the character before can still be online with it.
export const NEVER_PUBLISHED = 0;
// What hidden is for a player who has turned sharing off: what they wrote is gone, and nobody gets to see that they are there. Their
// friends, requests and blocks stay. 0 is a profile for everyone, 1 one for friends only.
export const NOT_SHARED = 2;
type Hidden = 0 | 1 | typeof NOT_SHARED;
// What is stored for each. A request from anyone else is kept as well and shows if that changes, as one from a blocked player does: its
// sender must not notice.
const ASKERS: Record<Askers, number> = { everyone: 0, near: 1, nobody: 2 };
const takes = (requests: number, near: 0 | 1) => requests === ASKERS.everyone || (requests === ASKERS.near && near === 1);

type StoredProfile = {
  owner_hash: string;
  rev: number;
  body: Uint8Array;
  last_seen: number;
  hidden: Hidden;
  social: number;
  code: string | null;
  returned: 0 | 1;
  requests: number;
};
type SeenProfile = { id: string; rev: number; hidden: Hidden; requests: number; body: Uint8Array | null; friend: 0 | 1 };
type Incoming = { id: string; person: Uint8Array; near: 0 | 1 };
type Other = { other: string };

export function createProfiles({
  db,
  vault,
  now,
  presence,
  limits: { watchers, claims },
  maxProfiles,
  charactersPerAccount,
  profileTtlDays,
  requireDiscord,
}: {
  db: DatabaseSync;
  vault: Vault;
  now: () => number;
  presence: Presence;
  limits: Pick<Limits, 'watchers' | 'claims'>;
  maxProfiles: number;
  charactersPerAccount: number;
  profileTtlDays: number;
  requireDiscord: boolean;
}) {
  const { idOf } = vault;
  const { presenceOf, isNear, playersNear, seenNearBy } = presence;
  const selectOwner = db.prepare('select owner_hash from profiles where id = ?');
  const selectProfile = db.prepare(
    'select owner_hash, rev, body, last_seen, hidden, social, code, returned, requests from profiles where id = ?',
  );
  const insertProfile = db.prepare(
    'insert into profiles (id, owner_hash, rev, social, last_seen, hidden, body, code) values (?, ?, ?, ?, ?, ?, ?, ?)',
  );
  const nextRev = db.prepare('update rev_counter set last = last + 1 returning last');
  // Never below the clock in ms: a restored backup or a wiped database must not hand out revs a running client
  // already holds for other content. One rev per ms on average would be needed to overtake it.
  db.prepare('update rev_counter set last = max(last, ?)').run(now());
  const updateProfile = db.prepare('update profiles set rev = ?, last_seen = ?, hidden = ?, body = ?, returned = 0 where id = ?');
  const touchProfile = db.prepare('update profiles set last_seen = ? where id = ?');
  const deleteProfile = db.prepare('delete from profiles where id = ?');
  const countProfiles = db.prepare('select count(*) as n from profiles');
  const deleteUnseen = db.prepare('delete from profiles where last_seen < ?');
  // returned: with a profile that this PC may not know about. The empty one left by unshare is none.
  const registerProfile = db.prepare(`
    update profiles set returned = case when owner_hash = $hash then returned else rev <> ${NEVER_PUBLISHED} and hidden <> ${NOT_SHARED} end,
      owner_hash = $hash, code = $code, last_seen = $now where id = $id`);
  const isBanned = db.prepare('select 1 from bans where id = ?');
  const bannedCodes = db.prepare('select id, code from bans where code is not null');
  const registered = db.prepare('select id, code from profiles where code is not null');

  // Null when it was changed on the disk and can't be decrypted any more: that must cost only itself, not everyone whose answer it is part of.
  // In the log once, not with every call.
  const damaged = new Set<string>();
  function readStored(sealed: Uint8Array, place: string) {
    try {
      return vault.open(sealed, place);
    } catch (error) {
      if (!damaged.has(place)) logError(`left out something stored that is damaged: ${(error as Error).message}`);
      damaged.add(place);
      return null;
    }
  }

  // Everything one player gets to know about another comes through here, always from the database: the owner tools change
  // it from another process. A block in either direction drops the row.
  const seenBy = (columns: string) =>
    db.prepare(`
    select p.id, p.rev, p.hidden, p.requests, ${columns},
      exists (select 1 from friends where id = $viewer and other = p.id)
        and exists (select 1 from friends where id = p.id and other = $viewer) as friend
    from profiles p
    where p.id in (select value from json_each($ids))
      and not exists (select 1 from blocks where id = $viewer and other = p.id)
      and not exists (select 1 from blocks where id = p.id and other = $viewer)`);
  const selectKnown = seenBy('null as body');
  const selectWithBody = seenBy('p.body');
  // Also has the profiles only their friends may see, and those not shared now; for what concerns the friendship itself.
  function known(viewer: string, idents: string[], select = selectKnown) {
    const byId = new Map(idents.map((ident) => [idOf(ident), ident]));
    const rows = select.all({ $viewer: idOf(viewer), $ids: JSON.stringify([...byId.keys()]) }) as SeenProfile[];
    return rows.map((row) => ({ ...row, ident: byId.get(row.id)! }));
  }
  const visible = (viewer: string, idents: string[], select?: typeof selectKnown) =>
    known(viewer, idents, select).filter((row) => row.ident === viewer || !row.hidden || (row.friend && row.hidden !== NOT_SHARED));

  // Only of friends and of those a presence call would list for the same viewer and nearby. Nothing tells the others apart:
  // no profile, one for friends only or not shared, a block, or just not here. Friends of someone who doesn't share are told so,
  // with an empty profile, because their plugins still have the one from before. Older plugins only understand the empty one.
  function readProfiles(viewer: string, idents: string[], nearby: Set<string>) {
    return known(viewer, idents, selectWithBody)
      .filter((row) => row.friend || row.ident === viewer || (!row.hidden && isNear(row.ident, viewer, nearby)))
      .map((row) => {
        if (row.hidden === NOT_SHARED && row.ident !== viewer) return { ident: row.ident, rev: row.rev, profile: {}, notShared: true };
        const body = readStored(row.body!, row.id);
        if (body === null) return null;
        const profile: Partial<Profile> = JSON.parse(body);
        if (row.ident !== viewer) {
          if (!row.friend) for (const field of profile.friendsOnly ?? []) delete profile[field];
          delete profile.friendsOnly;
          delete profile.audience;
          const links = (profile.links ?? [])
            .filter((link) => !(link.friendsOnly && !row.friend) && !link.hiddenFrom?.includes(viewer))
            .map(({ friendsOnly, hiddenFrom, ...link }) => link);
          // An empty list would tell that something is hidden: without a connection there is none at all.
          if (links.length > 0) profile.links = links;
          else delete profile.links;
        }
        return { ident: row.ident, rev: row.rev, profile };
      })
      .filter((entry) => entry !== null);
  }

  const outgoingOf = db.prepare('select other from friends where id = ?');
  // Those from nearby first: however many others there are, they are among the ones that show.
  const incomingOf = db.prepare('select id, person, near from friends where other = ? order by near desc, id');
  const hasAsked = db.prepare('select near from friends where id = ? and other = ?');
  const insertFriend = db.prepare('insert into friends (id, other, person, near) values (?, ?, ?, ?)');
  const forgetNear = db.prepare('update friends set near = 0 where id = ? and other = ?');
  const deleteFriend = db.prepare('delete from friends where (id = $a and other = $b) or (id = $b and other = $a)');
  const blockedBy = db.prepare('select other from blocks where id = ? order by other');
  const insertBlock = db.prepare('insert or ignore into blocks (id, other) values (?, ?)');
  const deleteBlock = db.prepare('delete from blocks where id = ? and other = ?');
  const setSocial = db.prepare('update profiles set social = ? where id = ?');
  const setRequests = db.prepare('update profiles set requests = ?, social = ? where id = ?');
  const setSocialOfFriends = db.prepare(`
    update profiles set social = $rev where id in
      (select other from friends where id = $id and exists (select 1 from friends theirs where theirs.id = friends.other and theirs.other = $id))`);

  const expire = () => deleteUnseen.run(now() - profileTtlDays * DAY_MS);
  expire();

  function membersOf(nearby: Set<string>, viewer: string) {
    const idents = playersNear(nearby, viewer);
    const revs = new Map(visible(viewer, idents).map((row) => [row.ident, row.rev]));
    return idents.filter((ident) => revs.has(ident)).map((ident) => ({ ident, rev: revs.get(ident) }));
  }

  function onlineFriendsOf(ident: string) {
    // Each looked up only once: a presence can run out between two looks.
    const shown = new Map<string, NonNullable<ReturnType<typeof presenceOf>>>();
    for (const row of outgoingOf.all(idOf(ident)) as Other[]) {
      const other = vault.identOf(row.other);
      const member = presenceOf(other);
      if (member) shown.set(other, member);
    }
    return visible(ident, [...shown.keys()])
      .filter((row) => row.friend)
      .map((row) => {
        const { job, state } = shown.get(row.ident)!;
        return { ident: row.ident, rev: row.rev, job, state };
      });
  }

  // Those of the viewers who may know of this player: what visible decides for one viewer and many players, for one player and many viewers.
  // A block and a friendship are the same from both sides, so known answers it from this one.
  function mayKnow(ident: string, viewers: string[]) {
    if (viewers.length === 0) return [];
    const rows = known(ident, [ident, ...viewers]);
    const hidden = rows.find((row) => row.ident === ident)?.hidden ?? 1;
    return hidden === NOT_SHARED ? [] : rows.filter((row) => row.ident !== ident && (!hidden || row.friend));
  }

  // The two below: everyone who finds this player in the answer to their next presence call, in members and in friends. Nobody else may be
  // nudged about them, or it would tell that a player is there who does not want to be seen. Who of them has a live connection must not
  // make a difference in here: the caller could tell from how long it takes.
  const nearAudience = (ident: string, only?: Iterable<string>) => mayKnow(ident, seenNearBy(ident, only)).map((row) => row.ident);

  function friendAudience(ident: string) {
    if (!presenceOf(ident)) return [];
    const asked = (outgoingOf.all(idOf(ident)) as Other[]).map((row) => vault.identOf(row.other));
    return mayKnow(ident, asked)
      .filter((row) => row.friend)
      .map((row) => row.ident);
  }

  // Undefined for someone else's as well.
  function ownedProfile(req: IncomingMessage, ident: string) {
    const hash = ownerHash(req);
    const row = selectProfile.get(idOf(ident)) as StoredProfile | undefined;
    return row?.owner_hash === hash ? row : undefined;
  }

  const taken = () => new HttpError(403, "this character's profile belongs to another install of the plugin", 'taken');
  function refuseForeign(ident: string) {
    if (selectProfile.get(idOf(ident))) throw taken();
  }

  const owns = (ident: string, hash: string) => selectOwner.get(idOf(ident))?.owner_hash === hash;

  // For calls made as a player: the caller must own the ident's profile, which also counts as seen.
  function actingAs(req: IncomingMessage, ident: string) {
    const profile = ownedProfile(req, ident);
    // The same for someone else's: whether there is one is not for the caller to know.
    if (!profile || profile.rev === NEVER_PUBLISHED) throw new HttpError(409, 'publish a profile first');
    // At most one write a day per sharer, which is all the expiry needs.
    if (now() - profile.last_seen > DAY_MS) touchProfile.run(now(), idOf(ident));
    return profile;
  }

  // For calls that only look. Someone who does not share may as well: nothing vouches for their ident, except that it is not
  // another player's.
  function lookingAs(req: IncomingMessage, client: string | undefined, ident: string) {
    if (ownedProfile(req, ident)) return;
    if (!watchers.allows(client, ident)) throw new HttpError(429, 'too many characters, try again in an hour');
    refuseForeign(ident);
  }

  // Returns the caller's number: another one if this changes which requests they get to see.
  function takeRequestsFrom(ident: string, { requests, social }: StoredProfile, askers: Askers): number {
    if (requests === ASKERS[askers]) return social;
    const { last } = nextRev.get()!;
    setRequests.run(ASKERS[askers], last, idOf(ident));
    return last as number;
  }

  // worlds: those the caller's game has. Nothing here knows them, so anyone can ask with a character of a world that doesn't exist. The plugin
  // doesn't show such a request, and it must not take the place of one that it does.
  function socialOf(ident: string, { social, requests }: StoredProfile, worlds: Set<number> | undefined) {
    const incoming = (incomingOf.all(idOf(ident)) as Incoming[]).map((row) => ({ ...row, ident: vault.identOf(row.id) }));
    const outgoing = (outgoingOf.all(idOf(ident)) as Other[]).map((row) => vault.identOf(row.other));
    const others = new Map(known(ident, [...new Set([...incoming.map((row) => row.ident), ...outgoing])]).map((row) => [row.ident, row]));
    // Without name and world when they are damaged. A friend stays in the list even so: to the plugin, whoever is missing from it is no friend
    // any more, and it would forget which circle they are in. It doesn't show someone without a name.
    const person = (row: (typeof incoming)[number]) => ({
      ident: row.ident,
      ...JSON.parse(readStored(row.person, row.id + idOf(ident)) ?? '{}'),
    });
    return {
      social,
      friends: incoming.filter((row) => others.get(row.ident)?.friend).map((row) => ({ ...person(row), rev: others.get(row.ident)!.rev })),
      incoming: incoming
        .values() // one by one, so that only as many are decrypted as it takes
        .filter((row) => others.get(row.ident)?.friend === 0 && takes(requests, row.near))
        .map(person)
        .filter(({ name }) => name !== undefined)
        .filter(({ world }) => !worlds || worlds.has(world))
        .take(MAX_INCOMING)
        .toArray(),
      // Also those that nobody will ever see, or the caller could tell them apart.
      outgoing: outgoing.filter((other) => !others.get(other)?.friend),
      blocked: (blockedBy.all(idOf(ident)) as Other[]).map((row) => vault.identOf(row.other)),
    };
  }

  // The answer is the same for someone without a profile, for one who blocked the caller and for one who doesn't take requests from them. The
  // request is kept in each case and shows up on the other side if that changes. isNews: there is something to see for the other side now.
  // Not for the caller to know. nearby: the prefixes around the caller.
  function befriend(ident: string, other: string, name: string, world: number, nearby: Set<string>) {
    const [me, them] = [idOf(ident), idOf(other)];
    const outgoing = outgoingOf.all(me);
    const isNew = !outgoing.some((row) => row.other === them);
    const isAnswer = hasAsked.get(them, me) !== undefined;
    const near = !isAnswer && isNear(other, ident, nearby) ? 1 : 0;
    if (isNew) {
      if (outgoing.length >= MAX_FRIENDS) throw new HttpError(403, `you can have at most ${MAX_FRIENDS} friends and open requests`);
      insertFriend.run(me, them, vault.seal(JSON.stringify({ name, world }), me + them), near);
      if (isAnswer) forgetNear.run(them, me);
    }
    const [seen] = known(ident, [other]);
    return {
      state: seen?.friend ? 'friends' : 'pending',
      isNews: isNew && seen !== undefined && (seen.friend === 1 || takes(seen.requests, near)),
    };
  }

  function block(ident: string, other: string) {
    const [me, them] = [idOf(ident), idOf(other)];
    const blocked = blockedBy.all(me);
    if (blocked.some((row) => row.other === them)) return;
    if (blocked.length >= MAX_BLOCKS) throw new HttpError(403, `you can block at most ${MAX_BLOCKS} players`);
    insertBlock.run(me, them);
    deleteFriend.run({ $a: me, $b: them });
  }

  // A request sent while blocking shows on the other side only now, so their number has to change. In every other case nothing
  // changes for them, and the number must not give the unblock away. The counter goes on in either case: the caller can work out by how
  // much, and that must not depend on whether the other side blocks them.
  function unblock(ident: string, other: string) {
    const [me, them] = [idOf(ident), idOf(other)];
    if (deleteBlock.run(me, them).changes === 0 || !outgoingOf.all(me).some((row) => row.other === them)) return;
    const { last } = nextRev.get()!;
    if (known(other, [ident]).length > 0) setSocial.run(last, them); // not if they block the caller as well
  }

  // Returns whether there was anything between them that the other side knew of: not when all there was is a request they don't take.
  function unfriend(ident: string, other: string): boolean {
    const [me, them] = [idOf(ident), idOf(other)];
    const mine = hasAsked.get(me, them) as Pick<Incoming, 'near'> | undefined;
    const theirs = hasAsked.get(them, me);
    const [seen] = known(ident, [other]);
    deleteFriend.run({ $a: me, $b: them });
    return theirs !== undefined || (mine !== undefined && seen !== undefined && takes(seen.requests, mine.near));
  }

  // Nothing tells which characters belong to a person, so this is asked for each one: of the banned ones, and to count an account's.
  const isOf = (account: string) => (profile: { id: string; code: string }) =>
    profile.code === vault.codeOf(account, vault.identOf(profile.id));

  // In a full table the count takes long enough to keep everyone waiting, so it stops in between.
  async function charactersOf(account: string) {
    const all = registered.all() as { id: string; code: string }[];
    let has = 0;
    for (let from = 0; from < all.length; from += 1000) {
      if (from > 0) await new Promise(setImmediate);
      has += all.slice(from, from + 1000).filter(isOf(account)).length;
    }
    return has;
  }

  // Those that need the count, one after the other: each count holds all rows for a moment, and has to see what the one before stored.
  let turn: Promise<unknown> = Promise.resolve();
  let waiting = 0;

  // From here on the character belongs to this Discord account, and is published by whoever makes this call. On a new PC that is someone with
  // another token, and the PC before is out. Returns whether there was one.
  async function register(req: IncomingMessage, client: string | undefined, ident: string, account: string): Promise<boolean> {
    const take = (has: number) => transaction(db, () => registerWith(has, req, client, ident, account));
    // One that the account has already needs no room.
    if ((selectProfile.get(idOf(ident)) as StoredProfile | undefined)?.code === vault.codeOf(account, ident)) return take(0);
    // With the reason for which the plugin tries again by itself, and goes on showing others meanwhile.
    if (waiting >= MAX_WAITING)
      throw new HttpError(503, 'too many registrations right now, will try again in about two minutes', 'discordDown');
    waiting++;
    const mine = turn.then(async () => take(await charactersOf(account)));
    turn = mine.catch(() => {});
    try {
      return await mine;
    } finally {
      waiting--;
    }
  }

  // has: how many characters the account has.
  function registerWith(has: number, req: IncomingMessage, client: string | undefined, ident: string, account: string): boolean {
    const [id, hash, code] = [idOf(ident), ownerHash(req), vault.codeOf(account, ident)];
    const existing = selectProfile.get(id) as StoredProfile | undefined;
    const isOwner = existing?.owner_hash === hash;
    if (!isOwner && !claims.allows(client, ident)) throw new HttpError(403, 'too many new profiles today, try again tomorrow');
    // The owner may change to another account.
    if (existing && !isOwner && existing.code !== code) throw taken();
    if (isBanned.get(id)) throw new HttpError(403, 'we removed it');
    const isBannedAccount = (bannedCodes.all() as { id: string; code: string }[]).some(isOf(account));
    if (isBannedAccount) throw new HttpError(403, 'your Discord account is banned');
    // One that comes to the account, new or from another account.
    if (existing?.code !== code && has >= charactersPerAccount)
      throw new HttpError(403, `your Discord account already has ${charactersPerAccount} characters`);
    if (existing) {
      registerProfile.run({ $hash: hash, $code: code, $now: now(), $id: id });
      return !isOwner;
    }
    refuseWhenFull();
    const { last } = nextRev.get()!;
    insertProfile.run(id, hash, NEVER_PUBLISHED, last, now(), 1, vault.seal(JSON.stringify(parseProfile({})), id), code);
    return false;
  }

  function refuseWhenFull() {
    if ((countProfiles.get()!.n as number) >= maxProfiles) throw new HttpError(507, 'the server is full');
  }

  // blocked counts only for a profile that is new here: the server deletes the blocks together with one that was not seen for a long
  // time, and those people must not be let in again. Otherwise the server's own list is the right one.
  // The first one after the character came from another PC is not stored: the caller gets the profile from there, and has to say
  // with isSeen that it did. Kept here, because the answer may get lost, or the game end.
  function store(
    req: IncomingMessage,
    client: string | undefined,
    ident: string,
    profile: Profile,
    blocked: string[],
    isSeen: boolean,
  ): { rev: number } | { returned: Profile } {
    const id = idOf(ident);
    const body = JSON.stringify(profile);
    const existing = ownedProfile(req, ident);
    // The same for someone else's: only whoever comes with a Discord account gets to know.
    if (requireDiscord && !existing?.code) throw new HttpError(403, 'connect Discord to share', 'discord');
    if (!existing && !claims.allows(client, ident)) throw new HttpError(403, 'too many new profiles today, try again tomorrow');
    if (!existing) refuseForeign(ident);
    if (isBanned.get(id)) throw new HttpError(403, 'we removed it');
    // A damaged one is replaced by what comes now.
    const stored = existing ? readStored(existing.body, id) : null;
    if (existing?.returned && !isSeen && stored !== null) return { returned: JSON.parse(stored) };
    // The plugin re-sends its profile on every start; keeping the rev spares every viewer a download.
    const isNew = !existing || existing.rev === NEVER_PUBLISHED;
    const wasShared = existing?.hidden !== NOT_SHARED;
    if (!isNew && !existing.returned && wasShared && stored === body) {
      if (now() - existing.last_seen > DAY_MS) touchProfile.run(now(), id);
      return { rev: existing.rev };
    }
    if (!existing) refuseWhenFull();
    const rev = nextRev.get()!.last as number;
    const hidden = profile.audience === 'friends' ? 1 : 0;
    if (existing) updateProfile.run(rev, now(), hidden, vault.seal(body, id), id);
    else insertProfile.run(id, ownerHash(req), rev, rev, now(), hidden, vault.seal(body, id), null);
    if (!wasShared) setSocialOfFriends.run({ $rev: rev, $id: id });
    if (isNew) {
      for (const other of blocked) {
        if (other === ident) continue;
        insertBlock.run(id, idOf(other));
        deleteFriend.run({ $a: id, $b: idOf(other) });
      }
    }
    return { rev };
  }

  // Returns whether anything is still stored for the caller. False for someone else's as well.
  // Friends fetch their list again because of it. Otherwise they would keep showing the profile: they hear of a new rev only from someone online.
  function unshare(req: IncomingMessage, ident: string): boolean {
    const id = idOf(ident);
    const existing = ownedProfile(req, ident);
    if (!existing) return false;
    // Nothing to come back to, and a first profile has to bring its blocks along.
    if (existing.rev === NEVER_PUBLISHED) {
      deleteProfile.run(id);
      return false;
    }
    if (existing.hidden === NOT_SHARED) return true;
    const rev = nextRev.get()!.last as number;
    updateProfile.run(rev, now(), NOT_SHARED, vault.seal(JSON.stringify(parseProfile({})), id), id);
    setSocialOfFriends.run({ $rev: rev, $id: id });
    return true;
  }

  const isShared = (profile: StoredProfile) => profile.hidden !== NOT_SHARED;

  const remove = (ident: string) => deleteProfile.run(idOf(ident));

  return {
    expire,
    readProfiles,
    membersOf,
    onlineFriendsOf,
    nearAudience,
    friendAudience,
    owns,
    ownedProfile,
    actingAs,
    lookingAs,
    takeRequestsFrom,
    socialOf,
    befriend,
    unfriend,
    block,
    unblock,
    register,
    store,
    unshare,
    isShared,
    remove,
  };
}
