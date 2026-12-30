import assert from 'node:assert/strict';
import { afterEach, beforeEach, describe, it } from 'node:test';
import { ANN, BEN, CID, EVE, EVERYONE, type Ident, identOf, type Reply, startPlayers } from './helpers.ts';

describe('presence', () => {
  let s: Awaited<ReturnType<typeof startPlayers>>;
  let clock = 0;
  let tick = 0; // how far the clock moves with every look at it
  beforeEach(async () => {
    s = await startPlayers({ now: () => (clock += tick) });
    for (const who of [ANN, BEN, CID]) await s.put(who);
    await s.befriend(ANN, BEN);
  });
  afterEach(() => s.close());
  const friendsOf = async (who: string) => (await s.poll(who)).body.friends;

  it('tells friends, and only them, the job and state', async () => {
    const reply = await s.poll(ANN, { job: 24, state: 'rp' });
    const rev = reply.body.members[0].rev;
    assert.deepEqual(reply.body, {
      members: [{ ident: identOf(ANN), rev }],
      ttl: 30,
      social: (await s.social(ANN)).social,
      shared: true,
      friends: [],
    });
    assert.deepEqual(await friendsOf(BEN), [{ ident: identOf(ANN), rev, job: 24, state: 'rp' }]);
    assert.deepEqual(await friendsOf(CID), []);
    await s.ask(CID, ANN);
    assert.deepEqual(await friendsOf(CID), []); // asking is not enough
    assert.deepEqual(
      (await friendsOf(ANN)).map((f: Ident) => f.ident),
      [identOf(BEN)],
    ); // nor is being asked
    const watching = (await s.watch(EVE, EVERYONE)).body;
    assert.deepEqual(Object.keys(watching), ['members', 'ttl']);
    assert.ok(watching.members.length > 0 && watching.members.every((m: Ident) => Object.keys(m).join() === 'ident,rev'));

    clock += 30_000;
    assert.deepEqual(await friendsOf(BEN), []);
    await s.poll(ANN);
    assert.deepEqual(await friendsOf(BEN), [{ ident: identOf(ANN), rev, job: 0, state: 'online' }]);
    for (const state of ['away', 'busy', 'party', 'camera']) {
      await s.poll(ANN, { state });
      assert.deepEqual(await friendsOf(BEN), [{ ident: identOf(ANN), rev, job: 0, state }]);
    }
  });

  it('answers when a friend goes offline at that very moment', async (t) => {
    const logged = t.mock.method(console, 'error', () => {});
    const statuses = [];
    for (let early = 0; early < 12; early++) {
      await s.poll(ANN);
      clock += 30_000 - early;
      tick = 1;
      statuses.push((await s.poll(BEN)).status);
      tick = 0;
    }
    assert.deepEqual(statuses, Array(12).fill(200));
    assert.equal(logged.mock.callCount(), 0);
  });

  it('lets a player be invisible', async () => {
    await s.poll(BEN);
    await s.poll(ANN);
    const invisible = (await s.poll(ANN, { invisible: true })).body;
    assert.deepEqual(
      invisible.friends.map((f: Ident) => f.ident),
      [identOf(BEN)],
    );
    assert.ok(invisible.social > 0 && invisible.members.every((m: Ident) => m.ident !== identOf(ANN)));
    assert.deepEqual(await friendsOf(BEN), []);
    assert.equal(await s.lists(EVE, ANN), false);

    await s.poll(ANN);
    assert.equal((await friendsOf(BEN)).length, 1);
    assert.equal((await s.as(ANN, 'DELETE', '/v7/presence', { ident: identOf(ANN) })).status, 204);
    assert.deepEqual(await friendsOf(BEN), []);
  });

  describe('who learns that someone is online', () => {
    const code = (who: string) => identOf(who).slice(0, 4);
    const crowd = Array.from({ length: 12 }, (_, i) => `Passer By${i}`);
    const sees = (reply: Reply, who: string) => reply.body.members.some((m: Ident) => m.ident === identOf(who));
    const around = (who: string, others: string[]) => s.poll(who, { prefixes: others.map(code) });

    it('only those both have around them', async () => {
      await around(ANN, [BEN, ...crowd]);
      assert.equal(sees(await around(BEN, [ANN, ...crowd]), ANN), true);
      assert.equal(sees(await around(BEN, crowd), ANN), false); // Ben does not have Ann around
      assert.equal(sees(await around(CID, [ANN, ...crowd]), ANN), false); // Ann does not have Cid around
      assert.equal(sees(await s.watch(EVE, [ANN, ...crowd].map(code)), ANN), false);
      await around(ANN, [BEN, EVE, ...crowd]);
      assert.equal(sees(await s.watch(EVE, [ANN, ...crowd].map(code)), ANN), true);
      assert.equal(sees(await around(ANN, []), ANN), true); // oneself, always
    });

    it('not a friend with a script when Ann is invisible', async () => {
      const reply = await around(ANN, crowd)
        .then(() => s.poll(ANN, { prefixes: crowd.map(code), invisible: true }))
        .then(() => around(BEN, [ANN]));
      assert.equal(sees(reply, ANN), false);
      assert.deepEqual(reply.body.friends, []);
    });

    it('not whoever claims to be someone who may be with Ann, without knowing who else is there', async () => {
      await around(ANN, [EVE, ...crowd]); // 13 around, so 3 of the other 12 are needed
      assert.equal(sees(await s.watch(EVE, [ANN].map(code)), ANN), false);
      assert.equal(sees(await s.watch(EVE, [ANN, EVE, crowd[0], crowd[1]].map(code)), ANN), false);
      assert.equal(sees(await s.watch(EVE, [ANN, ...crowd.slice(0, 3)].map(code)), ANN), true);
      // The documented limit: with fewer than five around her, that one name is enough.
      for (let i = 0; i < 2; i++) await around(ANN, [EVE, ...crowd.slice(0, 3)]);
      assert.equal(sees(await s.watch(EVE, [ANN].map(code)), ANN), true);
    });

    it('someone in a crowd whose game shows only a few of it', async () => {
      const many = Array.from({ length: 98 }, (_, i) => `Passer By${i}`);
      await around(ANN, [EVE, ...many]);
      assert.equal(sees(await s.watch(EVE, [ANN, ...many.slice(0, 8)].map(code)), ANN), true);
      assert.equal(sees(await s.watch(EVE, [ANN, ...many.slice(0, 7)].map(code)), ANN), false);
      // Not for a long list of guesses with as many right ones: there it takes the quarter of those around her.
      const guesses = (right: number) => {
        const list = new Set([ANN, ...many.slice(0, right)].map(code));
        const others = new Set(many.map(code));
        for (let i = 0; list.size < 256; i++) if (!others.has(code(`Guess ${i}`))) list.add(code(`Guess ${i}`));
        return [...list];
      };
      assert.equal(sees(await s.watch(EVE, guesses(8)), ANN), false);
      assert.equal(sees(await s.watch(EVE, guesses(23)), ANN), false);
      assert.equal(sees(await s.watch(EVE, guesses(24)), ANN), true);
    });

    it('someone the game left out once, but not for longer', async () => {
      await around(ANN, [BEN]);
      await around(ANN, []);
      assert.equal(sees(await around(BEN, [ANN]), ANN), true);
      await around(ANN, []);
      assert.equal(sees(await around(BEN, [ANN]), ANN), false);
      await around(ANN, [BEN]);
      clock += 30_000;
      await around(ANN, []);
      assert.equal(sees(await around(BEN, [ANN]), ANN), false); // what expired is forgotten
    });

    it('nobody by a list sent 30 seconds ago, however late the next one came', async () => {
      for (const gap of [10_000, 20_000, 29_000]) {
        await around(ANN, [CID]);
        clock += gap;
        await around(ANN, []);
        clock += 29_999 - gap;
        assert.ok(await s.see(CID, ANN));
        assert.equal(sees(await around(CID, [ANN]), ANN), true);
        clock += 1;
        assert.equal(await s.see(CID, ANN), undefined);
        assert.equal(sees(await around(CID, [ANN]), ANN), false);
        assert.equal(sees(await around(ANN, []), ANN), true); // still online herself
        clock += 60_000;
      }
    });
  });

  it('rejects malformed options and foreign tokens', async () => {
    for (const extra of [{ invisible: 'true' }, { job: 256 }, { state: 'gone' }]) {
      assert.equal((await s.poll(ANN, extra)).status, 400, JSON.stringify(extra));
    }
    const body = { ident: identOf(ANN), prefixes: [], invisible: true };
    assert.equal((await s.as(BEN, 'POST', '/v7/presence', body)).status, 409);
    assert.equal((await s.call('POST', '/v7/presence', { body })).status, 401);
    await s.remove(ANN);
    assert.equal((await s.poll(ANN, { invisible: true })).status, 409);
  });
});
