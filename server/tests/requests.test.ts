import assert from 'node:assert/strict';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { request, type Server, type ServerResponse } from 'node:http';
import { type AddressInfo, connect } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { after, before, describe, it } from 'node:test';
import { createServer } from '../server.ts';
import { ALICE_SECRET, type Reply } from './helpers.ts';

describe('unexpected requests', () => {
  let server: Server;
  let port: number;
  let dir: string;

  before(async () => {
    // A manifest that is not JSON makes repo.json fail the way a real bug would.
    dir = mkdtempSync(join(tmpdir(), 'bolla-broken-'));
    writeFileSync(join(dir, 'Bolla.json'), '{');
    server = createServer({ pluginDir: dir });
    await new Promise<void>((resolve) => server.listen(0, '127.0.0.1', resolve));
    port = (server.address() as AddressInfo).port;
  });
  after(async () => {
    await new Promise((resolve) => server.close(resolve));
    rmSync(dir, { recursive: true, force: true });
  });

  // fetch would normalise the path, so this sends it as written.
  const raw = (path: string) =>
    new Promise<Reply>((resolve, reject) => {
      request({ host: '127.0.0.1', port, path }, (res) => {
        let text = '';
        res.on('data', (chunk) => {
          text += chunk;
        });
        res.on('end', () => resolve({ status: res.statusCode!, body: JSON.parse(text) }));
      })
        .on('error', reject)
        .end();
    });

  it('answers 404 to a request target that is no URL, and logs nothing', async (t) => {
    const logged = t.mock.method(console, 'error', () => {});
    for (const path of ['//', 'http://', '//[', '/v7//']) {
      assert.deepEqual(await raw(path), { status: 404, body: { error: 'not found' } }, path);
    }
    assert.equal(logged.mock.callCount(), 0);
  });

  it('neither logs nor answers when the client hangs up mid-body', async (t) => {
    const logged = t.mock.method(console, 'error', () => {});
    let res: ServerResponse | undefined;
    const closed = new Promise((resolve) => server.once('connection', (socket) => socket.once('close', resolve)));
    const client = connect(port, '127.0.0.1', () => {
      client.write(`PUT /v7/profiles HTTP/1.1\r\nhost: x\r\nauthorization: Bearer ${ALICE_SECRET}\r\ncontent-length: 100\r\n\r\n{"name":`);
      // Hang up once the server has the headers and part of the body, i.e. once it is waiting for the rest.
      server.once('request', (req, response) => {
        res = response;
        req.once('data', () => client.destroy());
      });
    });
    await closed;
    // The handler's catch runs on the ticks and microtasks right after the close.
    await new Promise((resolve) => setImmediate(resolve));
    assert.equal(logged.mock.callCount(), 0);
    assert.equal(res?.headersSent, false);
  });

  it('still logs an unexpected error and answers 500', async (t) => {
    const logged = t.mock.method(console, 'error', () => {});
    assert.deepEqual(await raw('/plugin/repo.json'), { status: 500, body: { error: 'internal error' } });
    assert.equal(logged.mock.callCount(), 1);
    assert.ok(logged.mock.calls[0].arguments[0] instanceof SyntaxError);
  });
});
