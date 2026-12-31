---
name: open-issue
description: How to write and open a GitHub issue for Bolla. Use whenever you open, rewrite or split an issue, bug report or feature request in this repository.
---

# Open an issue

Players read the issues too. Someone who plays the game but doesn't read code should understand yours in half a minute.

## Before you write

- **Security problems and reports about a player never go in an issue.** Tell the owner, or write to bolla@sent.com.
- Search open and closed issues. If one already covers it, add what is new there.
- One problem or wish per issue.
- If you can't tell what is wanted, ask. Don't make up requirements.

## Write it

**Title:** what is wrong or what should change, in plain words. No `feat:` or `fix:`, no code names.

**Text:** what happens now and why it matters, then what should happen instead, then how to check it:

> **Remove the white background behind status icons**
>
> The status icons on the hover card have a white circle behind them. Show only the icon, directly on the card.
>
> **Done when**
>
> - No status icon has a background, AFK and all others.
> - The icons keep their look, size and position.

Add only what applies:

- For a bug: how to make it happen, and the Bolla version.
- **To decide:** a choice that is still open, with the options and your suggestion.
- **For the developer**, always last: what the code doesn't show, such as a trap or a limit. Mark a guess as a guess.

Say everything once, and stay under 150 words before the developer part. If it gets longer, cut or split it.

**Leave out**, also in screenshots: names of characters and players, what someone said in private, links that only the owner can open, passwords and server details. Editing doesn't help afterwards, because GitHub shows older versions.

## Open it

Write the text to a file outside the repo, then:

```
gh api repos/doatech/bolla/issues -f title="…" -F body=@/path/to/issue.md -f type=Bug -f status=Todo
```

- **Type:** `Bug` if something doesn't work as it should, `Feature` if players get something new or different, `Task` for the rest.
- **Status:** `Todo` if it can be built as written, `Backlog` if something is still open.
- **Labels:** only for what type and status don't say, such as `question`.

Give the person the link. If you can't open it, give them the title, text and type.
