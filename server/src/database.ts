import { createCipheriv, createDecipheriv, createHmac, hkdfSync, randomBytes } from 'node:crypto';
import { closeSync, existsSync, fsyncSync, openSync, readFileSync, renameSync, writeSync } from 'node:fs';
import { dirname } from 'node:path';
import { DatabaseSync } from 'node:sqlite';

export type Vault = ReturnType<typeof createVault>;

// Everything in the database that says who someone is, or that they wrote, goes through here. The key is in a file of its own,
// so the database alone, as in a copy that got out, tells nothing about anyone.
function createVault(key: Buffer) {
  const derive = (use: string) => Buffer.from(hkdfSync('sha256', key, '', `bolla ${use}`, 32));
  // An ident is exactly one AES block, encrypted by itself, so the bare block cipher (ECB) is right here: the same ident always
  // gets the same id, by which its rows are found again, and without the key an id cannot be matched to a name.
  const idKey = derive('idents');
  const encoder = createCipheriv('aes-256-ecb', idKey, null).setAutoPadding(false);
  const decoder = createDecipheriv('aes-256-ecb', idKey, null).setAutoPadding(false);
  const textKey = derive('texts');
  const codeKey = derive('discord');
  return {
    idOf: (ident: string) => encoder.update(Buffer.from(ident, 'hex')).toString('hex'),
    // Empty for a damaged one, which is nobody's. The decoder must not get it: it would keep a part of a block, and all it decrypts
    // after that would be wrong.
    identOf(id: string) {
      const block = Buffer.from(id, 'hex');
      return block.length === 16 ? decoder.update(block).toString('hex') : '';
    },
    // What is kept of the Discord account a character was registered with. A different one for each character, so that the codes don't tell
    // which belong to one person.
    codeOf: (account: string, ident: string) => createHmac('sha256', codeKey).update(`${account}:${ident}`).digest('hex'),
    // place: the row it belongs to. Moved to another one, it no longer opens.
    seal(value: string, place: string) {
      const nonce = randomBytes(12);
      const cipher = createCipheriv('aes-256-gcm', textKey, nonce).setAAD(Buffer.from(place));
      return Buffer.concat([nonce, cipher.update(value, 'utf8'), cipher.final(), cipher.getAuthTag()]);
    },
    open(sealed: Uint8Array, place: string) {
      const decipher = createDecipheriv('aes-256-gcm', textKey, sealed.subarray(0, 12), { authTagLength: 16 })
        .setAAD(Buffer.from(place))
        .setAuthTag(sealed.subarray(-16));
      return decipher.update(sealed.subarray(12, -16), undefined, 'utf8') + decipher.final('utf8');
    },
  };
}

export const keyPathFor = (dbPath: string) => `${dbPath.replace(/\.db$/, '')}.key`;

// null when there is none.
function readKey(path: string) {
  if (!existsSync(path)) return null;
  const key = readFileSync(path, 'utf8').trim();
  if (!/^[0-9a-f]{64}$/.test(key)) throw new Error(`${path} holds no key: it must be 64 characters of 0-9 and a-f`);
  return Buffer.from(key, 'hex');
}

// Whole or not there at all, and safely on the disk before anything is encrypted with it.
function createKey(path: string) {
  const key = randomBytes(32);
  const flushed = (name: string, flags: string, write?: (file: number) => void) => {
    const file = openSync(name, flags, 0o600);
    try {
      write?.(file);
      fsyncSync(file);
    } finally {
      closeSync(file);
    }
  };
  flushed(`${path}.new`, 'w', (file) => writeSync(file, `${key.toString('hex')}\n`));
  renameSync(`${path}.new`, path);
  if (process.platform !== 'win32') flushed(dirname(path), 'r'); // Windows cannot open a folder
  return key;
}

// Every change to the schema needs a new SCHEMA_VERSION, in server.ts, unless ADDED below can make it: read what it says there first.
// id and other are encrypted idents, person is the encrypted name and world of id.
// code is what codeOf makes of the Discord account: null for a character that was not registered with one. A ban keeps the one of the
// character it is for.
// A row in friends is one side's wish: alone it is a request, together with its mirror image a friendship. A request may be to
// someone without a profile, and outlives the profile of whom it is to: its sender must not notice either.
// requests is whom a player takes requests from (Askers in profiles.ts), near whether the two were near each other when it was sent. That is
// only kept while it is open.
// The triggers also fire for the cascades, so the other side hears of a deleted, expired or removed profile whichever
// process did it. social takes its values from the rev counter, so it never repeats one a client has seen.
const SCHEMA = `
  drop table if exists friends;
  drop table if exists blocks;
  drop table if exists bans;
  drop table if exists profiles;
  drop table if exists rev_counter;
  drop table if exists key_check;
  create table key_check (sealed blob not null);
  create table rev_counter (last integer not null);
  insert into rev_counter values (0);
  create table profiles (
    id text primary key,
    owner_hash text not null,
    rev integer not null,
    social integer not null,
    last_seen integer not null,
    hidden integer not null,
    body blob not null,
    code text,
    returned integer not null default 0,
    requests integer not null default 0
  );
  create table friends (
    id text not null references profiles on delete cascade,
    other text not null,
    person blob not null,
    near integer not null default 0,
    primary key (id, other)
  ) without rowid;
  create index friends_other on friends (other);
  create table blocks (
    id text not null references profiles on delete cascade,
    other text not null,
    primary key (id, other)
  ) without rowid;
  create table bans (id text primary key, code text) without rowid;
  create trigger profile_removed before delete on profiles begin
    delete from friends where other = old.id and exists (select 1 from friends mine where mine.id = old.id and mine.other = friends.id);
  end;
  create trigger friend_added after insert on friends begin
    update rev_counter set last = last + 1;
    update profiles set social = (select last from rev_counter) where id in (new.id, new.other);
  end;
  create trigger friend_removed after delete on friends begin
    update rev_counter set last = last + 1;
    update profiles set social = (select last from rev_counter) where id in (old.id, old.other);
  end;
  create trigger block_added after insert on blocks begin
    update rev_counter set last = last + 1;
    update profiles set social = (select last from rev_counter) where id = new.id;
  end;
  create trigger block_removed after delete on blocks begin
    update rev_counter set last = last + 1;
    update profiles set social = (select last from rev_counter) where id = old.id;
  end;`;

// What was added without a new SCHEMA_VERSION, so that nobody loses their friends over it: table, column. All of them are 0 in the rows from
// before, and the version before works with them as well, because it names the columns it uses.
const ADDED = [
  ['profiles', 'requests'],
  ['friends', 'near'],
];

function addColumns(db: DatabaseSync) {
  for (const [table, column] of ADDED) {
    if (db.prepare('select 1 from pragma_table_info(?) where name = ?').get(table, column)) continue;
    db.exec(`alter table ${table} add column ${column} integer not null default 0`);
  }
}

// Immediate, because the owner tools write from another process: what was read must still hold at the first write.
export function transaction<T>(db: DatabaseSync, run: () => T) {
  db.exec('begin immediate');
  try {
    const result = run();
    db.exec('commit');
    return result;
  } catch (error) {
    try {
      db.exec('rollback');
    } catch {
      // SQLite has rolled back by itself, as it does when the disk is full. What matters is the first error.
    }
    throw error;
  }
}

const schemaVersion = (db: DatabaseSync) => db.prepare('pragma user_version').get()!.user_version as number;

function connect(dbPath: string) {
  const db = new DatabaseSync(dbPath);
  // Otherwise what is deleted stays readable in the file until something else takes its place.
  db.exec('pragma busy_timeout = 5000; pragma secure_delete = on');
  return db;
}

function checkKey(db: DatabaseSync, vault: Vault, keyPath: string | null) {
  try {
    vault.open(db.prepare('select sealed from key_check').get()!.sealed as Uint8Array, 'key_check');
  } catch {
    throw new Error(
      `the key in ${keyPath} is not the one this database was encrypted with; put the right one back (server/README.md, The key)`,
    );
  }
}

// Returns the vault for what is in db. keyPath is null for a database in memory.
function prepareDatabase(db: DatabaseSync, keyPath: string | null, version: number) {
  const found = schemaVersion(db);
  const isOurs = found === version;
  let key = keyPath === null ? randomBytes(32) : readKey(keyPath);
  // Never a new key for a database that has one: that would look like a working server with everything lost.
  if (!key && isOurs)
    throw new Error(`${keyPath} is missing, and the database cannot be read without it; put it back (server/README.md, The key)`);
  key ??= createKey(keyPath!); // without a path there is a key already
  const vault = createVault(key);
  if (isOurs) {
    checkKey(db, vault, keyPath);
    transaction(db, () => addColumns(db));
  } else {
    transaction(db, () => {
      db.exec(`${SCHEMA} pragma user_version = ${version}`);
      db.prepare('insert into key_check values (?)').run(vault.seal('bolla', 'key_check'));
    });
    if (found !== 0) console.log(`the database had schema version ${found}, not ${version}: starting with an empty one`);
  }
  // Pages freed before secure_delete was on still hold what was on them.
  if ((db.prepare('pragma freelist_count').get()!.freelist_count as number) > 0) db.exec('vacuum');
  return vault;
}

// version: the SCHEMA_VERSION of the server.
export function openDatabase(dbPath: string, keyPath: string | null, version: number) {
  const db = connect(dbPath);
  try {
    return { db, vault: prepareDatabase(db, keyPath, version) };
  } catch (error) {
    db.close();
    throw error;
  }
}

// For the owner tools, next to the running service: never creates, converts or empties anything.
export function openExisting(dbPath: string, keyPath: string, version: number) {
  // Opening a wrong path would create an empty database there and report success.
  if (!existsSync(dbPath)) throw new Error(`no database at ${dbPath}; set DB_PATH to the one the service uses`);
  const db = connect(dbPath);
  try {
    if (schemaVersion(db) !== version) {
      throw new Error('the database is from another version of the server; restart the service first');
    }
    const key = readKey(keyPath);
    if (!key) throw new Error(`no key at ${keyPath}; set KEY_PATH to the one the service uses`);
    const vault = createVault(key);
    checkKey(db, vault, keyPath);
    return { db, vault };
  } catch (error) {
    db.close();
    throw error;
  }
}
