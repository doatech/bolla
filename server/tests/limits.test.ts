import assert from 'node:assert/strict';
import { once } from 'node:events';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import type { Server } from 'node:http';
import { type AddressInfo, connect, type Socket } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { DatabaseSync } from 'node:sqlite';
import { after, afterEach, before, beforeEach, describe, it } from 'node:test';
import { createServer, type Options } from '../server.ts';
import { clientKey } from '../src/limits.ts';
import { ALICE, ALICE_SECRET, BOB, BOB_SECRET, DAY, type Ident, ident, run, serverFile, start, WATCHER } from './helpers.ts';

describe('abuse limits', () => {
  let dir: string;
  before(() => {
    dir = mkdtempSync(join(tmpdir(), 'bolla-test-'));
  });
  after(() => rmSync(dir, { recursive: true, force: true }));

  it('refuses new profiles once the server is full, but still takes updates', async () => {
    const s = await start({ maxProfiles: 2, now: () => 0 });
    try {
      assert.equal((await s.publish(ident(1), ALICE_SECRET)).status, 200);
      assert.equal((await s.publish(ident(2), ALICE_SECRET)).status, 200);
      const full = await s.publish(ident(3), ALICE_SECRET);
      assert.equal(full.status, 507);
      assert.equal(full.body.error, 'the server is full');
      assert.equal((await s.publish(ident(1), ALICE_SECRET)).status, 200);
    } finally {
      await s.close();
    }
  });

  it('limits new profiles per address and UTC day', async () => {
    let clock = 10 * DAY;
    const s = await start({ newProfilesPerDay: 2, now: () => clock });
    try {
      assert.equal((await s.publish(ident(1), ALICE_SECRET, '198.51.100.7')).status, 200);
      assert.equal((await s.publish(ident(2), ALICE_SECRET, '198.51.100.7')).status, 200);
      const refused = await s.publish(ident(3), ALICE_SECRET, '198.51.100.7');
      assert.equal(refused.status, 403);
      assert.equal(refused.body.error, 'too many new profiles today, try again tomorrow');
      assert.equal((await s.publish(ident(1), ALICE_SECRET, '198.51.100.7')).status, 200); // updates are not counted
      assert.equal((await s.publish(ident(3), ALICE_SECRET, '198.51.100.8')).status, 200);
      // Another address in the same IPv6 /64 is the same network.
      assert.equal((await s.publish(ident(4), ALICE_SECRET, '2001:db8::1')).status, 200);
      assert.equal((await s.publish(ident(5), ALICE_SECRET, '2001:db8::2')).status, 200);
      assert.equal((await s.publish(ident(6), ALICE_SECRET, '2001:db8:0:0:ffff::9')).status, 403);

      clock = 11 * DAY;
      assert.equal((await s.publish(ident(7), ALICE_SECRET, '198.51.100.7')).status, 200);
    } finally {
      await s.close();
    }
  });

  it("counts trying to take a profile that is someone else's as a new one", async () => {
    const s = await start({ newProfilesPerDay: 2, now: () => 0 });
    try {
      for (const n of [1, 2, 3]) await s.publish(ident(n), ALICE_SECRET, '198.51.100.1');
      const from = '198.51.100.7';
      for (const n of [1, 2, 1]) assert.match((await s.publish(ident(n), BOB_SECRET, from)).body.error, /another install/);
      const refused = await s.publish(ident(3), BOB_SECRET, from);
      assert.equal(refused.status, 403);
      assert.deepEqual(refused, await s.publish(ident(4), BOB_SECRET, from)); // taken or not, the answer is the same now
      assert.match((await s.publish(ident(1), BOB_SECRET, from)).body.error, /another install/);
    } finally {
      await s.close();
    }
  });

  it('limits new profiles per IPv6 /48 to 5 times the per-address limit', async () => {
    let clock = 10 * DAY;
    const s = await start({ newProfilesPerDay: 2, now: () => clock });
    try {
      let n = 0;
      const create = (from: string) => s.publish(ident(++n), ALICE_SECRET, from);
      // Five /64s of one /48 use up its budget of 10; each /64 still has its own limit of 2.
      for (let net = 1; net <= 5; net++) {
        assert.equal((await create(`2001:db8:1:${net}::1`)).status, 200);
        assert.equal((await create(`2001:db8:1:${net}::2`)).status, 200);
        if (net === 1) assert.equal((await create('2001:db8:1:1::3')).status, 403);
      }
      const refused = await create('2001:db8:1:6::1');
      assert.equal(refused.status, 403);
      assert.equal(refused.body.error, 'too many new profiles today, try again tomorrow');
      assert.equal((await s.publish(ident(1), ALICE_SECRET, '2001:db8:1:6::1')).status, 200); // updates are not counted
      assert.equal((await create('2001:db8:2:6::1')).status, 200); // another /48
      for (let i = 1; i <= 11; i++) {
        assert.equal((await create(`198.51.100.${i}`)).status, 200); // IPv4 has no wider budget
      }

      clock = 11 * DAY;
      assert.equal((await create('2001:db8:1:6::1')).status, 200);
    } finally {
      await s.close();
    }
  });

  it('limits requests per IPv6 /48 to 5 times the per-address limit', async () => {
    let clock = 0;
    const s = await start({ requestsPerMinute: 2, now: () => clock });
    const ask = async (from: string) => (await s.call('GET', '/healthz', { from })).status;
    try {
      // What one /64 asks past its own limit takes nothing from the others.
      for (let i = 0; i < 12; i++) assert.equal(await ask('2001:db8:1:1::1'), i < 2 ? 200 : 429);
      for (let net = 2; net <= 5; net++)
        assert.deepEqual([await ask(`2001:db8:1:${net}::1`), await ask(`2001:db8:1:${net}::2`)], [200, 200]);
      assert.equal(await ask('2001:db8:1:6::1'), 429);
      assert.equal(await ask('2001:db8:2:6::1'), 200); // another /48
      for (let i = 1; i <= 11; i++) assert.equal(await ask(`198.51.100.${i}`), 200); // IPv4 has no wider budget
      clock += 60_000;
      assert.equal(await ask('2001:db8:1:6::1'), 200);
    } finally {
      await s.close();
    }
  });

  it('lets one address watch as only so many characters without a profile', async () => {
    let clock = 10 * DAY;
    const s = await start({ watchersPerHour: 2, now: () => clock });
    const watch = async (n: number, secret = BOB_SECRET) =>
      (await s.call('POST', '/v7/presence', { secret, body: { ident: ident(n), prefixes: [], watching: true } })).status;
    try {
      await s.publish(ident(9), ALICE_SECRET);
      assert.deepEqual([await watch(1), await watch(2), await watch(1), await watch(3)], [200, 200, 200, 429]);
      assert.equal(await watch(9, ALICE_SECRET), 200); // its own profile vouches for it
      assert.equal(await watch(9), 429); // past the limit nothing tells that this one is taken
      assert.equal(
        (await s.call('POST', '/v7/profiles', { secret: BOB_SECRET, body: { ident: ident(4), idents: [ident(9)], prefixes: [] } })).status,
        429,
      );
      clock += 3_600_000;
      assert.equal(await watch(3), 200);
      assert.equal(await watch(9), 403);
    } finally {
      await s.close();
    }
  });

  it('counts the last X-Forwarded-For entry, so a client cannot dodge a limit with its own entries', async () => {
    const limited = await start({ requestsPerMinute: 2, now: () => 0 });
    try {
      const health = (from: string) => limited.call('GET', '/healthz', { from });
      assert.equal((await health('9.9.9.1, 203.0.113.50')).status, 200);
      assert.equal((await health('9.9.9.2, 203.0.113.50')).status, 200);
      assert.equal((await health('9.9.9.3,203.0.113.50')).status, 429);
      assert.equal((await health('203.0.113.50, 203.0.113.51')).status, 200);
    } finally {
      await limited.close();
    }

    const s = await start({ newProfilesPerDay: 1, now: () => 0 });
    try {
      assert.equal((await s.publish(ident(1), ALICE_SECRET, '9.9.9.1, 203.0.113.50')).status, 200);
      assert.equal((await s.publish(ident(2), ALICE_SECRET, '9.9.9.2, 203.0.113.50')).status, 403);
      assert.equal((await s.publish(ident(2), ALICE_SECRET, '203.0.113.50, 203.0.113.51')).status, 200);
    } finally {
      await s.close();
    }
  });

  it('removes profiles not seen for the ttl, and keeps those that heart-beat', async () => {
    const dbPath = join(dir, 'expiry.db');
    let clock = 100 * DAY;
    let s = await start({ dbPath, now: () => clock, profileTtlDays: 60 });
    try {
      await s.publish(ALICE, ALICE_SECRET);
      await s.publish(BOB, BOB_SECRET);
      for (let day = 1; day <= 59; day++) {
        clock = (100 + day) * DAY;
        assert.equal((await s.heartbeat(BOB, BOB_SECRET)).status, 200);
      }
    } finally {
      await s.close();
    }

    clock = (100 + 61) * DAY;
    s = await start({ dbPath, now: () => clock, profileTtlDays: 60 });
    try {
      assert.equal(await s.own(ALICE, ALICE_SECRET), undefined);
      assert.ok(await s.own(BOB, BOB_SECRET));
    } finally {
      await s.close();
    }
  });

  it('counts publishing the same profile again as seen', async () => {
    const dbPath = join(dir, 'republish.db');
    let clock = 100 * DAY;
    let s = await start({ dbPath, now: () => clock, profileTtlDays: 60 });
    let rev: number;
    try {
      ({ rev } = (await s.publish(ALICE, ALICE_SECRET)).body);
      clock = (100 + 59) * DAY;
      assert.deepEqual((await s.publish(ALICE, ALICE_SECRET)).body, { rev });
    } finally {
      await s.close();
    }

    clock = (100 + 61) * DAY;
    s = await start({ dbPath, now: () => clock, profileTtlDays: 60 });
    try {
      assert.equal((await s.own(ALICE, ALICE_SECRET)).rev, rev);
    } finally {
      await s.close();
    }
  });

  it('returns at most 2000 members, the same ones on every poll', async () => {
    const s = await start({ requestsPerMinute: 10_000, newProfilesPerDay: 10_000, now: () => 0 });
    try {
      // 1100 idents in each of the prefixes 0000 and 0001, published and heart-beating in shuffled order.
      const all = Array.from({ length: 2200 }, (_, i) => (i < 1100 ? '0000' : '0001') + i.toString(16).padStart(28, '0'));
      const order = all.map((_, i) => all[(i * 7919) % all.length]);
      for (let i = 0; i < order.length; i += 100) {
        await Promise.all(
          order.slice(i, i + 100).map(async (id) => {
            await s.publish(id, ALICE_SECRET);
            await s.heartbeat(id, ALICE_SECRET);
          }),
        );
      }
      const { look } = s;
      const first = (await look(['0001', '0000'])).body.members.map((m: Ident) => m.ident);
      assert.equal(first.length, 2000);
      assert.equal(first.filter((id: string) => id.startsWith('0000')).length, 1100);
      assert.ok(first.slice(0, 1100).every((id: string) => id.startsWith('0000')));
      assert.deepEqual(
        (await look(['0000', '0001'])).body.members.map((m: Ident) => m.ident),
        first,
      );
      assert.equal((await look(['0001'])).body.members.length, 1100);
    } finally {
      await s.close();
    }
  });

  it('starts with an empty database, and says so, when the schema version is another one', async (t) => {
    const dbPath = join(dir, 'schema.db');
    const logged = t.mock.method(console, 'log', () => {});
    let s = await start({ dbPath });
    await s.publish(ALICE, ALICE_SECRET);
    await s.close();
    s = await start({ dbPath });
    assert.ok(await s.own(ALICE, ALICE_SECRET));
    await s.close();
    assert.equal(logged.mock.callCount(), 0);

    const db = new DatabaseSync(dbPath);
    db.exec(`insert into bans (id) values ('${BOB}'); pragma user_version = 3`);
    db.close();
    s = await start({ dbPath });
    try {
      assert.equal(await s.own(ALICE, ALICE_SECRET), undefined);
      // Whoever publishes first owns the ident again.
      assert.equal((await s.publish(ALICE, BOB_SECRET)).status, 200);
      assert.equal((await s.publish(BOB, BOB_SECRET)).status, 200);
      assert.equal(logged.mock.callCount(), 1);
    } finally {
      await s.close();
    }
  });

  // The scripts on the live server depend on these: see server/README.md, What the box relies on, before changing this test.
  it('keeps what the deploy script reads', async () => {
    const lines = readFileSync(serverFile, 'utf8').match(/^.*\bSCHEMA_VERSION\s*=[^=].*$/gm)!;
    assert.equal(lines.length, 1);
    assert.match(lines[0], /^const SCHEMA_VERSION = \d+;$/);

    const dbPath = join(dir, 'deploy.db');
    const { child, port } = await run(dbPath);
    try {
      const response = await fetch(`http://127.0.0.1:${port}/healthz`);
      assert.deepEqual([response.status, await response.json()], [200, { ok: true }]);
    } finally {
      const exited = once(child, 'exit');
      child.kill();
      await exited;
    }
    const db = new DatabaseSync(dbPath);
    assert.equal(lines[0], `const SCHEMA_VERSION = ${db.prepare('pragma user_version').get()!.user_version};`);
    db.close();
  });

  it('keeps revs above anything handed out before a wiped or restored database', async () => {
    const dbPath = join(dir, 'wiped.db');
    let s = await start({ dbPath, now: () => 1000 });
    const first = (await s.publish(ALICE, ALICE_SECRET)).body.rev;
    await s.close();
    rmSync(dbPath);
    s = await start({ dbPath, now: () => 2000 });
    try {
      assert.ok((await s.publish(ALICE, ALICE_SECRET)).body.rev > first);
    } finally {
      await s.close();
    }
  });

  it('keeps counting revs across restarts', async () => {
    const dbPath = join(dir, 'revs.db');
    let s = await start({ dbPath, now: () => 0 });
    assert.deepEqual((await s.publish(ALICE, ALICE_SECRET)).body, { rev: 1 });
    assert.deepEqual((await s.publish(BOB, BOB_SECRET)).body, { rev: 2 });
    await s.call('DELETE', '/v7/profiles', { secret: BOB_SECRET, body: { ident: BOB } });
    await s.close();

    s = await start({ dbPath, now: () => 0 });
    try {
      assert.deepEqual((await s.publish(BOB, BOB_SECRET)).body, { rev: 3 });
    } finally {
      await s.close();
    }
  });
});

describe('big replies', () => {
  const zip = Buffer.alloc(3_000_000, 'zip');
  const FROM = '203.0.113.1';
  let dir: string;
  let server: Server;
  let port: number;

  async function start(options: Options) {
    server = createServer({ requireDiscord: false, pluginDir: dir, ...options });
    await new Promise<void>((resolve) => server.listen(0, '127.0.0.1', resolve));
    port = (server.address() as AddressInfo).port;
  }
  beforeEach(() => {
    dir = mkdtempSync(join(tmpdir(), 'bolla-big-'));
    writeFileSync(join(dir, 'latest.zip'), zip);
    writeFileSync(join(dir, 'icon.png'), 'small');
  });
  afterEach(async () => {
    server.closeAllConnections();
    await new Promise((resolve) => server.close(resolve));
    rmSync(dir, { recursive: true, force: true });
  });

  const get = async (from: string, path = '/plugin/latest.zip') => {
    const response = await fetch(`http://127.0.0.1:${port}${path}`, { headers: { 'x-forwarded-for': from } });
    return { status: response.status, size: (await response.arrayBuffer()).byteLength };
  };
  // Asks for the zip and reads no more than the beginning of it.
  const stall = (from: string) =>
    new Promise<Socket>((resolve, reject) => {
      const socket = connect(port, '127.0.0.1', () => {
        socket.write(`GET /plugin/latest.zip HTTP/1.1\r\nhost: x\r\nx-forwarded-for: ${from}\r\n\r\n`);
      });
      socket.on('error', reject);
      socket.once('data', (head) => {
        socket.pause();
        socket.off('error', reject).on('error', () => {});
        assert.match(String(head), /^HTTP\/1.1 200 /);
        resolve(socket);
      });
    });
  const free = async (from: string) => {
    for (let i = 0; i < 100; i++) {
      const { status, size } = await get(from);
      if (status === 200) return assert.equal(size, zip.length);
      await new Promise((resolve) => setTimeout(resolve, 20));
    }
    assert.fail('still refused after 2 seconds');
  };

  it('refuses more from an address that reads none of them, until it hangs up', async () => {
    await start({ downloadsPerClient: 2 });
    const sockets = [await stall(FROM), await stall(FROM)];
    assert.equal((await get(FROM)).status, 429);
    assert.equal((await get(FROM, '/plugin/icon.png')).status, 200); // small ones go on
    assert.deepEqual(await get('203.0.113.2'), { status: 200, size: zip.length });
    sockets[0].destroy();
    await free(FROM);
  });

  it('refuses more from anyone when too many are open', async () => {
    await start({ maxDownloads: 2 });
    const [socket] = [await stall(FROM), await stall('203.0.113.2')];
    assert.equal((await get('203.0.113.3')).status, 429);
    socket.destroy();
    await free('203.0.113.3');
  });

  it('cuts off whoever takes too long', async () => {
    await start({ downloadsPerClient: 1, bigReplyMs: 200 });
    const socket = await stall(FROM);
    await free(FROM);
    socket.resume(); // nobody hears of the end of a paused one
    if (!socket.closed) await new Promise((resolve) => socket.once('close', resolve)); // once() would throw at the reset before it
  });

  it('counts a reply no more once it is read', async () => {
    await start({ downloadsPerClient: 1 });
    for (let i = 0; i < 5; i++) await free(FROM);
  });

  it('keeps batches for a crowd apart from downloads', async () => {
    await start({ downloadsPerClient: 1, maxDownloads: 1, maxBigBatches: 1, newProfilesPerDay: 100 });
    const send = (method: string, path: string, body: object) =>
      fetch(`http://127.0.0.1:${port}${path}`, {
        method,
        headers: { authorization: `Bearer ${ALICE_SECRET}`, 'x-forwarded-for': FROM },
        body: JSON.stringify(body),
      });
    const crowd = Array.from({ length: 40 }, (_, i) => `aaaa${i + 10}`.padEnd(32, '0'));
    for (const ident of crowd) {
      await send('PUT', '/v7/profiles', { ident, bio: '\u{6f22}'.repeat(500), status: '\u{5b57}'.repeat(80) });
      await send('POST', '/v7/presence', { ident, prefixes: ['aaaa'] });
    }
    await stall(FROM);
    assert.equal((await get(FROM)).status, 429);
    const response = await send('POST', '/v7/profiles', { ident: crowd[0], idents: crowd, prefixes: ['aaaa'] });
    const text = await response.text();
    assert.ok(text.length < Buffer.byteLength(text) && Buffer.byteLength(text) > 65_536);
    assert.equal(JSON.parse(text).profiles.length, crowd.length);
  });
});

describe('requests that arrive slowly', () => {
  const body = JSON.stringify({ ident: WATCHER, prefixes: ['dddd'], watching: true });
  let s: Awaited<ReturnType<typeof start>>;
  let sockets: Socket[];
  beforeEach(() => {
    sockets = [];
  });
  afterEach(async () => {
    for (const socket of sockets) socket.destroy(); // close() would wait for them
    await s.close();
  });

  // Sends a call without the last character of its body. The reply collects in `heard`.
  const begin = () =>
    new Promise<{ socket: Socket; heard: () => string }>((resolve) => {
      let heard = '';
      const socket = connect(s.port, '127.0.0.1', () => {
        const head = `POST /v7/presence HTTP/1.1\r\nhost: x\r\nauthorization: Bearer ${BOB_SECRET}\r\ncontent-length: ${body.length}\r\n\r\n`;
        socket.write(head + body.slice(0, -1), () => resolve({ socket, heard: () => heard }));
      });
      sockets.push(socket);
      // A reset is an error to the socket.
      socket
        .on('error', () => {})
        .on('data', (data) => {
          heard += data;
        });
    });
  const closed = (socket: Socket) => socket.closed || new Promise((resolve) => socket.once('close', resolve));
  const finish = async ({ socket, heard }: Awaited<ReturnType<typeof begin>>) => {
    socket.write(body.slice(-1));
    await once(socket, 'data');
    assert.match(heard(), /^HTTP\/1.1 200 /);
  };

  it('gives up on one that is not there in time', async () => {
    s = await start({ requestMs: 200 });
    const { socket, heard } = await begin();
    await closed(socket);
    assert.match(heard(), /^HTTP\/1.1 408 /);
  });

  it('answers one that is slow but in time', async () => {
    s = await start({ requestMs: 2000 });
    const slow = await begin();
    await new Promise((resolve) => setTimeout(resolve, 300));
    await finish(slow);
  });

  it('takes a body that comes in many small pieces', async () => {
    s = await start({});
    const whole = JSON.stringify({ ident: WATCHER, prefixes: Array(200).fill('dddd'), watching: true });
    const socket = connect(s.port, '127.0.0.1').setNoDelay();
    sockets.push(socket);
    socket.write(`POST /v7/presence HTTP/1.1\r\nhost: x\r\nauthorization: Bearer ${BOB_SECRET}\r\ncontent-length: ${whole.length}\r\n\r\n`);
    for (const piece of whole.match(/.{1,3}/g)!) {
      socket.write(piece);
      await new Promise(setImmediate);
    }
    const [reply] = await once(socket, 'data');
    assert.match(String(reply), /^HTTP\/1.1 200 /);
  });

  it('drops the oldest when too many are on their way', async () => {
    s = await start({ maxBodies: 2 });
    const first = await begin();
    // A whole call, so that the server has surely seen the one before.
    assert.equal((await s.look(['dddd'])).status, 200);
    const second = await begin();
    // The next whole call is the third. Twice, because the first of them may overtake the one before.
    for (let i = 0; i < 2; i++) assert.equal((await s.look(['dddd'])).status, 200);
    await closed(first.socket);
    assert.equal(first.heard(), '');
    await finish(second);
  });
});

describe('clientKey', () => {
  it('keeps IPv4 and unwraps IPv4-mapped IPv6', () => {
    assert.equal(clientKey('192.0.2.1'), '192.0.2.1');
    assert.equal(clientKey('::ffff:192.0.2.1'), '192.0.2.1');
    assert.equal(clientKey('::FFFF:c000:0201'), '192.0.2.1');
  });

  it('reduces IPv6 to its /64', () => {
    assert.equal(clientKey('2001:0db8:85a3:0042:1000:8a2e:0370:7334'), '2001:db8:85a3:42::/64');
    assert.equal(clientKey('2001:db8::1'), '2001:db8:0:0::/64');
    assert.equal(clientKey('fe80::1:2:3:4'), 'fe80:0:0:0::/64');
    assert.equal(clientKey('::1'), '0:0:0:0::/64');
    assert.equal(clientKey('2001:db8:1:2:aaaa::1'), clientKey('2001:db8:1:2:bbbb:cccc:dddd:eeee'));
    assert.notEqual(clientKey('2001:db8:1:2::1'), clientKey('2001:db8:1:3::1'));
  });
});
