import assert from 'node:assert/strict';
import { mkdtempSync, rmSync, utimesSync, writeFileSync } from 'node:fs';
import { request, type Server } from 'node:http';
import type { AddressInfo } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { after, before, describe, it } from 'node:test';
import { createServer } from '../server.ts';

describe('plugin repository', () => {
  const zip = Buffer.from([0x50, 0x4b, 0x03, 0x04, 0x00, 0xff]);
  const icon = Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x00, 0xff]);
  let dir: string;
  let server: Server;
  let base: string;

  before(async () => {
    dir = mkdtempSync(join(tmpdir(), 'bolla-plugin-'));
    writeFileSync(join(dir, 'Bolla.json'), JSON.stringify({ InternalName: 'Bolla', Name: 'Bolla', AssemblyVersion: '1.2.3.4' }));
    writeFileSync(join(dir, 'latest.zip'), zip);
    writeFileSync(join(dir, 'icon.png'), icon);
    utimesSync(join(dir, 'latest.zip'), 1_700_000_000, 1_700_000_000);
    server = createServer({ pluginDir: dir, publicUrl: 'https://bolla.example/' });
    await new Promise<void>((resolve) => server.listen(0, '127.0.0.1', resolve));
    base = `http://127.0.0.1:${(server.address() as AddressInfo).port}`;
  });
  after(async () => {
    await new Promise((resolve) => server.close(resolve));
    rmSync(dir, { recursive: true, force: true });
  });

  it('lists the release with download links on the public URL', async () => {
    const response = await fetch(`${base}/plugin/repo.json`);
    assert.equal(response.status, 200);
    assert.equal(response.headers.get('content-type'), 'application/json');
    const link = 'https://bolla.example/plugin/latest.zip';
    assert.deepEqual(await response.json(), [
      {
        InternalName: 'Bolla',
        Name: 'Bolla',
        AssemblyVersion: '1.2.3.4',
        DownloadLinkInstall: link,
        DownloadLinkUpdate: link,
        DownloadLinkTesting: link,
        LastUpdate: 1_700_000_000,
      },
    ]);
  });

  it('serves the privacy policy as a page', async () => {
    const response = await fetch(`${base}/privacy`);
    assert.equal(response.status, 200);
    assert.equal(response.headers.get('content-type'), 'text/html; charset=utf-8');
    assert.match(await response.text(), /<h1>Privacy policy for Bolla<\/h1>/);
  });

  it('answers a link checker, which asks for the privacy policy without its text', async () => {
    const response = await fetch(`${base}/privacy`, { method: 'HEAD' });
    assert.equal(response.status, 200);
    assert.equal(response.headers.get('content-type'), 'text/html; charset=utf-8');
    assert.equal(await response.text(), '');
  });

  it('sends whoever asks for /discord on to the invite', async () => {
    for (const method of ['GET', 'HEAD']) {
      const response = await fetch(`${base}/discord`, { method, redirect: 'manual' });
      assert.equal(response.status, 302);
      assert.match(response.headers.get('location')!, /^https:\/\/discord\.gg\/\w+$/);
    }
    assert.equal((await fetch(`${base}/discord/`, { redirect: 'manual' })).status, 404);
  });

  it('serves the zip', async () => {
    const response = await fetch(`${base}/plugin/latest.zip`);
    assert.equal(response.status, 200);
    assert.equal(response.headers.get('content-type'), 'application/zip');
    assert.deepEqual(Buffer.from(await response.arrayBuffer()), zip);
  });

  it('serves it under that one address only', async () => {
    // Not with fetch, which would tidy them up.
    const status = (path: string) =>
      new Promise((resolve, reject) => {
        request(base, { path }, (res) => {
          res.resume();
          resolve(res.statusCode);
        })
          .on('error', reject)
          .end();
      });
    for (const path of ['/plugin/latest.zip/', '//x/plugin/latest.zip', '/plugin//latest.zip', '/a%2fb/../plugin/latest.zip'])
      assert.equal(await status(path), 404, path);
    assert.equal(await status('/plugin/latest.zip?x'), 200);
  });

  it('serves the icon', async () => {
    const response = await fetch(`${base}/plugin/icon.png`);
    assert.equal(response.status, 200);
    assert.equal(response.headers.get('content-type'), 'image/png');
    assert.deepEqual(Buffer.from(await response.arrayBuffer()), icon);
  });

  it('tells browsers not to sniff the content type', async () => {
    for (const path of ['/plugin/latest.zip', '/plugin/icon.png', '/plugin/repo.json', '/healthz', '/nowhere']) {
      assert.equal((await fetch(base + path)).headers.get('x-content-type-options'), 'nosniff');
    }
  });

  it('serves a new release without a restart', async () => {
    const newer = Buffer.from([0x50, 0x4b, 0x03, 0x04, 0x00, 0xfe]); // as long as the one before
    writeFileSync(join(dir, 'latest.zip'), newer);
    const response = await fetch(`${base}/plugin/latest.zip`);
    assert.deepEqual(Buffer.from(await response.arrayBuffer()), newer);
  });

  it('answers 404 when a file is missing', async () => {
    rmSync(join(dir, 'latest.zip'));
    rmSync(join(dir, 'icon.png'));
    for (const path of ['/plugin/repo.json', '/plugin/latest.zip', '/plugin/icon.png']) {
      const response = await fetch(base + path);
      assert.equal(response.status, 404);
      assert.equal(response.headers.get('content-type'), 'application/json');
      assert.ok((await response.json()).error);
    }
    assert.equal((await fetch(`${base}/plugin/Bolla.json`)).status, 404);
  });
});
