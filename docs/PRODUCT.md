# What Bolla should be

Read this before you build something new. The rules come from the owner's decisions. If a wish breaks one, say so before you build it. If none fits and it is more than a detail, ask instead of making one up.

## In short

Bolla lets players show a bit of who they are. You make a profile, players near you see it as a small bubble above your character, and friends can open it from anywhere. It should stay a simple plugin.

It is for adults who already use Dalamud plugins, many of them role-players and modders. They know how plugins work, but not how Bolla works.

## What comes first

When two goals clash, the upper one wins.

1. **Players' privacy.** Looking up a player by name would be handy, and still isn't possible.
2. **A smooth game.** Bolla draws in every frame, also in a full city.
3. **The player's own choice.** It counts more than what we would find better.
4. **Simple to use.** Few clicks, few windows, few settings.
5. **Good looks.** They are why people make a profile, but they don't come at the cost of the others.

## How we decide

- **For meeting people, not for following them.** Only players near you and friends see you. Bolla never tells where someone is, and has no list of who uses it. "Visit house" is fine, because the game itself offers it for friends.
- **What the game knows comes from the game.** Job, Free Company and online status are read on the player's PC, not typed in or looked up online. Bolla has no online status of its own: its menu sets the game's.
- **What a player chose stays.** Making every status visible to everyone was turned down, because some players hide theirs on purpose. Updates keep to it too: whoever was hidden before "Appear offline" came is still hidden.
- **You can look without sharing.** Only sharing needs Discord, so that a ban holds and a new PC gets the profile back.
- **Players choose who can ask to be friends**: everyone, players near them, or nobody. Whoever asks isn't told that their request doesn't show.
- **Bubbles don't depend on the game's name plates.** Some players hide those and still want bubbles.
- **Out of the way of the game.** No bubbles in PvP, in duties or in Gpose. In combat the player decides.
- **A setting has to earn its place.** "Show other players' statuses" confused people and is gone. Before you add a switch, look for one way that is right for everyone.
- **Small and cheap to run.** One small server without packages to install. It wasn't rewritten in Rust or Go, because players wouldn't notice.
- **No baggage during the beta.** Only the newest version has to work. But an update that empties the database costs players their friends, so look for another way first.

## What Bolla won't do

- **Check on the Lodestone who owns a character**. What that means for players is under [Risks we accept](SECURITY.md#risks-we-accept).
- **Take pictures as an upload.** Why is in the [security rules](SECURITY.md#rules).
- **Tell others which characters belong to one player.** That is up to the player.
- **Open more windows.** See [Screens](DESIGN.md#screens).

## Not decided yet

Ask before you build on one of these.

- How players report a profile from inside Bolla, and how the owner hears about it (on hold). Until then they send a moderator on Discord a private message, or write an email: Settings > About says so.
- Whether friend lists have to be safe during the beta. Players are told that we can't promise it.
