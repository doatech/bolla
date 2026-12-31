# What Bolla protects

Read this before you work on the server, the network, privacy or code that reads the game's memory. What players are told is in `Bolla/Ui/PrivacyText.cs`, how the server does it in the [server README](../server/README.md).

## Report a problem

Please write to bolla@sent.com instead of opening a public issue, and don't try it out on other players.

## What we protect

1. **Where someone is, when they are online and with whom.** Bolla must not help anyone to follow a player.
2. **What a player shows only to friends,** and whom they block.
3. **Whose profile it is.** Nobody else can change it or take it over.
4. **The player's PC and game,** from anything another player or the server sends.

First from other players, also with a changed plugin, and also from those you blocked. Then from whoever gets a copy of the database or takes over the server.

## Rules

- **Nothing is sent before the player agrees,** for each character. Everyone is asked again only when the terms say something new.
- **Turning sharing off hides, deleting is a button of its own.** Without sharing, the server drops the profile and shows the player to nobody, but keeps friends, requests and blocks, so that a switch never costs anyone their friends. "Delete" in the danger zone removes everything, and nobody has to agree to new terms for it.
- **The server never gets a place.** An early version sent a code for the zone, and with a character's name anyone could find out where it was. Now it gets only the start of the hashes of those around a player, and never the game's own account or character IDs.
- **A "no" gives nothing away.** Not near, offline, for friends only, blocked, takes no friend requests or never used Bolla: the answer is the same. A new reply, error or live signal that differs breaks this. One gap is left: whoever claims to be your character learns that it is taken, so the server limits how many one address can try.
- **The server decides who sees what** (`seenBy`, `meets` and `readProfiles`), because a changed plugin can show everything it gets. Only "Share my status in my bubble" is left to the plugin: it decides where the status shows, not who gets it.
- **Store only what Bolla can't work without.** Notes, Circles, presets and hidden players stay on the PC. The server keeps who is around you only in memory, a character's name only for friends and requests, whether two players were near each other only for an open request, and of Discord only a code.
- **No pictures on our server.** We don't want to answer for what strangers upload. Plugin and server take only links to Discord and Postimages.
- **Neither side trusts the other.** The server checks every field and limits requests. The plugin limits and checks replies, follows no redirects, and keeps a name only if it matches the hash. The server's message to everyone is only drawn as text, cut to a few lines, and nothing in it can be clicked.
- **Nothing happens without a click.** Bolla opens a page or does something in the game only then, and never sends a chat message itself. For an address under "Other", it shows all of it and asks first.
- **A game patch may stop one thing, not the game.** Every read of the game's memory is guarded, so that the rest goes on.
- **Nobody reads what players have stored,** also not to find a bug. Use test data. The server's log has no requests, names or addresses, and its stats are totals only, which never leave the machine by themselves.

## Risks we accept

| Risk | Why | What helps |
| --- | --- | --- |
| Whoever runs the server can work out character names and which Bolla users are together. | The server has to compare something, and a hash of a name is no secret. | Players are told before they agree. A copy of the database alone doesn't show it. |
| The first to register a character has it, even if it is someone else's. | No Lodestone check. | A ban holds for the Discord account. The owner can give the character back. |
| A block, or a connection hidden from one friend, is for one of their characters. | Recognising the person would show which characters are theirs. | "Friends only" |
| With a changed plugin, someone who knows some of the players around you can pretend to be near you. | Nothing proves to the server which character is asking. | "Friends only", and limits for each address |
| Discord and Postimages see the IP address of whoever sees a picture. | Otherwise pictures would go through our server. | Pictures can be turned off |
| Whoever gets into a player's Discord account gets their characters. | It is also how players get them back on a new PC. | Players are told to protect it |
| Programs on the player's PC can read Bolla's key and its access to Discord. | A plugin can't hide anything from them. | A copy of the Discord access doesn't work on another PC, except under Wine |
