import type { DatabaseSync } from 'node:sqlite';
import { openExisting, transaction, type Vault } from './database.ts';
import { NEVER_PUBLISHED } from './profiles.ts';
import { CHARACTER_NAME, CLAIM_CODE, ID, identOf, parseProfile } from './validate.ts';

// Takes a character away from whoever published it and keeps it, with an empty profile, for the player whose claim code this is. Nobody
// else can publish or register it from here on, whatever key or Discord account they come with.
function give(db: DatabaseSync, vault: Vault, ident: string, code: string) {
  const id = vault.idOf(ident);
  if (db.prepare('select 1 from profiles where id = ? and owner_hash = ?').get(id, code))
    return `${ident} already belongs to this player, nothing changed`;
  const { changes } = db.prepare('delete from profiles where id = ?').run(id);
  const unbanned = db.prepare('delete from bans where id = ?').run(id).changes > 0;
  // They could publish without this, so it is more likely a mistyped name.
  if (!changes && !unbanned) return `${ident}: no profile stored and not banned, nothing changed. Check the name and the world`;
  const { last } = db.prepare('update rev_counter set last = last + 1 returning last').get()!;
  db.prepare('insert into profiles (id, owner_hash, rev, social, last_seen, hidden, body) values (?, ?, ?, ?, ?, 1, ?)').run(
    id,
    code,
    NEVER_PUBLISHED,
    last,
    Date.now(),
    vault.seal(JSON.stringify(parseProfile({})), id),
  );
  return `${ident}: ${changes ? 'profile removed, ' : ''}${unbanned ? 'unbanned, ' : ''}kept for the player with this code`;
}

// Runs on the server box, next to the running service. version: the SCHEMA_VERSION of the server.
export function ownerTool(dbPath: string, keyPath: string, version: number, command: string, target = '', code = '') {
  const [, name, world] = /^(.{1,32})@(\d{1,5})$/.exec(target) ?? [];
  const ident = name ? identOf(name, Number(world)) : target;
  // give takes the name alone: it is what the owner has checked, while an ident sent along with the code could be anyone's.
  const valid =
    command === 'give'
      ? CHARACTER_NAME.test(name ?? '') && Number(world) >= 1 && Number(world) <= 65_535 && CLAIM_CODE.test(code)
      : ['remove', 'ban', 'unban'].includes(command) && ID.test(ident) && !code;
  if (!valid)
    throw new Error(
      'usage: node server.ts remove|ban|unban <ident | "Name@WorldId">\n       node server.ts give "Name@WorldId" <claim code>',
    );
  const { db, vault } = openExisting(dbPath, keyPath, version);
  try {
    const id = vault.idOf(ident);
    return transaction(db, () => {
      if (command === 'unban') {
        const { changes } = db.prepare('delete from bans where id = ?').run(id);
        return changes ? `${ident} may publish again` : `${ident} was not banned`;
      }
      if (command === 'give') return give(db, vault, ident, code);
      // With the code of the Discord account, so that this person can't register another character.
      if (command === 'ban')
        db.prepare(
          `insert into bans (id, code) values ($id, (select code from profiles where id = $id))
           on conflict do update set code = coalesce(excluded.code, code)`,
        ).run({ $id: id });
      const { changes } = db.prepare('delete from profiles where id = ?').run(id);
      return `${ident}: ${changes ? 'profile removed' : 'no profile stored'}${command === 'ban' ? ', banned' : ''}`;
    });
  } finally {
    db.close();
  }
}
