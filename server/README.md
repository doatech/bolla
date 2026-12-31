# Bolla profile server

The small HTTP server the Bolla plugin talks to. Players who share publish a profile and report that they are online; with it they send the prefixes (first four hex characters of the ident) of the players around them, and get back those who are online and have them around as well. Nobody else learns who is online, except friends: see [Who is online](#who-is-online). The server is not told where anyone is.

- **Stored** in one SQLite file, [encrypted](#the-key): profiles, friends, requests and blocks, a hash of each owner's token, and one code for each character that is [registered with Discord](#registering-with-discord). A character name is stored only with a friend request and its friendship.
- **In memory only,** and gone on restart: [who is online](#who-is-online), with the prefixes around them and, for friends, the job and state, and the open [live connections](#live-connection) with the client address.
- **Plugin releases:** it also serves the plugin of the newest release from `dist/` as a Dalamud custom plugin repository. Anyone with the URL can install the plugin.
- TypeScript, which Node runs as it is: no build step and nothing to install. Only the type check needs `npm`.

| File | What is in it |
| --- | --- |
| `server.ts` | Start reading here: starting up and the routes |
| `message.ts` | The message all players see at the bottom of the window |
| `src/profiles.ts` | Profiles, friends and blocks, and who may see what |
| `src/presence.ts` | Who is online, and who is near whom |
| `src/live.ts` | The connections over which players are told to look again |
| `src/database.ts` | The tables, the encryption and the key |
| `src/discord.ts` | Asks Discord whose account it is |
| `src/limits.ts` | Limits per client address |
| `src/validate.ts` | Checks on everything a client sends |
| `src/stats.ts` | The totals the owner can look at |
| `src/log.ts` | Logs unexpected errors and counts them |
| `src/owner.ts` | The owner's `remove`, `ban`, `unban` and `give` |
| `tests/` | The tests, one file for each topic; what they share is in `helpers.ts` |

## Run locally

Needs Node 22.18 or newer (it runs TypeScript without a flag from there). No `npm install`.

From the repo root:

```
node server/server.ts
```

It listens on `http://127.0.0.1:8787`. To test against it, choose "Local test server" in the plugin's settings, under Privacy. Only a Debug build offers it, and only at that address; the default is the deployed server. The servers to choose from are in `Bolla/Core/BollaServer.cs`. Stop it with Ctrl+C.

| Env var | Default | Meaning |
| --- | --- | --- |
| `HOST` | `127.0.0.1` | Address to bind. |
| `PORT` | `8787` | Port to listen on. |
| `DB_PATH` | `server/data/profiles.db` | SQLite file. Its directory is created if missing. `server/data/` is gitignored; delete it to start fresh. |
| `KEY_PATH` | `DB_PATH` with `.key` instead of `.db` | File with the key the database is encrypted with. Created if missing, unless the database already needs one. |
| `MAX_PROFILES` | `20000` | Most profiles stored at once. |
| `REQUIRE_DISCORD` | `1` | `0` lets characters be shared without Discord, for when Discord is down for long. Anyone can then publish a character that nobody has yet, as its first. |
| `NEW_PROFILES_PER_DAY` | `20` | Most new idents one client address (an IPv4 address or an IPv6 /64) may register or publish per UTC day; an IPv6 /48 may publish 5 times as many across its /64s. |
| `PROFILE_TTL_DAYS` | `60` | Profiles not seen for this many days are removed. |
| `PUBLIC_URL` | `http://<HOST>:<PORT>` | Base URL the plugin repository's download links point at. Set it to the public HTTPS URL when deployed. |
| `PLUGIN_DIR` | `dist/` in the repo | Folder holding the plugin release (`Bolla.json`, `latest.zip`, `icon.png`). |

Setting them (bash, then PowerShell):

```
PORT=8788 DB_PATH=/tmp/bolla.db node server/server.ts
```
```
$env:PORT = "8788"; node server\server.ts
```

### Tests

The commands are in [AGENTS.md](../AGENTS.md#build-and-test). Run `node --test` from inside `server/`: `node --test server/` from the repo root fails on Node 22, but `node --test server/tests/live.test.ts` runs a single file from there. Node ignores the types, so only `npx tsc` finds mistakes in them.

## API

All responses are JSON (`cache-control: no-store`) except the plugin zip and icon; errors are `{"error": "..."}`. Three have a `reason` as well: `taken` when the ident belongs to another token, `discord` when the character has to be registered first, `discordDown` when Discord couldn't be asked, or too many registrations are waiting. Request bodies are read as JSON whatever the content type, and capped at 49152 bytes.

Every call under `/v7/` has the character it is for in its body, as `ident`, also with `DELETE`. Addresses hold no ident, because they end up in logs.

- `ident`: exactly 32 lowercase hex characters. A prefix is exactly 4 lowercase hex characters.
- Token: `Authorization: Bearer <token>`, 32-128 characters of `A-Z a-z 0-9 _ -`. The plugin derives it per server and character from its secret; the server only compares hashes. The token that registered an ident owns it.

| Call | Auth | Success | Errors |
| --- | --- | --- | --- |
| `GET /healthz` | none | 200 `{ok: true}` | |
| `GET /plugin/repo.json` | none | 200: a Dalamud custom plugin repository, a list with one entry: the fields of `PLUGIN_DIR/Bolla.json`, plus `DownloadLinkInstall`, `DownloadLinkUpdate` and `DownloadLinkTesting` (all `<PUBLIC_URL>/plugin/latest.zip`) and `LastUpdate` (the zip's modification time, Unix seconds). | 404 if either file is missing |
| `GET /plugin/latest.zip` | none | 200 `PLUGIN_DIR/latest.zip` as `application/zip` | 404 if missing |
| `GET /plugin/icon.png` | none | 200 `PLUGIN_DIR/icon.png` as `image/png`, the picture in the plugin installer: `IconUrl` in the manifest | 404 if missing |
| `POST /v7/register` body: `{ident, access}` | token | 204. `access` is a Discord access token of the player for the application "Bolla". From then on `ident` belongs to this token and this Discord account. See [Registering with Discord](#registering-with-discord). | 400, 401, 403 (another account has it, a ban, Discord doesn't confirm the access, or a limit), 413, 503 (Discord can't be asked), 507 (server full; new idents only) |
| `PUT /v7/profiles` body: `{ident, ...profile}`, and optionally `blocked: [ident]` (0-500) and `seen: true` | token; owner | 200 `{rev}`. `rev` is an integer from one server-wide counter: it goes up on every change and is never reused, also not after a delete, for another ident, or after restoring a backup or deleting the database (on start the counter is raised to at least the current time in milliseconds). Clients must not assume steps of 1. Publishing a profile identical to the stored one (after the normalising below) keeps the stored profile and its `rev`; it only counts as seen (see Limits). `blocked` is used only when the server has no profile for the ident, or one that was never published: these players are blocked in the same step. Otherwise it is ignored, and the server's own list stays. When the character came from another token with a published profile, the answer is 200 `{returned: profile}` with that one and nothing is stored, until a call says `seen: true`. | 400, 401, 403 (not registered for this token, banned by the server owner), 413; without `REQUIRE_DISCORD` also 403 for another owner or too many new profiles from this network today, and 507 (server full; new idents only) |
| `POST /v7/profiles` body: `{ident, idents, prefixes}` | token; owner of `ident`, or as with `watching` below | 200 `{profiles: [{ident, rev, profile}]}`, as `ident` may see them. 1-100 idents (duplicates count, then are ignored), `ident` itself allowed. `prefixes` as in a presence call. All that are neither a friend nor near are left out, see [Looking up profiles](#looking-up-profiles). | 400, 401, 403, 413 |
| `POST /v7/unshare` body: `{ident}` | token | 200 `{stored}`: whether anything is still stored for the caller. For a player who turns sharing off: the profile is replaced with an empty one that nobody gets, the player is offline for everyone whatever their presence calls say, and friendships, requests, blocks and the registration stay. Friends get an empty profile with `notShared: true` for them from `POST /v7/profiles`, because their plugins have the one from before; for everyone else it is as if there was none. The next `PUT /v7/profiles` ends it. `false`, and nothing happens, if the profile is someone else's or does not exist; one that was registered but never published is deleted. | 400, 401 |
| `DELETE /v7/profiles` body: `{ident}` | token | 200 `{deleted}`: whether anything was stored for the caller. `false`, and nothing happens, if the profile is someone else's or does not exist. Deletes everything stored for the ident: profile, registration, presence, friendships, its own requests and its own blocks. Requests to it stay, and show again if it comes back. | 400, 401 |
| `POST /v7/presence` body: `{ident, prefixes, watching?, invisible?, job?, state?, requests?}` | token; owner of `ident` | 200 `{members: [{ident, rev}], ttl: 30, social, shared, friends: [{ident, rev, job, state}]}`. `shared` is `false` after `unshare`, and then `ident` is not shown online whatever it sends; a plugin that wants it otherwise publishes or unshares again. Marks `ident` online for 30 s with `prefixes` around it (0-256 of them; duplicates count, then are ignored). `members` are the players near each other, see [Who is online](#who-is-online), and `ident` itself. At most 2000 are returned, always the same ones: `ident`, then prefixes in sorted order, then in the order they came online. With `watching: true`, for someone who does not share, nothing is stored, `ident` needs no profile (403 if it has someone else's), and the reply has only `members` and `ttl`. While there is a message to everyone (see [Operating](#operating)), every reply also has it: `message: {type, title, body}`. | 400, 401, 403 (`watching` only), 409, 413 |
| `DELETE /v7/presence` body: `{ident}` | token | 204; does nothing if the profile is someone else's | 400, 401 |
| `GET` or `HEAD /privacy` | none | 200 `privacy.html`, the privacy policy that Discord asks for; the plugin and the Discord application link to it | |
| `GET` or `HEAD /discord` | none | 302 to the invite of Bolla's Discord server, a short address to pass on. The plugin has the invite itself (`Bolla/Ui/SettingsPane.cs`), so change both. | |
| `POST /v7/live` body: `{ident}` | token; owner | 200 `text/event-stream` that stays open, see [Live connection](#live-connection) | 400, 401, 409, 429 (too many of them) |
| `POST /v7/social` body: `{ident, worlds?}` | token; owner | 200 `{social, friends: [{ident, name, world, rev}], incoming: [{ident, name, world}], outgoing: [ident], blocked: [ident]}`. `incoming` has only requests the player takes, see [Friend requests](#friend-requests). | 400, 401, 409 |
| `PUT /v7/friends` body: `{ident, other, name, world, prefixes?}` | token; owner of `ident` | 200 `{state}`: `"pending"`, or `"friends"` if `other` had already asked. Also `"pending"` when `other` has no profile, has blocked `ident` or doesn't take requests from them; they see the request if that changes. `prefixes` as in a presence call, or without them what the last of those said; see [Friend requests](#friend-requests). Repeating it changes nothing. | 400, 401, 403 (a limit), 409, 413 |
| `DELETE /v7/friends` body: `{ident, other}` | token; owner of `ident` | 204, also if there was nothing. Ends a friendship, declines or cancels a request. | 400, 401, 409 |
| `PUT /v7/blocks` body: `{ident, other}` | token; owner of `ident` | 204, whether or not `other` exists. Also ends a friendship and requests in both directions. | 400, 401, 403 (the limit), 409 |
| `DELETE /v7/blocks` body: `{ident, other}` | token; owner of `ident` | 204, also if there was no block | 400, 401, 409 |

Anything else is 404. Every route, `/healthz` included, can return 429. 409 means that the caller has published no profile for `ident` (registering it is not enough), and is the same when someone else has: publish one first. `other` being your own ident is 400.

- `invisible: true`: not online at all, from now on, but still gets the full reply. It defaults to `false` and must be sent with every heartbeat.
- `job` (0-255, default 0) and `state` (`online`, `away`, `busy`, `party`, `rp` or `camera`, default `online`) go to friends only. `friends` in the reply holds only friends who are online.
- `requests` is whom `ident` takes friend requests from: `everyone` (default), `near` or `nobody`. It is stored, and must be sent with every heartbeat, also after `unshare`.
- `social` changes whenever anything `POST /v7/social` returns changes, except the friends' `rev`. Compare it for "different", not "greater".
- `name` and `world` (home world id, 1-65535) must be the caller's own: `ident` has to be the first 32 hex characters of `sha256("ident:" + name + "@" + world)`. `name` must be one a character can have: 3-31 characters, two parts with one space between them, only `A-Z a-z ' - .`.
- A profile keeps its `rev` when a friendship begins or ends, although the viewer may now see more or less of it. A client has to download it again then.

### Registering with Discord

Nothing proves who plays a character: the server only gets a hash of a name. So whoever comes first has it, but only with a Discord account, and that account is how they get it back later.

1. The plugin publishes a profile, and gets 403 with `reason: "discord"` when the token doesn't own a registered character.
2. It sends `POST /v7/register` with a fresh access token of the player's Discord account. The scope is `identify`, so all it opens is the account's ID, name, picture, banner and a few other details such as the language, but no email address, messages, friends or servers.
3. The server asks `GET https://discord.com/api/v10/oauth2/@me` with it, and checks that it was given to the application "Bolla" and whose it is. It uses the account's ID and nothing else of the answer.
4. It stores a code: an HMAC of the account's ID and the ident, made with a key derived from [the key](#the-key). Neither the access token nor the ID, a name or a picture is stored or logged.

So the codes don't say whose they are, and don't show which of them belong to one person. Whoever has the key and a Discord ID can check whether the two fit; the server does that itself for bans and to count an account's characters. A Discord picture in a profile has such an ID in its link.

- **Another PC:** the same account gets the character with its friends and blocks, whatever the token. The one before is out until it registers again. The first `PUT /v7/profiles` from there doesn't replace the profile, but returns it (`returned`), so the plugin can take it over. It then publishes with `seen: true`, and only that overwrites anything. The server remembers this, so a lost answer or a crash in between costs no profile. Whoever gets into someone's Discord account can do the same.
- **Another account** gets 403 with `reason: "taken"`. The owner itself may change to another account.
- **A ban** keeps the code. For each banned character the server checks whether this account had it, so the same person can't register any other. A character that was banned while it had no profile has no code, and only that one is banned.
- **Limits:** 40 calls per hour for each client address (`signInsPerHour`). Of calls that Discord refuses, 5 per hour for each address and 4500 for all together, because Discord shuts out an address that sends 10,000 refused requests in 10 minutes, and those of two hours can come within minutes. One that Discord has not answered yet counts as refused. An account can have 100 characters: when one comes to it, new or from another account, the server asks for each stored code whether it is this account's, as for a ban. Those counts run one after the other, and with 50 waiting a further registration gets 503 with `reason: "discordDown"`, on which the plugin tries again by itself. New idents count for `NEW_PROFILES_PER_DAY`.
- **When Discord is down,** registered characters go on as always. Only registering has to wait. `REQUIRE_DISCORD=0` lifts the need for it.

### Who is online

A player is in the `members` of another one only when both have the other around them. The server checks three things:

- The asking player's list has the prefix of the member's ident.
- The member's own list, the latest or the one before if that was sent less than 30 s ago, has the prefix of the asking player's ident.
- The asking player's list has at least a quarter (rounded down) of the others on that list of the member's. In a crowd it can be fewer: a quarter of the asking player's own list, but at least eight. One player's game may show 100 characters and the other's only 20, and 24 of the 100 could never be among those.

The third is there because nothing proves that a caller is the character it says it is, when that character has no profile. Without it, someone could claim to be a character who always stands at the same spot, and learn when the member is there.

So a name is not enough to learn whether someone is online. `friends` in the reply is the other way to know, and `invisible` controls that.

What stays possible: nothing proves to the server which character is asking. So with a changed plugin, someone who knows a character next to the member, and enough of the others around them, can pretend to be near. That tells them that the member is online and with that character, and shows them the profile as players nearby see it, also after a block. The more players are around, the more of them have to be right. "Friends only" helps against it, and one address can claim at most 20 different characters without a profile per hour (`watchersPerHour`).

### Friend requests

A player takes them from `everyone`, from players `near` them or from `nobody` (`requests` in a presence call). What they don't take isn't in their `incoming`, and no event says that it came. It is kept all the same, and shows once they choose otherwise. For the sender, nothing is different: the answer is `pending`, and the request stays in `outgoing` like one that is never answered. When the other player asks as well, it becomes a friendship, whatever they chose.

- **Near** means at the moment the request is sent, and that the sender would find the player in `members` with the same `prefixes`, see [Who is online](#who-is-online). So nobody is near a player who is `invisible` or doesn't share, but an `invisible` sender can be. A changed plugin can claim to be near, as it can there.
- **Stored** is one bit for each open request: near or not. It is cleared when it becomes a friendship.
- **Only 100 are returned,** those from nearby first. `worlds` in `POST /v7/social` is a list of at most 2000 home world ids: requests from any other are left out. The server doesn't know the game's worlds, so someone could fill the list with characters of made-up ones, which the plugin doesn't show and the player so couldn't decline.

### Live connection

Clients poll, and that is all they need. `POST /v7/live` only makes it faster: an event on it (a line `data:`, always empty) means that the next presence call has something new. It never says what or about whom. A comment line (`:`) comes every 20 seconds, so that both sides notice a dead connection.

An event is sent only for something the player gets to see at that moment: someone near who appears, leaves or changes their profile, a friend who comes online, goes offline or changes profile, job or state, and a friend request or its acceptance. By the time it arrives, that can be over again. Never about someone behind a block in either direction, about a profile for friends only to anyone else, or about someone who is `invisible`. Someone who disappears by a block or the end of a friendship does so with an event as well, as in every other case, or its absence would tell which it was. Who is `invisible` gets events about friends only, because the server does not hold whom they have around them, and who is only `watching` can't have a connection.

- It does not make a player online, and closing it does not make them offline. Only presence calls do.
- One for each ident; a new one ends the one before. At most 20 for each client address (an IPv6 /48 may have 5 times as many) and 5000 in all. Past that it is 429, and the client goes on polling.
- At least 3 seconds between two events, each put off by up to half a second at random so that a crowd does not call all at once, and what a presence call has answered meanwhile is not sent any more.
- It ends when the profile is deleted or the ident belongs to another token, within 20 seconds when the owner did that with the tools.
- Behind Caddy it needs no setting: `text/event-stream` is passed on without delay, and a reload keeps it open. Only stopping Caddy waits for these connections until systemd's stop timeout, unless its config sets a `grace_period`.

### Looking up profiles

A profile goes only to its owner, to friends, and to players near each other: those the `members` of a presence call with the same `ident` and `prefixes` would list. For anyone else every answer is the same as for an ident without a profile, whatever the reason: not near, offline, for friends only, or a block. That includes friend requests.

These calls have to tell a caller that an ident is someone else's (403), and so that it has a profile, because the first to register an ident owns it and nothing proves who plays the character: registering it, which also tells of a ban (publishing a profile for it, without `REQUIRE_DISCORD`), and looking on as it without sharing. Both are limited per client address, and past the limit the answer no longer depends on whether there is a profile:

- `NEW_PROFILES_PER_DAY` different idents per UTC day for one that is not the caller's yet. Those that were free have a profile afterwards.
- 20 different idents per hour for looking on (`watchersPerHour`), in fixed one-hour windows.

The same ones again are free. Both are kept in memory only. An IPv6 /64 counts as one address, and its /48 may have 5 times as many.

A friend request does not tell whether the other player has a profile, but what they do with it does: it becomes a friendship, or it is gone from `outgoing` when they decline it or block the sender.

### Who sees what

The viewer is the `ident` a request is made for. This is about what is shown to those who may look at all, see above.

- The owner sees everything, including `friendsOnly`, of the profile and of each link, `hiddenFrom` and `audience`; nobody else ever gets those.
- With a block in either direction, each is missing for the other as if the profile did not exist, and a friend request gets the same answer as for an unknown ident.
- A profile with `audience: "friends"` exists for friends only. Someone who already knows the ident can still send a friend request.
- Fields named in `friendsOnly` are missing for everyone but friends. A link with `friendsOnly` is missing from `links` for them.
- It is missing as well for those named in the `hiddenFrom` of a link, friends or not. The answer doesn't tell that a link was left out: without any other, `links` is missing too. `rev` does go up with every change, also of what the viewer doesn't get.

### Profile fields

Unknown fields are dropped; text is trimmed; control characters and text that is not well-formed (lone UTF-16 surrogates, e.g. an escaped `\ud800`) are rejected (newlines are allowed in `bio` only).

| Field | Type | Limits | Default |
| --- | --- | --- | --- |
| `name` | text | 0-32 chars | `""` |
| `status` | text | 0-80 chars | `""` |
| `bio` | text | 0-500 chars, multi-line (`\r\n` becomes `\n`) | `""` |
| `tags` | list of text | at most 8, each 1-24 chars | `[]` |
| `color` | integer | 0-16777215 (`0xRRGGBB`) | 5793266 (`0x5865F2`) |
| `icon` | integer | 0-999999 (game icon id) | 0 |

These are all optional; `null` or empty means not set, and a field that is not set is left out of what is stored and served.

| Field | Type | Limits |
| --- | --- | --- |
| `background`, `backgroundEnd`, `panel`, `text`, `bubble`, `glow`, `nameColor`, `patternColour` | integer | 0-16777215 (`0xRRGGBB`) |
| `noBubbleStatus` | `true` | the plugins of others leave the status out of the bubble above this player. They still get it, for the preview and the profile. `false` is not stored |
| `avatar`, `banner` | text | a link to a Discord avatar or banner or a picture on Postimages, in exactly one of the forms in `PICTURES` in `src/validate.ts` |
| `avatarFrame`, `bannerFrame` | `{zoom, x, y}` | integers, which part of the picture shows: zoom 100-300 percent of the smallest size that fills the frame; x and y 0-1000, from the picture's left or top end to the other. Not set: `{100, 500, 500}`, the middle. Left out without the picture |
| `pattern` | text | what is behind the text of the opened bubble, 1-16 of `a-z`. Which ones there are is up to the plugin, which shows nothing for one it doesn't know |
| `patternInBubbleColour`, `shortBubble`, `cropBottom` | `true` | for a pattern that fills the bubble: it has shades of `patternColour` instead of its own colours; the bubble is only as high as its text, so the pattern's top is cut off, or its bottom with `cropBottom`. `false` is not stored |
| `fc` | `{name, crest?}` | name 1-32 chars; crest 16 lowercase hex digits |
| `links` | list of `{kind, handle, name?, friendsOnly?, hiddenFrom?, noButton?}` | at most 8; kind 1-16 of `a-z`; handle 1-64 of `A-Z a-z 0-9 _ . -`, not starting with `.` or `-`, except that one of kind `discord` may start with a single `.`, and that of kind `other` is an address of at most 200 characters, in exactly the form of `WEB_ADDRESS` in `src/validate.ts`: `https://`, a host with a dot in it in lower-case ASCII, no port or user name, and a path. `name` is what the owner calls it, 0-32 chars, required for `other`, not stored when empty. With `friendsOnly: true` only friends get the link; `hiddenFrom` is a list of at most 30 idents who don't, not stored when empty; `noButton: true` shows the name without a button to open or copy it |
| `friendsOnly` | list of field names | any of `status`, `bio`, `tags`, `fc`, `links`; anything else is refused, so a typo cannot make a field public |
| `audience` | text | `everyone` (default, not stored) or `friends` |

An empty `name` means viewers show the character name they already see in game; the plugin sends the character name only with a friend request or its acceptance, never in the profile.

Rate limit: 300 requests per minute per client address (an IPv6 /48 may have 5 times as many), in fixed one-minute windows, in memory. Refused ones don't count. A batch counts as `1 + floor(n / 50)` requests for `n` distinct idents (3 for a full batch of 100); the extra is charged once its body is read, so a batch over the limit gets 429 as well. Of replies over 64 KB only so many can be open at the same time: of the zip and the icon 10 for each client address and 60 in all, of batches for a crowd 20 and 300 (an IPv6 /48 may have 5 times as many as one address); past that it is 429. Such a reply closes the connection once it is read, and is cut off after 2 minutes. The client address is the **last** `X-Forwarded-For` entry, or the socket address when there is none. Error responses close the connection. A request that has not arrived in full after about 10 seconds gets 408, and its connection is closed. Of request bodies that are still arriving the server keeps 1000: past that it resets the connection of the oldest.

Limits: an IPv6 client address counts as its /64 (`::ffff:` IPv4-mapped addresses as the IPv4 address), for the rate limit and the creation limit. Registering or publishing a new ident is refused with 403 once that address has done so, or tried to for someone else's, for `NEW_PROFILES_PER_DAY` idents in the current UTC day, or an IPv6 address's /48 for 5 times that many across all its /64s (both counted in memory, so a restart resets them), and with 507 once the server holds `MAX_PROFILES`. Updates of an existing profile are never refused by either. A profile is "seen" when it is registered, when it is published with changes and, at most once a day, when it is published unchanged or its owner sends presence; one not seen for `PROFILE_TTL_DAYS` is deleted (checked on start and hourly), with its friendships, own requests and own blocks. The plugin sends the blocks along when it publishes, so they are back at once.

Per ident: 300 friends and outgoing requests together, 500 blocks. Only 100 unanswered incoming requests are shown, those from nearby first; the others wait, without their senders being told. Over a limit is 403 with a message that can be shown to the player. A block outlives the blocked player's profile, so deleting and publishing again does not lift it.

## Deploy

For a new server, on Debian or similar with systemd, and Caddy as the HTTPS reverse proxy. Commands use `sudo`; the service user has no login. The names below are what [Operating](#operating) assumes:

| What | Value |
| --- | --- |
| systemd service, system user and group | `bolla-server`, `bolla` |
| Checkout | `/opt/bolla` (owned by root; the service only reads it) |
| Database and key | `/var/lib/bolla/profiles.db`, `/var/lib/bolla/profiles.key` (made by the server on its first start) |
| Local port | `8787` on `127.0.0.1` |

Before you start: DNS for `<hostname>` points at the machine, port 8787 is free, and Node is 22.18 or newer in a place the `bolla` user can read, so not under `/home` or `/root`.

**1. User, checkout, data directory.**

```
sudo useradd --system --user-group --no-create-home --home-dir /nonexistent --shell /usr/sbin/nologin bolla
sudo git clone https://github.com/doatech/bolla.git /opt/bolla
sudo install -d -o bolla -g bolla -m 0750 /var/lib/bolla
```

Then take the newest release, as under **By hand** in [Operating](#operating), without the restart.

**2. Service.** Write `/etc/systemd/system/bolla-server.service`, with the output of `command -v node` in `ExecStart`:

```ini
[Unit]
Description=Bolla profile server
After=network.target

[Service]
Type=simple
User=bolla
Group=bolla
WorkingDirectory=/opt/bolla/server
Environment=HOST=127.0.0.1
Environment=PORT=8787
Environment=DB_PATH=/var/lib/bolla/profiles.db
Environment=PUBLIC_URL=https://<hostname>
ExecStart=/usr/bin/node /opt/bolla/server/server.ts
Restart=on-failure
RestartSec=5

# It uses well under 100 MB. Over the limit it is killed, and started again.
MemoryMax=512M
MemorySwapMax=0

# Sandboxing. The service may write only to its data directory.
NoNewPrivileges=true
ProtectSystem=strict
ReadWritePaths=/var/lib/bolla
ProtectHome=true
PrivateTmp=true
PrivateDevices=true
ProtectKernelTunables=true
ProtectKernelModules=true
ProtectKernelLogs=true
ProtectControlGroups=true
ProtectClock=true
ProtectHostname=true
RestrictAddressFamilies=AF_INET AF_INET6 AF_UNIX
RestrictNamespaces=true
RestrictRealtime=true
RestrictSUIDSGID=true
LockPersonality=true
CapabilityBoundingSet=
UMask=0077

[Install]
WantedBy=multi-user.target
```

Do not add `MemoryDenyWriteExecute=true`: Node's JIT needs writable executable memory.

```
sudo systemctl daemon-reload
sudo systemctl enable --now bolla-server
curl -s http://127.0.0.1:8787/healthz          # {"ok":true}
sudo ss -ltnp | grep ':8787'                   # 127.0.0.1:8787 only
```

**3. Caddy.** Add one site block, on the live server in a file of its own in `/etc/caddy/sites`, then validate and reload (not restart):

```
<hostname> {
	@release path /plugin/latest.zip /plugin/icon.png
	handle @release {
		root * /opt/bolla/dist
		uri strip_prefix /plugin
		header Cache-Control no-store
		header X-Content-Type-Options nosniff
		header /plugin/latest.zip Content-Type application/zip
		file_server
	}
	handle {
		reverse_proxy 127.0.0.1:8787
	}
}
```
```
sudo caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile
sudo systemctl reload caddy
curl -s https://<hostname>/plugin/repo.json    # download links start with https://<hostname>/
```

- **The two big files come from Caddy itself,** so that downloads take nothing from the server. It answers for them as well, for a machine without the first block. Caddy's user has to be able to read `/opt/bolla/dist`.
- **The client address must be right.** The server rate-limits by the **last** `X-Forwarded-For` entry, which Caddy's `reverse_proxy` sets. Do not add `header_up` lines for it or configure `trusted_proxies` for this site. With a CDN or another proxy in front, everyone would share one address.
- **Listen on 127.0.0.1 only.** A client that reaches the server directly could put anything in that header.
- **No access log.** Do not add a `log` directive (see Logs under [Operating](#operating)).

## Operating

**Release.** Plugin and server have one version and are released together. Only the latest of each is supported.

1. Raise `<Version>` in `Bolla/Bolla.csproj` in a pull request, such as to `0.2.110.0` with the `.0` at the end, also when only the server changed. Dalamud only offers an update when it goes up.
2. Merge it. When the tests have passed, CI builds the plugin, tags the commit (`v0.2.110`) and makes the [release](https://github.com/doatech/bolla/releases) with `latest.zip`, `Bolla.json` and a list of what was merged.
3. The live server takes the newest release within about 5 minutes. It restarts the service only if `server/` changed. Check that it is live:

```
curl -s https://bolla.dev/plugin/repo.json   # AssemblyVersion is the one of the release
```

Merges without a new version wait for the next release, also a change to the privacy page. Only `server/message.ts` doesn't: the live server always takes that one file from `main`.

After an update it asks for `/healthz` and `/plugin/repo.json`, and goes back to the version before if either fails. An update that changes `SCHEMA_VERSION` is held back, because it empties the database. The owner lets it through on the machine with `bolla-deploy --allow-wipe`.

A release that failed is not tried again by itself: fix it with a newer one, or have the owner retry it on the machine. A `message.ts` on `main` that doesn't work makes a release fail as well. Files exchanged in a release that is already live are ignored, so make a new version instead. If the newest release is deleted, the live server goes back to the one before.

**By hand,** for a server without the automatic update:

```
cd /opt/bolla
tag=$(curl -sf https://api.github.com/repos/doatech/bolla/releases/latest | grep -oP '"tag_name": *"\K[^"]+')
sudo git fetch --tags origin main && sudo git checkout --force "$tag" && sudo git checkout origin/main -- server/message.ts
new=$(mktemp -d)
curl -sSfL --remote-name-all --output-dir "$new" --fail-early "https://github.com/doatech/bolla/releases/download/$tag/"{latest.zip,Bolla.json} && sudo install -m 0644 "$new"/* dist/
sudo systemctl restart bolla-server              # only if server/ changed
curl -s http://127.0.0.1:8787/healthz
```

A restart clears presence; clients reappear on their next heartbeat (about 10 s). Profiles, friends, blocks and bans are kept, unless the schema changed.

**A deploy that changes the database schema starts with an empty database: all profiles, friends, requests, blocks and bans are gone.** Nothing is converted, except that the server adds columns that are 0 for everyone by itself (`ADDED` in `src/database.ts`); the version before can go on with those. This happens whenever the `user_version` of the file is not `SCHEMA_VERSION` in `server.ts`, also when going back to an older commit or restoring an older backup. Plugins publish their profile again by themselves, and block the same players again; friends have to be made anew by the players, bans by the owner, so note them first. A character registers again by itself while its player is still connected to Discord. Whoever comes first gets it, as with a new one.

**What the box relies on.** The scripts on the live server depend on these. If one has to change, tell the owner before the release:

- the file `server/server.ts`, which the service starts;
- the line `const SCHEMA_VERSION = <number>;` in `server/server.ts`, in exactly that form: it is how they see that an update empties the database;
- `GET /healthz` returning `{"ok":true}`, and `GET /plugin/repo.json` returning 200, both without a login;
- tags in exactly the form `v0.2.110`, and releases with `latest.zip` and `Bolla.json`, which it puts in `dist/`. Drafts and pre-releases don't count. The `Bolla.json` in the zip has to be the same as the one next to it, with the `AssemblyVersion` of the tag (`0.2.110.0`);
- `dist/icon.png` in git, and Caddy serving it and `latest.zip` from `dist/` (Deploy, step 3);
- `server/message.ts` on `main`, which has to work with the server of the newest release;
- requests from the service to `https://discord.com`, which registering needs;
- the path `/var/lib/bolla/profiles.db`, the user `bolla` and the service name `bolla-server`.

**Tell the owner before releasing a change after which the previous version can't read the database**, also when `SCHEMA_VERSION` stays the same. Such an update is not held back, and going back to the version before does not work, so it needs a backup first.

**`https://bolla.dev` is the only address.** The first one, `bolla.frieren.pro`, only forwards to it. It stays in `Bolla/Core/BollaServer.cs` all the same: the players' keys are made with it, and without it everybody would be locked out of their profile.

**Message to everyone.** A short text that every connected player sees as a banner at the bottom of the Bolla window, until they close it. It is in `message.ts`, which also says what each field is for: `type` (`info`, `warning` or `problem`), `title`, `body` and `expires`. A change to it is live within about 5 minutes of the merge, without a release. So change only the message itself there; anything else in the file has to wait for a release. It shows again for whoever closed the one before. Players who aren't connected don't get it.

**Players** install Bolla as described in the [README](../README.md#install). Remove a dev-plugin copy of Bolla first. Dalamud fetches `repo.json` from the server at every game start, even while Bolla's switches are off.

**Remove or ban a player.** On the server, as root, while the service runs. `<node>` is the path in `systemctl cat bolla-server`:

```
runuser -u bolla -- env DB_PATH=/var/lib/bolla/profiles.db <node> /opt/bolla/server/server.ts remove <ident>
runuser -u bolla -- env DB_PATH=/var/lib/bolla/profiles.db <node> /opt/bolla/server/server.ts ban "Firstname Lastname@<home world id>"
runuser -u bolla -- env DB_PATH=/var/lib/bolla/profiles.db <node> /opt/bolla/server/server.ts unban <ident>
runuser -u bolla -- env DB_PATH=/var/lib/bolla/profiles.db <node> /opt/bolla/server/server.ts give "Firstname Lastname@<home world id>" <claim code>
```

- `remove` deletes the profile with its friendships, requests and own blocks. It does not keep the player away: a running plugin publishes the profile again on its next poll.
- `ban` does the same and refuses the ident from then on ("we removed it"). The Discord account it was registered with can't register any other character either ("your Discord account is banned"); those it has already stay, so ban them one by one. `unban` lifts all of that; the friendships are gone.
- `give` is for a player whose character someone else registered first, or who lost the Discord account they registered it with. Their plugin says so in Settings, under Privacy, once Discord is connected and sharing is on, and has a button there that copies their claim code (the hash of their token, no secret). Use it instead of `remove`, not after it: without a profile or a ban there is nothing to give, and whoever registers first gets the character. It deletes the other one's profile with its friendships, lifts a ban, and keeps the character for that code: nobody else can register it. Their plugin registers it with their Discord account within 10 minutes. **Check first that the character is theirs**, for example by a word you ask them to put in their Lodestone profile, and type the name you checked: the code works for that one character only. Ask for the code in a private message: with a stolen copy of the database, it would tell which row is theirs.
- The others take the ident or `Name@WorldId`. All take effect at once.

Always switch to the `bolla` user, or SQLite may leave a file behind that the service cannot read. The tools refuse to run between a pull that changes the schema and the restart.

**Stats.** The server tells its owner how much it is used, in totals only: players online, profiles, those used in about the last 7 days, friend connections, open requests, blocks and bans, and its own uptime, memory, database size, version and number of unexpected errors since it started. Nothing in it is about one player, and players who appear offline or only look on are not counted as online. Nothing is stored for it. What comes from the database is counted at most once a minute, in small steps so that players don't wait, and only when someone asks.

It is not on the server's port, because Caddy passes everything on to that one. It has a socket file next to the database, `stats.sock`, which only `bolla` and root can open. Never let a proxy pass it on. On the server, as root:

```
curl -s --unix-socket /var/lib/bolla/stats.sock http://localhost/
```

If the socket can't be opened, the log says so and everything else works as before. There is none on Windows.

**Node:** an install outside the package manager gets no automatic updates. Update it when Node has a security release; the server takes requests from anyone on the internet.

**Logs:** `journalctl -u bolla-server`. The server logs its start line and unexpected errors only, not requests. No address contains an ident, but an access log in the reverse proxy would keep who uses Bolla and when, by client address. Caddy also writes an entry for each request that fails, with address, URL and headers (the token among them), even without an access log: its global log settings have to leave these out. `privacy.html` promises that, and that the system's log and the firewall's go back about 8 days. A change to either needs a change there.

**Back up:** the state is `profiles.db` and the key next to it. The live server copies the database every night, to storage away from the machine. The key is not in that backup, on purpose (see [The key](#the-key)). A deleted profile can stay in the encrypted backups for up to a few weeks, which the plugin's privacy text says as well. For an extra copy, stop the service briefly:

```
sudo systemctl stop bolla-server
sudo cp -p /var/lib/bolla/profiles.db /root/bolla-profiles-$(date +%F).db
sudo systemctl start bolla-server
```

To restore: stop, delete `/var/lib/bolla/profiles.db-journal` if it is there, copy the file back, `sudo chown bolla:bolla` it, start. It needs the key it was made with. Profiles deleted and bans made since the copy have to be deleted and made again. A profile whose owner turned sharing off since is back until their plugin connects the next time and takes it down again.

## The key

What the database says about players is encrypted with a key of 32 random bytes, in `/var/lib/bolla/profiles.key` as one line of 64 characters. The server makes it on its first start and never changes it. No update may change, replace or delete it: the backups made before could not be read any more.

**Protected:** a copy of the database without the key, for example a backup that gets out. It shows no character names, idents or profile texts, and a list of character names cannot be matched against it. It does show how many profiles there are, how long the text of each one and the name with each friend request is, when each was last seen and in which order they last changed, which are for friends only or not shared now, whom each takes friend requests from, which open requests were sent from nearby, and which of the unnamed entries are friends or have blocked each other. Someone who knows a profile as it is shown in the game could find its entry by that length, and someone with a player's claim code (`give`, under [Operating](#operating)) could find theirs. What is deleted is overwritten in the file, but stays in the backups made before until those are gone.

**Not protected:** anything from someone who has both files, so whoever runs the server, whoever breaks into it as `bolla` or root, and a copy of the whole disk. Nor what the server gives out to players.

**Keep a copy of the key somewhere else**, such as a password manager, never in the same place as a copy of the database, and never in the repo, a message, a log or an issue.

**If the key is lost or wrong,** the server refuses to start and says so in the log, rather than start with a new key. Put the copy back:

```
systemctl stop bolla-server
install -o bolla -g bolla -m 0600 /dev/stdin /var/lib/bolla/profiles.key     # paste the line, Enter, Ctrl+D
systemctl start bolla-server
```

Without a copy the only way is an empty database: stop the service, move `profiles.db` away, start. The plugins publish their profiles again by themselves; friends, requests and bans are gone.
