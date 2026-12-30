import assert from 'node:assert/strict';
import { afterEach, beforeEach, describe, it } from 'node:test';
import { ANN, BEN, CID, DEE, EVE, EVERYONE, identOf, PLAIN, startPlayers } from './helpers.ts';

describe('visibility', () => {
  let s: Awaited<ReturnType<typeof startPlayers>>;
  // Ann and Ben are friends, Cid is a stranger, Dee is blocked by Ann.
  beforeEach(async () => {
    s = await startPlayers();
    for (const who of [ANN, BEN, CID, DEE]) await s.put(who);
    await s.befriend(ANN, BEN);
    await s.block(ANN, DEE);
    for (const who of [ANN, BEN, CID, DEE]) await s.poll(who);
  });
  afterEach(() => s.close());

  it('keeps friends-only fields to friends and the owner', async () => {
    const restricted = {
      status: 'secret',
      bio: 'secret',
      tags: ['secret'],
      fc: { name: 'secret' },
      links: [{ kind: 'x', handle: 'secret' }],
    };
    const all = Object.keys(restricted);
    await s.put(ANN, { ...restricted, friendsOnly: [...all].reverse() });
    const open = { name: ANN, color: PLAIN.color, icon: 0 };

    assert.deepEqual(await s.see(ANN, ANN), { ...open, ...restricted, friendsOnly: all });
    assert.deepEqual(await s.see(BEN, ANN), { ...open, ...restricted });
    assert.deepEqual(await s.see(CID, ANN), open);
    assert.deepEqual(await s.see(EVE, ANN), open);
    assert.equal(await s.see(DEE, ANN), undefined);
    await s.put(ANN, { ...restricted, friendsOnly: ['bio', 'bio'] });
    const { bio, ...rest } = restricted;
    assert.deepEqual(await s.see(CID, ANN), { ...open, ...rest });
  });

  const page = { kind: 'other', handle: 'https://example.com/secret', name: 'secret' };

  it('keeps a connection for friends to friends and the owner', async () => {
    const mine = [
      { ...page, friendsOnly: true, noButton: true },
      { kind: 'twitch', handle: 'open', noButton: true },
      { kind: 'kofi', handle: 'too', friendsOnly: false, noButton: false },
    ];
    await s.put(ANN, { links: mine });
    const open = [
      { kind: 'twitch', handle: 'open', noButton: true },
      { kind: 'kofi', handle: 'too' },
    ];
    assert.deepEqual((await s.see(ANN, ANN)).links, [mine[0], ...open]);
    assert.deepEqual((await s.see(BEN, ANN)).links, [{ ...page, noButton: true }, ...open]);
    for (const viewer of [CID, EVE]) assert.deepEqual((await s.see(viewer, ANN)).links, open);
    // As if there was none.
    await s.put(ANN, { links: [mine[0]] });
    for (const viewer of [CID, EVE]) assert.ok(!('links' in (await s.see(viewer, ANN))));
    // For friends only altogether.
    await s.put(ANN, { links: mine, friendsOnly: ['links'] });
    for (const viewer of [CID, EVE]) assert.equal((await s.see(viewer, ANN)).links, undefined);
  });

  it('keeps a connection from those it is hidden from', async () => {
    const [ben, cid] = [identOf(BEN), identOf(CID)].sort();
    const mine = [
      { ...page, hiddenFrom: [cid, ben, ben], noButton: true },
      { kind: 'twitch', handle: 'friends', friendsOnly: true, hiddenFrom: [identOf(EVE)] },
      { kind: 'kofi', handle: 'open', hiddenFrom: [] },
    ];
    await s.put(ANN, { links: mine });
    const kofi = { kind: 'kofi', handle: 'open' };
    assert.deepEqual((await s.see(ANN, ANN)).links, [{ ...mine[0], hiddenFrom: [ben, cid] }, mine[1], kofi]);
    assert.deepEqual((await s.see(BEN, ANN)).links, [{ kind: 'twitch', handle: 'friends' }, kofi]);
    assert.deepEqual((await s.see(CID, ANN)).links, [kofi]);
    assert.deepEqual((await s.see(EVE, ANN)).links, [{ ...page, noButton: true }, kofi]);
    // Hiding it later is a new version, so that whoever has seen the name downloads the profile again.
    const { rev } = (await s.put(ANN, { links: [kofi] })).body;
    assert.ok((await s.put(ANN, { links: [{ ...kofi, hiddenFrom: [ben] }] })).body.rev > rev);
  });

  it('hides a profile for friends from everyone else, everywhere', async () => {
    await s.put(ANN, { bio: 'hi', audience: 'friends' });
    assert.deepEqual(await s.see(ANN, ANN), { name: ANN, ...PLAIN, bio: 'hi', audience: 'friends' });
    assert.deepEqual(await s.see(BEN, ANN), { name: ANN, ...PLAIN, bio: 'hi' });
    for (const viewer of [CID, DEE, EVE]) assert.equal(await s.see(viewer, ANN), undefined);
    for (const viewer of [ANN, BEN]) assert.equal(await s.lists(viewer, ANN), true);
    for (const viewer of [CID, DEE, EVE]) assert.equal(await s.lists(viewer, ANN), false);
    // Asking for the friendship still works for whoever knows the ident.
    assert.deepEqual((await s.ask(CID, ANN)).body, { state: 'pending' });
    assert.equal(await s.see(CID, ANN), undefined);
  });

  it('makes two players with a block between them invisible to each other', async () => {
    for (const [viewer, who] of [
      [ANN, DEE],
      [DEE, ANN],
    ]) {
      assert.equal(await s.see(viewer, who), undefined);
      assert.equal(await s.lists(viewer, who), false);
    }
    assert.ok(await s.see(CID, ANN));
    assert.equal(await s.lists(EVE, ANN), true);
    await s.unblock(ANN, DEE);
    assert.ok(await s.see(DEE, ANN));
    assert.equal(await s.lists(DEE, ANN), true);
  });

  it('wants the token of the ident a batch is for', async () => {
    const body = { ident: identOf(ANN), idents: [identOf(ANN)], prefixes: [] };
    assert.equal((await s.call('POST', '/v7/profiles', { body })).status, 401);
    assert.equal((await s.as(BEN, 'POST', '/v7/profiles', body)).status, 403);
  });
});

describe('who can look up a profile', () => {
  let s: Awaited<ReturnType<typeof startPlayers>>;
  const code = (who: string) => identOf(who).slice(0, 4);
  beforeEach(async () => {
    s = await startPlayers();
    for (const who of [ANN, BEN, CID]) await s.put(who);
    await s.befriend(ANN, BEN);
  });
  afterEach(() => s.close());

  it('friends anywhere, others only while both have each other around', async () => {
    const near = [ANN, CID, EVE].map(code);
    for (const viewer of [CID, EVE]) assert.equal(await s.see(viewer, ANN), undefined); // offline
    await s.poll(ANN, { prefixes: [] });
    for (const viewer of [CID, EVE]) assert.equal(await s.see(viewer, ANN), undefined); // online, without them around
    assert.ok(await s.see(BEN, ANN, []));
    await s.poll(ANN, { prefixes: near });
    for (const viewer of [CID, EVE]) {
      assert.ok(await s.see(viewer, ANN, [code(ANN)]));
      assert.equal(await s.see(viewer, ANN, [code(BEN)]), undefined); // they do not have her around
    }
    await s.poll(ANN, { prefixes: near, invisible: true });
    for (const viewer of [CID, EVE]) assert.equal(await s.see(viewer, ANN), undefined);
    assert.ok(await s.see(BEN, ANN, []));
  });

  it('nobody can tell a profile they may not see from none', async () => {
    await s.put(CID, { audience: 'friends' });
    await s.poll(CID);
    await s.block(ANN, DEE);
    await s.put(DEE);
    await s.poll(ANN);
    const answers = (who: string) =>
      Promise.all([
        s.as(DEE, 'DELETE', '/v7/profiles', { ident: identOf(who) }),
        s.as(DEE, 'DELETE', '/v7/presence', { ident: identOf(who) }),
        s.as(DEE, 'POST', '/v7/social', { ident: identOf(who) }),
        s.as(DEE, 'POST', '/v7/presence', { ident: identOf(who), prefixes: [] }),
        s.see(DEE, who),
        s.lists(DEE, who),
        s.ask(DEE, who),
        s.ask(DEE, who),
        s.unfriend(DEE, who),
        s.block(DEE, who),
        s.unblock(DEE, who),
      ]);
    const nobody = await answers('No One');
    for (const who of [ANN, BEN, CID]) assert.deepEqual(await answers(who), nobody, who); // blocks her, away, for friends only
    for (const who of [ANN, BEN, CID]) assert.ok(await s.see(who, who));
  });
});

describe('a player who stops sharing', () => {
  let s: Awaited<ReturnType<typeof startPlayers>>;
  // Ann and Ben are friends, Cid is a stranger who asked Ann, Dee is blocked by Ann.
  beforeEach(async () => {
    s = await startPlayers();
    for (const who of [ANN, BEN, CID, DEE]) await s.put(who, { bio: 'secret', fc: { name: 'secret' } });
    await s.befriend(ANN, BEN);
    await s.ask(CID, ANN);
    await s.block(ANN, DEE);
    for (const who of [ANN, BEN, CID, DEE]) await s.poll(who);
  });
  afterEach(() => s.close());

  const toldNotShared = async (viewer: string) =>
    (await s.as(viewer, 'POST', '/v7/profiles', { ident: identOf(viewer), idents: [identOf(ANN)], prefixes: EVERYONE })).body.profiles[0]
      ?.notShared;

  it('is seen by nobody, and keeps friends, requests and blocks', async () => {
    const before = await s.social(ANN);
    assert.deepEqual((await s.unshare(ANN)).body, { stored: true });

    assert.deepEqual(await s.see(BEN, ANN), {}); // a friend's plugin has the profile from before
    assert.equal(await toldNotShared(BEN), true);
    for (const viewer of [CID, DEE, EVE]) assert.equal(await s.see(viewer, ANN), undefined);
    for (const viewer of [BEN, CID, DEE, EVE]) assert.equal(await s.lists(viewer, ANN), false);
    assert.deepEqual((await s.poll(BEN)).body.friends, []);
    assert.deepEqual(await s.see(ANN, ANN), { name: '', ...PLAIN }); // nothing of it is left

    const idents = (people: { ident: string }[]) => people.map((person) => person.ident);
    const after = await s.social(ANN);
    assert.deepEqual([idents(after.friends), after.incoming, after.blocked], [idents(before.friends), before.incoming, before.blocked]);
    assert.deepEqual(idents((await s.social(BEN)).friends), [identOf(ANN)]);
    assert.deepEqual((await s.unshare(ANN)).body, { stored: true });
  });

  it('is not online, whatever the plugin says, but sees everyone', async () => {
    await s.unshare(ANN);
    assert.equal((await s.poll(BEN)).body.shared, true);
    const { body } = await s.poll(ANN, { invisible: false, job: 24, state: 'busy' });
    assert.equal(body.shared, false);
    assert.deepEqual(
      body.friends.map((friend: { ident: string }) => friend.ident),
      [identOf(BEN)],
    );
    assert.equal(await s.lists(ANN, CID), true);
    assert.equal(await s.lists(ANN, DEE), false); // still blocked
    for (const viewer of [BEN, CID, DEE, EVE]) assert.equal(await s.lists(viewer, ANN), false);
    assert.deepEqual((await s.poll(BEN)).body.friends, []);
  });

  it('comes back as before with the same profile, also an empty one', async () => {
    await s.unshare(ANN);
    await s.put(ANN, { bio: 'hi' });
    await s.poll(ANN);
    assert.equal((await s.see(BEN, ANN)).bio, 'hi');
    assert.equal(await toldNotShared(BEN), undefined);
    assert.equal(await s.lists(CID, ANN), true);
    assert.equal(await s.lists(DEE, ANN), false);

    await s.put(ANN, { name: '' });
    await s.unshare(ANN);
    await s.put(ANN, { name: '' });
    assert.deepEqual(await s.see(BEN, ANN), { name: '', ...PLAIN });
    await s.unshare(ANN);
    await s.put(ANN, { audience: 'friends' });
    assert.ok(await s.see(BEN, ANN));
    assert.equal(await s.see(CID, ANN), undefined);
  });

  // Their plugins fetch the list again only when it changes, and the profile only when its rev does.
  it('makes friends look again, both times, and nobody else', async () => {
    const numbers = () => Promise.all([BEN, CID, DEE].map(async (who) => (await s.poll(who)).body.social));
    for (const action of [() => s.unshare(ANN), () => s.put(ANN)]) {
      const [ben, ...others] = await numbers();
      const [{ rev }] = (await s.social(BEN)).friends;
      await action();
      const [benAfter, ...othersAfter] = await numbers();
      assert.notEqual(benAfter, ben);
      assert.deepEqual(othersAfter, others);
      assert.notEqual((await s.social(BEN)).friends[0].rev, rev);
    }
  });

  it('can still make friends and block', async () => {
    await s.unshare(ANN);
    assert.deepEqual((await s.ask(ANN, CID)).body, { state: 'friends' });
    assert.deepEqual(await s.see(CID, ANN), {});
    assert.equal((await s.block(ANN, CID)).status, 204);
    assert.equal(await s.see(CID, ANN), undefined);
  });

  it('can delete everything', async () => {
    await s.unshare(ANN);
    assert.equal((await s.remove(ANN)).status, 200);
    assert.equal((await s.as(ANN, 'POST', '/v7/social', { ident: identOf(ANN) })).status, 409);
    assert.deepEqual((await s.social(BEN)).friends, []);
  });

  it('does it only with an own profile, and the answer does not tell of others', async () => {
    const asDee = (who: string) => s.as(DEE, 'POST', '/v7/unshare', { ident: identOf(who) });
    const nobody = await asDee('No One');
    assert.deepEqual(nobody.body, { stored: false });
    assert.deepEqual(await asDee(ANN), nobody);
    assert.ok(await s.see(BEN, ANN));
    assert.equal(await s.lists(BEN, ANN), true);
  });
});
