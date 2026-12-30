import assert from 'node:assert/strict';
import { DatabaseSync } from 'node:sqlite';
import { describe, it } from 'node:test';
import { transaction } from '../src/database.ts';

describe('transaction', () => {
  it('reports why it failed when SQLite has already rolled back', () => {
    const db = new DatabaseSync(':memory:');
    db.exec('create table t (body blob); pragma max_page_count = 3');
    const fill = () => {
      for (let i = 0; i < 10; i++) db.prepare('insert into t values (?)').run(Buffer.alloc(4000));
    };
    assert.throws(() => transaction(db, fill), /disk is full/);
    assert.equal(
      transaction(db, () => db.prepare('select count(*) as n from t').get()!.n),
      0,
    );
    db.close();
  });
});
