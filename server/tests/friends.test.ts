import assert from 'node:assert/strict';
import { request } from 'node:http';
import { afterEach, beforeEach, describe, it } from 'node:test';
import { ANN, BEN, CID, DEE, EVERYONE, ident, identOf, secretOf, startPlayers, WORLD } from './helpers.ts';

describe('friends and blocks', () => {
  let s: Awaited<ReturnType<typeof startPlayers>>;
  beforeEach(async () => {
    s = await startPlayers();
    for (const who of [ANN, BEN, CID]) await s.put(who);
  });
  afterEach(() => s.close());
  const person = (who: string) => ({ ident: identOf(who), name: who, world: WORLD });
  const lists = async (who: string) => {
    const { social, friends, ...rest } = await s.social(who);
    return { friends: friends.map(({ rev, ...friend }: { rev: number }) => friend), ...rest };
  };
  const NONE = { friends: [], incoming: [], outgoing: [], blocked: [] };
  // Runs an action and says whose social number it changed.
  async function bumps(action: () => Promise<unknown>) {
    const numbers = () => Promise.all([ANN, BEN, CID].map(async (who) => (await s.social(who)).social));
    const before = await numbers();
    await action();
    const after = await numbers();
    return [ANN, BEN, CID].filter((_, i) => before[i] !== after[i]);
  }

  it('goes from request to friendship to nothing', async () => {
    assert.deepEqual(await bumps(async () => assert.deepEqual((await s.ask(ANN, BEN)).body, { state: 'pending' })), [ANN, BEN]);
    assert.deepEqual(await lists(ANN), { ...NONE, outgoing: [identOf(BEN)] });
    assert.deepEqual(await lists(BEN), { ...NONE, incoming: [person(ANN)] });
    assert.deepEqual(await bumps(async () => assert.deepEqual((await s.ask(ANN, BEN)).body, { state: 'pending' })), []);

    assert.deepEqual(await bumps(async () => assert.deepEqual((await s.ask(BEN, ANN)).body, { state: 'friends' })), [ANN, BEN]);
    assert.deepEqual(await lists(ANN), { ...NONE, friends: [person(BEN)] });
    assert.deepEqual(await lists(BEN), { ...NONE, friends: [person(ANN)] });
    assert.deepEqual((await s.ask(ANN, BEN)).body, { state: 'friends' });
    const { rev } = (await s.put(ANN, { bio: 'new' })).body;
    assert.equal((await s.social(BEN)).friends[0].rev, rev);

    assert.deepEqual(await bumps(async () => assert.equal((await s.unfriend(BEN, ANN)).status, 204)), [ANN, BEN]);
    for (const who of [ANN, BEN]) assert.deepEqual(await lists(who), NONE);
    assert.deepEqual(await bumps(async () => assert.equal((await s.unfriend(BEN, ANN)).status, 204)), []);
  });

  it('lets a request be cancelled and declined', async () => {
    for (const who of [ANN, BEN]) {
      await s.ask(ANN, BEN);
      await s.unfriend(who, who === ANN ? BEN : ANN);
      for (const each of [ANN, BEN]) assert.deepEqual(await lists(each), NONE);
    }
  });

  it('takes only the name and world the ident is made of', async () => {
    const ids = { ident: identOf(ANN), other: identOf(BEN) };
    const long = 'x'.repeat(33);
    for (const body of [
      {},
      { name: BEN, world: WORLD },
      { name: ANN, world: 22 },
      { name: ANN, world: '21' },
      { name: [ANN], world: WORLD },
      { name: long, world: WORLD },
    ]) {
      assert.equal((await s.as(ANN, 'PUT', '/v7/friends', { ...ids, ...body })).status, 400, JSON.stringify(body));
    }
    // Hashes like the replacement character, but would make .NET refuse the other side's whole list.
    const broken = identOf('x\ud800');
    await s.as(ANN, 'PUT', '/v7/profiles', { ident: broken });
    assert.equal(
      (await s.as(ANN, 'PUT', '/v7/friends', { ident: broken, other: identOf(BEN), name: 'x\ud800', world: WORLD })).status,
      400,
    );
    assert.deepEqual(await lists(BEN), NONE);
  });

  it('takes only a name that a character can have', async () => {
    const ask = async (name: string) => {
      await s.as(ANN, 'PUT', '/v7/profiles', { ident: identOf(name) });
      return s.as(ANN, 'PUT', '/v7/friends', { ident: identOf(name), other: identOf(BEN), name, world: WORLD });
    };
    for (const name of [
      'x',
      'x1',
      'Ann',
      'Ann  A',
      'Ann B C',
      'Ann A1',
      'Änn A',
      'Ann\u00a0A',
      'Ann \u202eA',
      'Ann A!',
      `Ann ${'a'.repeat(28)}`,
    ]) {
      assert.deepEqual(await ask(name), { status: 400, body: { error: 'character name is not valid' } }, name);
    }
    assert.deepEqual(await lists(BEN), NONE);

    const names = ['A B', "J'ann O-Neil", 'St. Ann', `Ann ${'a'.repeat(27)}`];
    for (const name of names) assert.deepEqual(await ask(name), { status: 200, body: { state: 'pending' } }, name);
    assert.deepEqual((await lists(BEN)).incoming.map((p: { name: string }) => p.name).sort(), names.sort());
  });

  it('is for the owner of the ident only', async () => {
    for (const [method, path] of [
      ['POST', '/v7/social'],
      ['PUT', '/v7/friends'],
      ['DELETE', '/v7/friends'],
      ['PUT', '/v7/blocks'],
      ['DELETE', '/v7/blocks'],
    ]) {
      const as = (who: string) => ({ ident: identOf(who), other: identOf(CID), name: who, world: WORLD });
      const body = as(ANN);
      assert.equal((await s.call(method, path, { body })).status, 401);
      assert.equal((await s.as(BEN, method, path, body)).status, 409);
      assert.equal((await s.as(DEE, method, path, as(DEE))).status, 409); // no profile
    }
    assert.equal((await s.ask(ANN, ANN)).status, 400);
    assert.equal((await s.block(ANN, ANN)).status, 400);
    assert.equal((await s.as(ANN, 'PUT', '/v7/enemies', { ident: identOf(ANN), other: identOf(BEN) })).status, 404);
  });

  it('answers a request to a blocker as one to someone without a profile', async () => {
    // Ann blocks a stranger: nothing changes for him, and he cannot tell from any answer.
    assert.deepEqual(await bumps(() => s.block(ANN, BEN)), [ANN]);
    assert.deepEqual(await s.ask(BEN, 'No One'), { status: 200, body: { state: 'pending' } });
    assert.deepEqual(await s.ask(BEN, ANN), { status: 200, body: { state: 'pending' } });
    assert.deepEqual((await lists(BEN)).outgoing.sort(), [identOf(ANN), identOf('No One')].sort());
    assert.deepEqual(await lists(ANN), { ...NONE, blocked: [identOf(BEN)] });
    assert.deepEqual(await bumps(() => s.block(ANN, BEN)), []);
    assert.deepEqual(await bumps(() => s.unblock(ANN, BEN)), [ANN]);
    assert.deepEqual(await lists(ANN), { ...NONE, incoming: [person(BEN)] });
  });

  it('tells the other side of an unblock only when it changes their lists', async () => {
    // Ann asks Ben while she still blocks him: he sees it once she no longer does.
    await s.block(ANN, BEN);
    await s.ask(ANN, BEN);
    assert.deepEqual(await lists(BEN), NONE);
    assert.deepEqual(await bumps(() => s.unblock(ANN, BEN)), [ANN, BEN]);
    assert.deepEqual(await lists(BEN), { ...NONE, incoming: [person(ANN)] });
    assert.deepEqual(await bumps(() => s.unblock(ANN, BEN)), []); // no block, so nothing changes

    // The same when both had asked.
    await s.block(ANN, BEN);
    await s.ask(BEN, ANN);
    await s.ask(ANN, BEN);
    assert.deepEqual(await lists(BEN), { ...NONE, outgoing: [identOf(ANN)] });
    assert.deepEqual(await bumps(() => s.unblock(ANN, BEN)), [ANN, BEN]);
    assert.deepEqual(await lists(BEN), { ...NONE, friends: [person(ANN)] });

    // Ben blocks her too, so her request stays hidden, and the number must not give the unblock away.
    await s.block(ANN, BEN);
    await s.block(BEN, ANN);
    await s.ask(ANN, BEN);
    assert.deepEqual(await bumps(() => s.unblock(ANN, BEN)), [ANN]);
    assert.deepEqual(await bumps(() => s.unblock(BEN, ANN)), [BEN]);
    assert.deepEqual(await lists(BEN), { ...NONE, incoming: [person(ANN)] });
  });

  it('does not let a player notice an unblock when only they had asked', async () => {
    await s.block(ANN, BEN);
    await s.ask(BEN, ANN);
    const before = await s.social(BEN);
    await s.unblock(ANN, BEN);
    assert.deepEqual(await s.social(BEN), before);
  });

  it('lets a player work out nothing from the counter behind all numbers when they unblock', async () => {
    await s.block(ANN, BEN);
    const steps = async (other: string) => {
      await s.block(BEN, other);
      await s.ask(BEN, other);
      const { social } = await s.social(BEN);
      await s.unblock(BEN, other);
      return (await s.put(BEN, { bio: other })).body.rev - social;
    };
    const nobody = await steps('No One');
    for (const other of [ANN, CID]) assert.equal(await steps(other), nobody, other); // blocks him, and does not
  });

  it('shows a request once the other player shares, and keeps it while they do not', async () => {
    await s.ask(ANN, DEE);
    const waiting = await s.social(ANN);
    assert.deepEqual(waiting.outgoing, [identOf(DEE)]);
    await s.put(DEE);
    assert.deepEqual(await lists(DEE), { ...NONE, incoming: [person(ANN)] });
    await s.remove(DEE);
    assert.deepEqual(await s.social(ANN), waiting); // neither coming nor going shows
    await s.put(DEE);
    assert.deepEqual((await s.ask(DEE, ANN)).body, { state: 'friends' });
  });

  describe('from those a player takes them from', () => {
    const NEAR = { prefixes: EVERYONE };
    const shown = async (who: string) => (await lists(who)).incoming.map((p: { name: string }) => p.name).sort();

    it('shows the others only once that changes', async () => {
      for (const who of [ANN, BEN, CID]) await s.poll(who);
      await s.put(DEE);
      await s.ask(BEN, ANN, NEAR);
      await s.ask(CID, ANN, { prefixes: [] }); // from somewhere else
      await s.ask(DEE, ANN, NEAR); // says so, but Ann has nobody like that around her
      await s.poll(ANN, { prefixes: EVERYONE.filter((prefix) => prefix !== identOf(DEE).slice(0, 4)) });
      for (const [requests, expected] of [
        ['nobody', []],
        ['near', [BEN, DEE]],
        ['everyone', [BEN, CID, DEE]],
      ] as const) {
        const before = (await s.social(ANN)).social;
        const { social } = (await s.poll(ANN, { requests })).body;
        assert.notEqual(social, before, requests);
        assert.equal((await s.poll(ANN, { requests })).body.social, social);
        assert.deepEqual(await shown(ANN), expected, requests);
      }
      assert.deepEqual((await s.poll(ANN, { requests: 'friends' })).status, 400);
    });

    it('goes by who has whom around them when the request is sent', async () => {
      await s.poll(ANN, { requests: 'near' });
      await s.ask(BEN, ANN, { prefixes: [] });
      await s.ask(CID, ANN, NEAR);
      assert.deepEqual(await shown(ANN), [CID]);
      for (const extra of [NEAR, {}]) {
        await s.unfriend(BEN, ANN);
        await s.poll(BEN); // for a plugin that doesn't say, what it said then counts
        await s.ask(BEN, ANN, extra);
        assert.deepEqual(await shown(ANN), [BEN, CID]);
      }

      await s.unfriend(BEN, ANN);
      await s.poll(ANN, { requests: 'near', prefixes: [] });
      await s.poll(ANN, { requests: 'near', prefixes: [] }); // the one before still counts for a while
      await s.ask(BEN, ANN, NEAR);
      assert.deepEqual(await shown(ANN), [CID]);
      await s.unfriend(BEN, ANN);
      await s.poll(ANN, { requests: 'near', invisible: true });
      await s.ask(BEN, ANN, NEAR);
      assert.deepEqual(await shown(ANN), [CID]);
    });

    it('lets nobody notice', async () => {
      const without = [await s.ask(BEN, 'No One', NEAR), (await s.social(BEN)).outgoing.length, (await s.poll(BEN)).body.friends];
      await s.unfriend(BEN, 'No One');
      for (const requests of ['nobody', 'near', 'everyone']) {
        await s.poll(ANN, { requests });
        const before = await s.social(BEN);
        assert.deepEqual(
          [await s.ask(BEN, ANN, { prefixes: [] }), (await s.social(BEN)).outgoing.length, (await s.poll(BEN)).body.friends],
          without,
        );
        const waiting = await s.social(BEN);
        assert.notEqual(waiting.social, before.social);
        await s.poll(ANN, { requests: 'nobody' });
        await s.poll(ANN, { requests: 'everyone' });
        assert.deepEqual(await s.social(BEN), waiting);
        await s.unfriend(BEN, ANN);
      }
    });

    it('still makes friends when the player asks back, and keeps the ones there are', async () => {
      await s.befriend(ANN, CID);
      await s.poll(ANN, { requests: 'nobody' });
      await s.ask(BEN, ANN);
      assert.deepEqual(await shown(ANN), []);
      assert.deepEqual((await s.ask(ANN, BEN)).body, { state: 'friends' });
      assert.deepEqual((await lists(ANN)).friends.map((p: { name: string }) => p.name).sort(), [BEN, CID]);
      await s.unfriend(ANN, BEN);
      await s.ask(ANN, BEN);
      assert.deepEqual((await s.ask(BEN, ANN)).body, { state: 'friends' });
    });

    it('stays while they do not share', async () => {
      await s.poll(ANN, { requests: 'nobody' });
      await s.unshare(ANN);
      await s.ask(BEN, ANN);
      assert.deepEqual(await shown(ANN), []);
      await s.poll(ANN, { requests: 'everyone' });
      assert.deepEqual(await shown(ANN), [BEN]);
    });
  });

  it('does not let made-up characters push out real requests', async () => {
    const letters = (n: number) => String.fromCharCode(97 + Math.floor(n / 26), 97 + (n % 26));
    const crowd = async (count: number, last: string, world: number) => {
      for (let i = 0; i < count; i++) {
        const name = `F${letters(i)} ${last}`;
        await s.as(name, 'PUT', '/v7/profiles', { ident: identOf(name, world) });
        await s.ask(name, ANN, { ident: identOf(name, world), world });
      }
    };
    const incoming = async (worlds?: unknown) => (await s.as(ANN, 'POST', '/v7/social', { ident: identOf(ANN), worlds })).body.incoming;
    await crowd(150, 'Nowhere', 60_000);
    await s.ask(BEN, ANN);
    assert.deepEqual(await incoming([20, WORLD]), [person(BEN)]);
    assert.equal((await incoming()).length, 100);
    for (const wrong of ['21', [-1], ['21'], [65_536], Array(2001).fill(WORLD)])
      assert.equal((await s.as(ANN, 'POST', '/v7/social', { ident: identOf(ANN), worlds: wrong })).status, 400);

    // From worlds that there are, nobody can tell them apart, but someone nearby comes first.
    await crowd(150, 'Somewhere', WORLD);
    await s.poll(ANN);
    await s.ask(CID, ANN, { prefixes: EVERYONE });
    assert.deepEqual((await incoming([WORLD]))[0], person(CID));
  });

  it('ends friendship and requests with a block', async () => {
    await s.befriend(ANN, BEN);
    await s.ask(CID, ANN);
    assert.deepEqual(await bumps(() => s.block(ANN, BEN)), [ANN, BEN]);
    assert.deepEqual(await bumps(() => s.block(ANN, CID)), [ANN, CID]);
    for (const who of [BEN, CID]) assert.deepEqual(await lists(who), NONE);
    await s.unblock(ANN, BEN);
    assert.deepEqual(await lists(ANN), { ...NONE, blocked: [identOf(CID)] });
  });

  it('forgets a deleted account, but not the blocks others put on it', async () => {
    await s.befriend(ANN, BEN);
    await s.ask(ANN, CID);
    await s.block(BEN, CID);
    await s.block(ANN, DEE); // has no profile, which must not show either
    assert.deepEqual(await s.block(ANN, DEE), { status: 204, body: undefined });
    const social = await Promise.all([BEN, CID].map(s.social));
    assert.equal((await s.remove(ANN)).status, 200);
    assert.deepEqual(await lists(BEN), { ...NONE, blocked: [identOf(CID)] });
    assert.deepEqual(await lists(CID), NONE);
    assert.notEqual((await s.social(BEN)).social, social[0].social);
    assert.notEqual((await s.social(CID)).social, social[1].social);
    await s.put(ANN);
    assert.deepEqual(await lists(ANN), NONE);

    await s.remove(CID);
    await s.put(CID);
    await s.ask(CID, BEN);
    assert.deepEqual((await lists(BEN)).incoming, []);
  });

  it('takes the blocks sent with a profile only when the profile is new', async () => {
    await s.befriend(ANN, BEN);
    const blocked = [CID, DEE, ANN].map((who) => identOf(who)).sort(); // herself is left out
    assert.equal((await s.put(ANN, { blocked: [identOf(BEN)] })).status, 200);
    assert.equal((await s.put(ANN, { status: 'new', blocked })).status, 200);
    assert.deepEqual((await lists(ANN)).blocked, []);
    assert.equal((await lists(ANN)).friends.length, 1);

    await s.remove(ANN);
    await s.poll(CID);
    await s.ask(CID, ANN);
    assert.equal((await s.put(ANN, { blocked })).status, 200);
    const after = await lists(ANN);
    assert.deepEqual({ ...after, blocked: after.blocked.sort() }, { ...NONE, blocked: blocked.filter((other) => other !== identOf(ANN)) }); // they come in no order
    await s.poll(ANN);
    assert.equal(await s.lists(CID, ANN), false);
    assert.equal(await s.see(CID, ANN), undefined);
    assert.equal(await s.lists(BEN, ANN), true);
    assert.equal('blocked' in (await s.see(BEN, ANN)), false);
    await s.unblock(ANN, CID);
    await s.put(ANN, { status: 'newer', blocked });
    assert.deepEqual((await lists(ANN)).blocked, [identOf(DEE)]);
    assert.deepEqual((await lists(ANN)).incoming, []); // the request went with the block

    for (const wrong of ['x', [BEN], [1], Array.from({ length: 501 }, (_, i) => ident(i))])
      assert.equal((await s.put(ANN, { blocked: wrong })).status, 400);
  });

  it('checks ownership again after a slow body', async () => {
    let release!: () => void;
    const slow = new Promise<void>((resolve) => {
      release = resolve;
    });
    const req = request({
      host: '127.0.0.1',
      port: s.port,
      method: 'PUT',
      path: '/v7/friends',
      headers: { authorization: `Bearer ${secretOf(ANN)}` },
    });
    const status = new Promise((resolve, reject) => {
      req
        .on('response', (res) => {
          res.resume();
          resolve(res.statusCode);
        })
        .on('error', reject);
    });
    s.server.once('request', release);
    req.write('{');
    await slow;
    await s.remove(ANN);
    await s.as(CID, 'PUT', '/v7/profiles', { ident: identOf(ANN), name: 'taken' });
    req.end(`"ident":"${identOf(ANN)}","other":"${identOf(BEN)}","name":"${ANN}","world":${WORLD}}`);
    assert.equal(await status, 409);
    assert.deepEqual(await lists(BEN), NONE);
  });

  it('keeps to the limits', async () => {
    const crowd = Array.from({ length: 301 }, (_, i) => `Player ${'x'.repeat(i / 26)}${String.fromCharCode(97 + (i % 26))}`);
    for (const who of crowd) await s.put(who);
    for (const who of crowd.slice(0, 300)) assert.equal((await s.ask(ANN, who)).status, 200);
    const refused = await s.ask(ANN, crowd[300]);
    assert.deepEqual(refused, { status: 403, body: { error: 'you can have at most 300 friends and open requests' } });
    assert.equal((await s.ask(ANN, crowd[0])).status, 200); // already there
    await s.ask(crowd[300], ANN);
    assert.equal((await s.ask(ANN, crowd[300])).status, 403); // accepting counts too
    await s.unfriend(ANN, crowd[0]);
    assert.deepEqual((await s.ask(ANN, crowd[300])).body, { state: 'friends' });

    // The hundred-and-first is told nothing, and moves up when there is room.
    for (const who of crowd.slice(0, 101)) assert.deepEqual((await s.ask(who, BEN)).body, { state: 'pending' });
    const { incoming } = await lists(BEN);
    assert.equal(incoming.length, 100);
    await s.unfriend(BEN, incoming[0].name);
    assert.equal((await lists(BEN)).incoming.length, 100);
    await s.ask(BEN, crowd[101]);
    assert.deepEqual((await s.ask(crowd[101], BEN)).body, { state: 'friends' });

    const blockIdent = (i: number) => s.as(CID, 'PUT', '/v7/blocks', { ident: identOf(CID), other: ident(i) });
    for (let i = 0; i < 500; i++) assert.equal((await blockIdent(i)).status, 204);
    assert.equal((await blockIdent(500)).status, 403);
    assert.equal((await blockIdent(499)).status, 204);
  });
});
