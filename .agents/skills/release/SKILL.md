---
name: release
description: How to release a new version of Bolla to players. Use when the owner asks to release, ship or publish something, or when a pull request raises the version.
---

# Release Bolla

A release reaches every player, so go through all four steps. How it works, and what to do when it fails, is under [Operating](../../../server/README.md#operating).

## 1. Look at what goes out

A release takes everything on `main` since the last one, not only your pull request:

```
git fetch --tags origin main
git log --oneline "$(git describe --tags --abbrev=0 origin/main)"..origin/main
```

Go through all of those changes and your own. Does one of them:

- raise `SCHEMA_VERSION`, or change the database so that the previous version can't read it?
- touch something under "What the box relies on" in Operating?
- change what plugin and server send each other?
- change what is sent or stored, while `Bolla/Ui/PrivacyText.cs` or `server/privacy.html` still says something else? Fix that first.

## 2. Tell the owner

In a few lines: what changes for players, each yes from the list above and what it means, and what to check in the game, because you can't run it.

Go on only if the owner asked for this release. If the list has a yes, wait for their answer to that too.

## 3. Release

- Raise the third number of `<Version>` in `Bolla/Bolla.csproj`: `0.2.113.0` becomes `0.2.114.0`. Compare it with the newest tag right before the merge. If that version is already out, CI stays green and releases nothing.
- Players read the titles of the pull requests in the release notes, so say in yours what changes for them.
- Merge once `build` is green.

## 4. Check that it arrived

About 10 minutes after the merge:

- CI on `main` is green, and the [release](https://github.com/doatech/bolla/releases) has `latest.zip` and `Bolla.json`.
- `https://bolla.dev/plugin/repo.json` has the new `AssemblyVersion`.
- `https://bolla.dev/healthz` answers `{"ok":true}`.

If so, set the issues that came with it to `Done` and tell the owner. If not, tell the owner what you see and leave the live server alone.
