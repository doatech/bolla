import assert from 'node:assert/strict';
import { request, type Server } from 'node:http';
import type { AddressInfo } from 'node:net';
import { after, before, beforeEach, describe, it } from 'node:test';
import { createServer } from '../server.ts';
import {
  ALICE,
  ALICE_SECRET,
  ANN,
  AVATAR,
  BOB,
  BOB_SECRET,
  CAROL,
  CAROL_SECRET,
  EVE,
  GUILD_BANNER,
  type Ident,
  ident,
  identOf,
  PLAIN,
  type Reply,
  secretOf,
  startPlayers,
  WATCHER,
} from './helpers.ts';

describe('profile server', () => {
  let server: Server;
  let base: string;
  let clock = 0;

  before(async () => {
    server = createServer({ requireDiscord: false, message: null, now: () => clock, requestsPerMinute: 50 });
    await new Promise<void>((resolve) => server.listen(0, '127.0.0.1', resolve));
    base = `http://127.0.0.1:${(server.address() as AddressInfo).port}`;
  });
  after(() => new Promise((resolve) => server.close(resolve)));
  // Each test starts in a fresh rate-limit window.
  beforeEach(() => {
    clock += 60_000;
  });

  async function call(method: string, path: string, { secret, body }: { secret?: string; body?: unknown } = {}): Promise<Reply> {
    const response = await fetch(base + path, {
      method,
      headers: secret ? { authorization: `Bearer ${secret}` } : {},
      body: body === undefined ? undefined : JSON.stringify(body),
    });
    const text = await response.text();
    return { status: response.status, body: text ? JSON.parse(text) : undefined };
  }

  const publish = (ident: string, secret: string | undefined, profile: object) =>
    call('PUT', '/v7/profiles', { secret, body: { ident, ...profile } });
  const heartbeat = (ident: string, secret: string, prefixes = ['dddd']) =>
    call('POST', '/v7/presence', { secret, body: { ident, prefixes } });
  const look = (prefixes: unknown) =>
    call('POST', '/v7/presence', { secret: BOB_SECRET, body: { ident: WATCHER, prefixes, watching: true } });
  const idents = (result: Reply) => result.body.members.map((member: Ident) => member.ident).sort();
  const batch = (list: unknown, prefixes: unknown = []) =>
    call('POST', '/v7/profiles', { secret: BOB_SECRET, body: { ident: WATCHER, idents: list, prefixes } });
  const own = async (ident: string, secret: string) =>
    (await call('POST', '/v7/profiles', { secret, body: { ident, idents: [ident], prefixes: [] } })).body.profiles[0];

  it('stores a profile and bumps rev on every update', async () => {
    const first = (await publish(ALICE, ALICE_SECRET, { name: 'Alice', tags: ['raids'] })).body.rev;
    const second = (await publish(ALICE, ALICE_SECRET, { name: 'Alice', status: 'afk' })).body.rev;
    assert.ok(Number.isInteger(first) && second > first);

    const fetched = await own(ALICE, ALICE_SECRET);
    assert.equal(fetched.rev, second);
    assert.deepEqual(fetched.profile, { name: 'Alice', status: 'afk', bio: '', tags: [], color: 0x5865f2, icon: 0 });
  });

  it('keeps the rev when the same profile is published again', async () => {
    const { rev } = (await publish(ALICE, ALICE_SECRET, { name: 'Alice', tags: ['raids'], bio: 'hi' })).body;
    assert.deepEqual((await publish(ALICE, ALICE_SECRET, { name: 'Alice', tags: ['raids'], bio: 'hi' })).body, { rev });
    // Normalises to the same body: other key order, surrounding whitespace, defaults spelled out.
    const same = { bio: ' hi\r\n', color: 0x5865f2, tags: ['raids'], name: '  Alice ' };
    assert.deepEqual((await publish(ALICE, ALICE_SECRET, same)).body, { rev });
    await heartbeat(ALICE, ALICE_SECRET);
    assert.deepEqual((await look(['aaaa'])).body.members, [{ ident: ALICE, rev }]);
    assert.equal((await publish(ALICE, BOB_SECRET, { name: 'Alice', tags: ['raids'], bio: 'hi' })).status, 403);
    assert.ok((await publish(ALICE, ALICE_SECRET, { name: 'Alice', tags: ['raids'], bio: 'bye' })).body.rev > rev);
  });

  it('lets only the first publisher change or delete a profile', async () => {
    await publish(ALICE, ALICE_SECRET, { name: 'Alice' });
    assert.equal((await publish(ALICE, BOB_SECRET, { name: 'Mallory' })).status, 403);
    const remove = (ident: string, secret: string) => call('DELETE', '/v7/profiles', { secret, body: { ident } });
    assert.deepEqual(await remove(ALICE, BOB_SECRET), { status: 200, body: { deleted: false } }); // does nothing
    assert.deepEqual(await remove(ALICE, BOB_SECRET), await remove(CAROL, BOB_SECRET)); // and doesn't tell it from none
    assert.equal((await publish(ALICE, undefined, { name: 'Mallory' })).status, 401);
    assert.equal((await own(ALICE, ALICE_SECRET)).profile.name, 'Alice');
    assert.deepEqual((await remove(ALICE, ALICE_SECRET)).body, { deleted: true });
    assert.deepEqual((await remove(ALICE, ALICE_SECRET)).body, { deleted: false });
  });

  it('rejects malformed input', async () => {
    assert.equal((await publish('not-an-ident', ALICE_SECRET, { name: 'Alice' })).status, 400);
    assert.equal((await publish(ALICE, ALICE_SECRET, { name: '' })).status, 200);
    assert.equal((await publish(ALICE, ALICE_SECRET, { name: 'x'.repeat(33) })).status, 400);
    assert.equal((await publish(ALICE, ALICE_SECRET, { name: 'two\nlines' })).status, 400);
    assert.equal((await publish(ALICE, ALICE_SECRET, { name: 'Alice', tags: Array(9).fill('t') })).status, 400);
    assert.equal((await publish(ALICE, ALICE_SECRET, { name: 'Alice', color: 0x1000000 })).status, 400);
    assert.equal((await publish(ALICE, ALICE_SECRET, { name: 'Alice', bio: 'x'.repeat(50_000) })).status, 413);
    assert.equal((await publish(ALICE, ALICE_SECRET, { name: 'Alice', bio: 'line one\r\nline two' })).status, 200);
  });

  it('rejects text with lone surrogates', async () => {
    // JSON.stringify sends these as \ud800-style escapes.
    for (const profile of [{ name: 'x\ud800y' }, { status: '\udc00' }, { bio: 'a\ud83d' }, { tags: ['ok', 'b\udfff'] }]) {
      assert.equal((await publish(ALICE, ALICE_SECRET, profile)).status, 400);
    }
    assert.equal((await publish(ALICE, ALICE_SECRET, { name: '\ud83d\ude00', tags: ['\ud83d\ude00'] })).status, 200);
  });

  it('lists who is online in the requested prefixes, to sharers and to viewers who do not share', async () => {
    await publish(ALICE, ALICE_SECRET, { name: 'Alice' });
    await publish(BOB, BOB_SECRET, { name: 'Bob' });
    await publish(CAROL, CAROL_SECRET, { name: 'Carol' });
    await heartbeat(ALICE, ALICE_SECRET, ['bbbb', 'dddd']);
    await heartbeat(CAROL, CAROL_SECRET);

    assert.deepEqual(idents(await heartbeat(BOB, BOB_SECRET, ['aaaa', 'a100', 'dddd'])), [ALICE, BOB]); // Carol does not have Bob around
    assert.deepEqual(idents(await look(['bbbb', 'a100', 'aaaa', 'aaaa'])), [ALICE, CAROL, BOB].sort());
    assert.deepEqual(idents(await look(['a100'])), [CAROL]);
    assert.deepEqual(idents(await look(['cccc'])), []);
    assert.deepEqual((await look([])).body, { members: [], ttl: 30 });
  });

  it('rejects malformed prefixes', async () => {
    assert.equal((await look(['aaa'])).status, 400);
    assert.equal((await look(['aaaaa'])).status, 400);
    assert.equal((await look(['AAAA'])).status, 400);
    assert.equal((await look(['g000'])).status, 400);
    assert.equal((await look([12])).status, 400);
    assert.equal((await look('aaaa')).status, 400);
    for (const body of [
      {},
      { ident: ALICE, watching: true },
      { prefixes: [], watching: true },
      { ident: WATCHER, prefixes: [], watching: 1 },
      null,
    ]) {
      assert.equal((await call('POST', '/v7/presence', { secret: ALICE_SECRET, body })).status, 400);
    }
    assert.equal((await look(Array(257).fill('aaaa'))).status, 400);
    const all = Array.from({ length: 256 }, (_, i) => i.toString(16).padStart(4, '0'));
    assert.equal((await look(all)).status, 200);
  });

  it('forgets presence after the ttl, on leave, and when the profile is deleted', async () => {
    const present = async () => idents(await look(['aaaa']));
    await publish(ALICE, ALICE_SECRET, { name: 'Alice' });

    const { body } = await heartbeat(ALICE, ALICE_SECRET);
    clock += body.ttl * 1000 - 1;
    assert.deepEqual(await present(), [ALICE]);
    clock += 1;
    assert.deepEqual(await present(), []);

    await heartbeat(ALICE, ALICE_SECRET);
    assert.equal((await call('DELETE', '/v7/presence', { secret: BOB_SECRET, body: { ident: ALICE } })).status, 204);
    assert.deepEqual(await present(), [ALICE]);
    assert.equal((await call('DELETE', '/v7/presence', { secret: ALICE_SECRET, body: { ident: ALICE } })).status, 204);
    assert.deepEqual(await present(), []);

    await heartbeat(ALICE, ALICE_SECRET);
    assert.equal((await call('DELETE', '/v7/profiles', { secret: ALICE_SECRET, body: { ident: ALICE } })).status, 200);
    assert.deepEqual(await present(), []);
  });

  it('only accepts presence for a profile the caller owns', async () => {
    await call('DELETE', '/v7/profiles', { secret: BOB_SECRET, body: { ident: BOB } });
    assert.equal((await heartbeat(BOB, BOB_SECRET)).status, 409);

    await publish(ALICE, ALICE_SECRET, { name: 'Alice' });
    assert.deepEqual(await heartbeat(ALICE, BOB_SECRET), await heartbeat(BOB, BOB_SECRET));
    assert.equal((await call('POST', '/v7/presence', { body: { ident: ALICE, prefixes: [] } })).status, 401);
    assert.equal((await call('POST', '/v7/presence', { body: { ident: WATCHER, prefixes: [], watching: true } })).status, 401);
    assert.equal(
      (await call('POST', '/v7/presence', { secret: BOB_SECRET, body: { ident: ALICE, prefixes: [], watching: true } })).status,
      403,
    );
    assert.equal(
      (await call('POST', '/v7/presence', { secret: ALICE_SECRET, body: { ident: ALICE, prefixes: [], watching: true } })).status,
      200,
    );
  });

  it('serves several profiles at once to someone who does not share', async () => {
    await publish(ALICE, ALICE_SECRET, { name: 'Alice' });
    await publish(BOB, BOB_SECRET, { name: 'Bob' });
    await call('DELETE', '/v7/profiles', { secret: CAROL_SECRET, body: { ident: CAROL } });

    await heartbeat(ALICE, ALICE_SECRET);
    await heartbeat(BOB, BOB_SECRET);
    const { status, body } = await batch([BOB, CAROL, ALICE, BOB], ['aaaa', 'bbbb', 'a100']);
    assert.equal(status, 200);
    assert.deepEqual(body.profiles.map((p: Ident) => p.ident).sort(), [ALICE, BOB]);
    assert.deepEqual(
      body.profiles.find((p: Ident) => p.ident === ALICE),
      await own(ALICE, ALICE_SECRET),
    );
  });

  it('rejects malformed batches', async () => {
    const many = Array.from({ length: 101 }, (_, i) => i.toString(16).padStart(32, '0'));
    assert.equal((await batch(many.slice(0, 100))).status, 200);
    assert.equal((await batch(many)).status, 400);
    assert.equal((await batch([])).status, 400);
    assert.equal((await batch([ALICE.toUpperCase()])).status, 400);
    assert.equal((await batch(ALICE)).status, 400);
    assert.equal((await batch([ALICE], ['aaa'])).status, 400);
    for (const body of [null, { idents: [ALICE], prefixes: [] }, { ident: WATCHER, idents: [ALICE] }]) {
      assert.equal((await call('POST', '/v7/profiles', { secret: BOB_SECRET, body })).status, 400);
    }
    assert.equal((await call('POST', '/v7/profiles', { body: { ident: WATCHER, idents: [ALICE], prefixes: [] } })).status, 401);
  });

  it('serves nothing under an older version', async () => {
    for (const v of ['v1', 'v2', 'v3', 'v4', 'v5', 'v6']) {
      assert.equal((await call('PUT', `/${v}/profiles/${ALICE}`, { secret: ALICE_SECRET, body: { name: 'x' } })).status, 404);
      assert.equal((await call('POST', `/${v}/presence`, { body: { prefixes: [] } })).status, 404);
    }
  });

  it('takes the ident from the body only', async () => {
    assert.equal((await call('PUT', '/v7/profiles', { secret: ALICE_SECRET, body: { name: 'x' } })).status, 400);
    assert.equal((await call('PUT', '/v7/profiles', { secret: ALICE_SECRET, body: null })).status, 400);
    assert.equal((await call('DELETE', '/v7/profiles', { secret: ALICE_SECRET })).status, 400);
    assert.equal((await call('DELETE', `/v7/profiles/${ALICE}`, { secret: ALICE_SECRET, body: { ident: ALICE } })).status, 404);
  });

  it('rate limits per minute', async () => {
    const statuses = [];
    for (let i = 0; i < 51; i++) statuses.push((await call('GET', '/healthz')).status);
    assert.deepEqual([...new Set(statuses.slice(0, 50))], [200]);
    assert.equal(statuses[50], 429);

    clock += 60_000;
    assert.equal((await call('GET', '/healthz')).status, 200);
  });

  it('does not keep refusing after the clock was set back', async () => {
    clock += 3_600_000;
    for (let i = 0; i < 51; i++) await call('GET', '/healthz');
    assert.equal((await call('GET', '/healthz')).status, 429);
    clock -= 3_600_000;
    assert.equal((await call('GET', '/healthz')).status, 200);
  });

  it('counts a batch as 1 + one hit per 50 idents against the rate limit', async () => {
    const many = Array.from({ length: 100 }, (_, i) => i.toString(16).padStart(32, '0'));
    for (let i = 0; i < 15; i++) assert.equal((await batch(many)).status, 200); // 3 hits each: 45
    assert.equal((await batch(many.slice(0, 50))).status, 200); // 2 hits: 47
    assert.equal((await batch(many.slice(0, 49))).status, 200); // 1 hit: 48
    assert.equal((await call('GET', '/healthz')).status, 200);
    assert.equal((await call('GET', '/healthz')).status, 200);
    assert.equal((await call('GET', '/healthz')).status, 429);
    clock += 60_000;
    assert.equal((await batch(many.slice(0, 50))).status, 200); // 2 hits
    for (let i = 0; i < 16; i++) await batch(many); // 50
    assert.equal((await batch(many.slice(0, 50))).status, 429); // 52
  });
});

describe('optional profile fields', () => {
  let s: Awaited<ReturnType<typeof startPlayers>>;
  before(async () => {
    s = await startPlayers();
  });
  after(() => s.close());

  it('stores and serves the new fields, and only those that are set', async () => {
    const extras = {
      background: 0,
      backgroundEnd: 0x4b1d3f,
      panel: 0xffffff,
      text: 0x123456,
      bubble: 0xb8336a,
      glow: 0xffc45e,
      noBubbleStatus: true,
      nameColor: 0xff8ad8,
      avatar: AVATAR,
      banner: 'https://i.postimg.cc/AbCde123/picture.png',
      avatarFrame: { zoom: 100, x: 0, y: 1000 },
      bannerFrame: { zoom: 300, x: 500, y: 12 },
      patternInBubbleColour: true,
      patternColour: 0x2f7d4a,
      shortBubble: true,
      cropBottom: true,
      pattern: 'fromanewerplugin',
      fc: { name: 'Some Company', crest: '0123456789abcdef' },
      links: [
        { kind: 'twitch', handle: 'ann_a' },
        { kind: 'whatever', handle: 'x.y-z', noButton: true },
        { kind: 'discord', handle: '.ann' },
        { kind: 'spotify', handle: '31abc', name: 'Ann' },
        { kind: 'other', handle: "https://xn--bcher-kva.example/a(b)?c=[d]&e=%20;'!$*+,=:@~#/?", name: 'My page' },
        { kind: 'other', handle: 'https://example.com/.a//...?x=/../#/../#', name: 'a' },
        { kind: 'other', handle: 'https://example.com/'.padEnd(200, '-'), name: 'x'.repeat(32), noButton: true },
      ],
    };
    assert.equal(
      (
        await s.put(ANN, {
          ...extras,
          avatarFrame: { ...extras.avatarFrame, tilt: 1 },
          unknown: 1,
          creature: 'sprout',
          home: 'The Goblet, Ward 1',
        })
      ).status,
      200,
    );
    await s.poll(ANN);
    assert.deepEqual(await s.see(EVE, ANN), { name: ANN, ...PLAIN, ...extras });

    // As the plugin sends what is not filled in.
    const unset = {
      background: null,
      backgroundEnd: null,
      panel: null,
      text: null,
      bubble: null,
      glow: null,
      noBubbleStatus: false,
      nameColor: null,
      avatar: '',
      banner: '',
      avatarFrame: null,
      bannerFrame: null,
      patternInBubbleColour: false,
      patternColour: null,
      shortBubble: false,
      cropBottom: false,
      pattern: '',
      fc: null,
      links: [],
      friendsOnly: [],
      audience: 'everyone',
    };
    const { rev } = (await s.put(ANN, unset)).body;
    assert.deepEqual(await s.see(ANN, ANN), { name: ANN, ...PLAIN });
    assert.deepEqual((await s.put(ANN)).body, { rev });
    await s.put(ANN, {
      links: [
        { kind: 'x', handle: 'ann', name: ' ' },
        { kind: 'spotify', handle: 'ann', name: null },
      ],
    });
    assert.deepEqual((await s.see(ANN, ANN)).links, [
      { kind: 'x', handle: 'ann' },
      { kind: 'spotify', handle: 'ann' },
    ]);
    await s.put(ANN, { avatarFrame: { zoom: 200, x: 1, y: 2 } });
    assert.deepEqual(await s.see(ANN, ANN), { name: ANN, ...PLAIN }); // there is no picture to frame
    // From a plugin before 0.2.66.
    await s.put(ANN, { avatar: AVATAR, bannerFrame: { zoom: 200, x: 1, y: 2 } });
    assert.deepEqual(await s.see(ANN, ANN), { name: ANN, ...PLAIN, avatar: AVATAR });
    await s.put(ANN, { fc: { name: 'Crestless', crest: '' } });
    assert.deepEqual((await s.see(EVE, ANN)).fc, { name: 'Crestless' });
  });

  it('rejects anything else in them', async () => {
    const link = { kind: 'x', handle: 'ann' };
    const bad = [
      { background: -1 },
      { backgroundEnd: 0x1000000 },
      { panel: 0x1000000 },
      { text: '0' },
      { bubble: 1.5 },
      { glow: '#ffffff' },
      { patternColour: -1 },
      { nameColor: 'pink' },
      { avatar: 5 },
      { avatar: `${AVATAR}?size=64` },
      { avatar: ` ${AVATAR}` },
      { avatar: `${AVATAR}\n` },
      { avatar: AVATAR.replace('https', 'http') },
      { avatar: AVATAR.replace('cdn.discordapp.com', 'cdn.discordapp.com.evil.example') },
      { avatar: AVATAR.replace('.png', '.gif') },
      { banner: 'https://i.postimg.cc/AbCde12/picture.png' },
      { banner: 'https://i.postimg.cc/AbCde123/ann-example.png' },
      { banner: 'https://ixpostimg.cc/AbCde123/picture.png' },
      { banner: 'https://i.imgur.com/AbCde12.png' },
      ...[
        5,
        [],
        {},
        { zoom: 99, x: 0, y: 0 },
        { zoom: 301, x: 0, y: 0 },
        { zoom: 100, x: -1, y: 0 },
        { zoom: 100, x: 0, y: 1001 },
        { zoom: 150.5, x: 0, y: 0 },
        { zoom: 100, x: 0 },
      ].map((avatarFrame) => ({ avatar: AVATAR, avatarFrame })),
      { pattern: 5 },
      { pattern: 'Waves' },
      { pattern: 'waves\n' },
      { patternInBubbleColour: 1 },
      { shortBubble: 'yes' },
      { cropBottom: 'yes' },
      { pattern: 'a'.repeat(17) },
      { fc: 'Some Company' },
      { fc: {} },
      { fc: { name: '' } },
      { fc: { name: 'x'.repeat(33) } },
      { fc: { name: 'x', crest: 'ABCDEF0123456789' } },
      { links: Array(9).fill(link) },
      { links: [null] },
      { links: [{ kind: 'X', handle: 'a' }] },
      { links: [{ kind: 'x', handle: 'a/b' }] },
      ...['.', '..', '..ann', '.-', '.a/b', `.${'a'.repeat(64)}`].map((handle) => ({ links: [{ kind: 'discord', handle }] })),
      { links: [{ ...link, friendsOnly: 1 }] },
      { links: [{ ...link, noButton: 'yes' }] },
      { links: [{ ...link, hiddenFrom: 'a'.repeat(32) }] },
      { links: [{ ...link, hiddenFrom: ['A'.repeat(32)] }] },
      { links: [{ ...link, hiddenFrom: [1] }] },
      { links: [{ ...link, hiddenFrom: Array(31).fill('a'.repeat(32)) }] },
      { links: [{ kind: 'x' }] },
      { links: [{ kind: 'x', handle: '.a' }] },
      { links: [{ kind: 'x', handle: ['a'] }] },
      { links: link },
      { noBubbleStatus: 'yes' },
      { links: [{ ...link, name: 5 }] },
      { links: [{ ...link, name: 'x'.repeat(33) }] },
      { links: [{ ...link, name: 'a\nb' }] },
      { links: [{ ...link, handle: 'https://example.com/' }] },
      { links: [{ kind: 'other', handle: 'https://example.com/' }] },
      { links: [{ kind: 'other', name: 'a' }] },
      { links: [{ kind: 'other', handle: ['https://example.com/'], name: 'a' }] },
      ...[
        'ann',
        'http://example.com/',
        'javascript:alert(1)',
        'file:///c:/x.exe',
        'https://example.com',
        'https://Example.com/',
        'https://example.com/\n',
        ' https://example.com/',
        'https://example.com/a b',
        'https://example.com/"',
        'https://example.com/%zz',
        'https://example.com/\u202egpj.exe',
        'https://ex\u0430mple.com/',
        'https://example.com@evil.example/',
        'https://example.com\\@evil.example/',
        'https://example.com?@evil.example/',
        'https://example.com:8443/',
        'https://127.0.0.1/',
        'https://0x7f.1/',
        'https://[::1]/',
        'https://localhost/',
        'https://-a.com/',
        'https://a..com/',
        'https://example.com./',
        'https://example.com/good/../../evil',
        'https://example.com/good/%2e%2E/evil',
        'https://example.com/..',
        'https://example.com/.?a',
        'https://example.com/'.padEnd(201, '-'),
      ].map((handle) => ({ links: [{ kind: 'other', handle, name: 'a' }] })),
      { friendsOnly: ['name'] },
      { friendsOnly: ['home'] },
      { friendsOnly: 'bio' },
      { friendsOnly: [['bio']] },
      { audience: 'nobody' },
      { audience: ['friends'] },
    ];
    for (const extra of bad) assert.equal((await s.put(ANN, extra)).status, 400, JSON.stringify(extra));
  });

  it('takes a profile at every limit, all emoji, each sent as an escape pair, with the longest list of blocks', async () => {
    const emoji = (chars: number) => '\u{1f600}'.repeat(chars / 2);
    const profile = {
      name: emoji(32),
      status: emoji(80),
      bio: emoji(500),
      tags: Array(8).fill(emoji(24)),
      color: 0xffffff,
      icon: 999_999,
      background: 0xffffff,
      backgroundEnd: 0xffffff,
      panel: 0xffffff,
      text: 0xffffff,
      bubble: 0xffffff,
      glow: 0xffffff,
      noBubbleStatus: true,
      nameColor: 0xffffff,
      avatar: GUILD_BANNER.replace('banners', 'avatars'),
      banner: GUILD_BANNER,
      avatarFrame: { zoom: 300, x: 1000, y: 1000 },
      bannerFrame: { zoom: 300, x: 1000, y: 1000 },
      pattern: 'z'.repeat(16),
      patternInBubbleColour: true,
      patternColour: 0xffffff,
      shortBubble: true,
      cropBottom: true,
      fc: { name: emoji(32), crest: 'f'.repeat(16) },
      links: Array(8).fill({
        kind: 'other',
        handle: 'https://example.com/'.padEnd(200, '&'),
        name: emoji(32),
        friendsOnly: true,
        noButton: true,
        hiddenFrom: Array.from({ length: 30 }, (_, i) => i.toString(16).padStart(32, '0')),
      }),
      friendsOnly: ['status', 'bio', 'tags', 'fc', 'links'],
      audience: 'friends',
    };
    const blocked = Array.from({ length: 500 }, (_, i) => ident(i));
    const body = JSON.stringify({ ident: identOf(ANN), ...profile, blocked }).replace(
      /[\ud800-\udfff&]/g,
      (c) => `\\u${c.charCodeAt(0).toString(16).padStart(4, '0')}`,
    );
    assert.ok(body.length > 32_000 && body.length <= 49_152 - 4000, `${body.length} bytes`);
    const status = await new Promise((resolve, reject) => {
      request(
        {
          host: '127.0.0.1',
          port: s.port,
          method: 'PUT',
          path: '/v7/profiles',
          headers: { authorization: `Bearer ${secretOf(ANN)}` },
        },
        (res) => {
          res.resume();
          resolve(res.statusCode);
        },
      )
        .on('error', reject)
        .end(body);
    });
    assert.equal(status, 200);
    assert.deepEqual(await s.see(ANN, ANN), profile);
  });
});
