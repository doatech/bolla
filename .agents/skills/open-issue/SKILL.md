---
name: open-issue
description: How to write and open a GitHub issue for Bolla. Use whenever you open, rewrite or split an issue, ticket, bug report or feature request in this repository.
---

# Open an issue

Write for a person who plays the game and doesn't read code. They should understand the issue in half a minute. An agent can look up the rest in the code.

## Before you write

- Search open and closed issues. If one already covers it, update that one instead.
- One issue per problem or wish. Split a list of unrelated things.
- If you can't tell what the person wants, ask them. Don't fill the gap with requirements they never gave.

## Title

Say what is wrong or what should change, in plain words: "Bubble jumps to the side while running". No `feat:` or `fix:` prefix, no code names.

## Text

```
What happens now, or what is missing, and why it matters. One to three sentences.

What should happen instead. One or two sentences.

**Done when**

- Something you can see or try in the game.
- Two to four of these.
```

- For a bug, add how to make it happen and the plugin version, if known.
- If a choice is still open, add **To decide** with the options and your suggestion.
- A big task may have a **To do** checklist.
- If you already know where in the code it is, or about a trap, add one or two lines at the end under **For the developer**. Never guess a cause and write it as fact.

Leave out empty sections. Say everything once: "Done when" is for checking, not for repeating the text above. Most issues fit in 150 words. If yours is much longer, split or cut it.

## Example

> **Remove the white background behind status icons**
>
> The status icons on the hover card have a white circle behind them. Show only the icon, directly on the card.
>
> **Done when**
>
> - No status icon has a background, AFK and all others.
> - The icons keep their look, size and position.

## Opening it

- Set GitHub's issue type:
  - `Bug`: something doesn't work as it should.
  - `Feature`: something new or changed for players.
  - `Task`: work players don't see, or a decision.
- Labels only for what the type can't say, such as `question` for a decision. Never `bug` or `enhancement`. No milestone.
- Link related issues with `#12`, and only if they help the reader.
- If there is a screenshot and your tool can't upload it, ask the person to paste it into the issue.
- No passwords, server details, private addresses or names of other players. Everyone can read the issues.

Use whatever GitHub access you have. With the GitHub CLI, write the text to a file outside the repo, then:

```
gh api repos/{owner}/{repo}/issues -f title="…" -F body=@/path/to/issue.md -f type=Bug
```

Give the person the link. If you can't open issues yourself, give them the title, the text and the type.
