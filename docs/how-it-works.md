# How Bolla works

A short tour of the code: what happens, where it is, and why it is done that way. The server's API is in [`server/README.md`](../server/README.md); what leaves the PC is in `Bolla/Ui/PrivacyText.cs`, the same text players see in Settings.

## The idea

Bolla has two halves.

- **The plugin** (`Bolla/`, C#) runs inside the game. It looks at who is near you, asks the server for their profiles, and draws the bubbles and windows.
- **The server** (`server/`, TypeScript on Node) keeps profiles, friends and blocks, and remembers who is online. It is never told where anyone is, but from what the plugins send, whoever runs it could work out which players are together.

## From a player walking up to a bubble

1. **Scan.** Four times a second, or once a second while no bubbles can show, `NearbyPlayers.Update` goes through the players the game has loaded. Each name and home world becomes an *ident*: the first 32 characters of a SHA-256 hash (`Core/Ident.cs`).
2. **Ask.** `Core/RelayClient.cs` tells the server which character you are (your own ident) and the first four characters of the others' idents. It does that every 10 seconds, within 3 seconds when someone new appears, and at once when your status changes.
   A player who shares also keeps a connection open, over which the server says "look again" (`Core/RelayClient.Live.cs`, `server/src/live.ts`). The plugin then asks at once. What it gets to see is decided in the answer, as always. Without that connection it all works the same, only later.
3. **Answer.** The server returns the sharing players among them who have you around them as well (`meets` in `server/src/presence.ts`), and leaves out those you may not see. The plugin downloads all their profiles, not only those in range, so that a bubble is ready when someone walks up.
4. **Match.** The next scan finds a downloaded profile for a player in range and puts them on the list of bubbles, nearest first, up to the limit in Settings.
5. **Draw.** Every frame, `Ui/Overlay.cs` draws that list. It opens into a small card (`Ui/BubbleCard.cs`) after a first click, or while the mouse is on it if the player chose that in Settings. A click opens the profile in the Bolla window (`Ui/OtherProfile.cs`).

## Where things are

| Part | What it does |
| --- | --- |
| `Plugin.cs` | Starts and connects everything, and cleans up on unload |
| `NearbyPlayers.cs` | The scan, and which character you are |
| `GameState.cs` | Whether you are in a duty, in combat, in Gpose or on a loading screen |
| `Configuration.cs` | Settings, with a separate profile and separate consent per character |
| `GameActions.cs`, `PlayerMenu.cs` | Tell, party invite, plate, house visit, log out, and the right-click entry |
| `Core/` | Logic without any Dalamud types, so it can be tested without the game |
| `Core/RelayClient*.cs`, `Core/ProfileCache.cs` | Talking to the server, and the profiles it returned |
| `Core/DiscordSignIn.cs` | "Connect Discord": signs in at Discord, asks for name, picture and banner or for the access to register a character with, signs out |
| `Core/DiscordConnection.cs` | Stays connected to Discord until the player disconnects; `WindowsSecret.cs` encrypts what it keeps |
| `Core/Picture*.cs` | Which picture links are allowed, downloading and checking them |
| `Core/Pops/`, `Ui/Pops/` | The patterns and backgrounds of the opened bubble. `PopBackground.cs` lists them, `Drawings/` has them in files named after the groups they were drawn in, and `PopDraw.cs` what they share. How they should look: [`POPS.md`](POPS.md) |
| `Ui/` | Bubbles, the window and its pages, drawn with ImGui |
| `server/` | The server; its files are listed in the [server README](../server/README.md) |

## Speed

The game waits for the plugin on every frame, so the drawing code does as little as it can.

- The scan runs four times a second, once a second while no bubbles can show, and leaves a finished list. Drawing only reads it.
- Hashes are remembered until you change zone.
- Network requests and picture downloads run on background threads, never on the game's.
- There are limits on bubbles, pictures in memory, reply sizes and profiles per reply. Banners, portraits and the patterns of opened bubbles leave the graphics memory a minute after they were last shown.
- A background in an opened bubble is painted eight times a second on a background thread, in about 0.4 ms. The game's thread only draws the last finished picture (`Ui/Pops/PopScene.cs`), and lets go of it when the bubble closes.
- .NET prepares a method the first time it runs, which made the first opening of a window stutter. `Plugin.Warm` does that in the background at startup, except for the backgrounds in `Drawings/`: they are many, and don't run on the game's thread.

## Emoji and special characters

`Ui/Fonts/Extra.ttf` has the characters that Figtree and the game's Japanese font lack: emoji, decorated letters and signs from many scripts, made from Noto fonts. `Ui/Fonts.cs` draws it once and copies the pictures into each font used for text by players.

Emoji have their own colours: `Ui/Fonts/Emoji.bin` has a small picture of each one in `Emoji.txt`, in the same order, and `Ui/EmojiArt.cs` puts those in place of the one-coloured characters while a font is built. After that ImGui draws them like any letter. Some signs, such as ❤, are a letter in the colour of the text by themselves, and an emoji with the invisible U+FE0F behind them, as phones do it. Emoji that are joined from several, such as a family, show as their parts.

ImGui knows only 16-bit characters, and most emoji have more. `Core/WideText.cs` gives each of those, and each sign with U+FE0F, a stand-in while it is drawn or edited. What is kept and sent always has the real characters.

## What touches the game directly

These are the parts a game patch can break. They use FFXIVClientStructs. There are no hooks and no signatures of our own.

- **Bubble height** (`Overlay.NamePlatePosition`): asks the game where the name plate is, because that follows mounts and race height. It is only asked when the character is loaded and ready to draw. The game takes that height from the race and size it knows, so `DrawnCharacter` measures the bones of what is really drawn and `BodyHeight` moves the bubble by the difference: another race or height from Glamourer, or a scaled body. `SteadyHeight` and `SteadyPoint` then take out the small shaking; a small change that lasts, such as a character that was made a little taller, is followed within a few seconds. The height from the settings comes on top of that, for the bubble and the card it opens into. While a frame is drawn, a character's position is already one frame ahead of the camera and the name plate, so `PreviousFrame` uses the one from the frame before. Without it the bubble swings around the name whenever the player runs and turns.
- **Open game windows** (`Ui/GameUi.cs`): reads where the game's own windows are and hides bubbles that would cover them. Dalamud draws above all of them, so this can't be left to the game.
- **Actions** (`GameActions.cs`): run only after a click, and on the next game tick rather than in the middle of drawing. Names are checked first, because they can come from the server and end up in a chat command. A tell only opens the chat; nothing is sent.
- **Free Company, status and party**: read from the game, not typed in or looked up online. The status goes to friends only. The menu next to your name sets the game's own one, with the game's commands. On a hover card and in an open profile, everyone else sees the status the game itself shows next to the character, read on their own PC. The party is only used to grey out the invite button when an invite can't work. The Free Company is left out if you turn it off.
- **Colour from the screen** (`Ui/Pipette.cs`): a click on the pipette next to a colour, in the theme editor or the Pop tab, takes one picture of the game through Dalamud and shows it in the game's place until a colour is picked. Outside the game's window, or over a program in front of it, and only while the button is held down, `Desktop.cs` asks Windows for the few pixels around the mouse, in the background. Nothing is read at any other time, and neither is kept or sent. Under Wine only the game itself can be read.
- **Themes from your pictures** (`Core/PictureThemes.cs`, `Ui/PictureLooks.cs`): the theme editor makes a few themes of the main colours of your own picture and banner. It reads a 64 by 64 copy of the picture that is already loaded, once for each link and in the background. Like any other colours, they are saved only with Save.

In PvP there are no bubbles and no contact with the server, after one call on the way in that takes a sharing player off the online list. Bubbles are always hidden in Gpose and in duties, and in combat unless you change that. Others still see yours.

## Keys and accounts

What Bolla protects, the rules for it and the risks we accept are in [`SECURITY.md`](SECURITY.md).

- **Who owns a profile:** the plugin makes a key from a secret that stays on your PC, different for each server and character (`RelayClient.Token`). The server stores only a hash of the key. Before a character can be shared, it is registered with the player's Discord account (`RelayClient.PublishAsync`, and [Registering with Discord](../server/README.md#registering-with-discord)). When someone else had it first, Settings shows the player a claim code, with which the owner can give the character back.
- **Connect Discord:** the player approves in their browser, and Discord sends it back to a port on their own PC that is open only for that long. The plugin reads name, picture and banner, then and whenever the player clicks "Update". By itself it only asks for a fresh access token, when a character has to be registered, and sends that to the server. The refresh token and the name are in `discord.bin` in the plugin's config folder, encrypted with DPAPI for the Windows user. A lock file next to it lets two games on one PC take turns. "Disconnect" signs out and deletes `discord.bin`. The refresh token never goes to the server, and there is no secret in the plugin (OAuth with PKCE). The settings of the Discord application have to list both ports of `Core/DiscordSignIn.cs` and have "Public Client" on, or signing out fails.
- **Without sharing**, the server has nothing of a character that never shared: the plugin only looks on (`watching`). One that shared before still has its friends, requests and blocks there, but no profile. The plugin tells the server with `unshare`, and from then on asks as an invisible player. `Configuration.PublishedIdents` are the characters the server has something of, `NotShownIdents` those of them it has no profile of. Every presence reply says whether the server has it as `shared`, so a request that got lost or came late is put right with the next poll; with Connect off there is none. "Delete" in the danger zone sets `DeletionDue`, until the server has done it. Only when the server says that it had something of this PC's to delete does the player hear that their data is gone: another PC may have the character by now.
- **Presets:** the looks a player saved (`Core/Preset.cs`) are only in the plugin's settings, for each character. The server knows nothing of them: it gets the profile that wears one.
- **My Circles:** the groups of friends (`Core/FriendCircle.cs`) are only in the plugin's settings, and so is the friend list, for each server it was connected to. Whoever is missing from the next one is out of your Circles, unless another server still has them as a friend, or several are gone and nobody is left, as after a server lost its data (`OwnCharacter.SetFriends`).
- **Friend requests** show only when their home world exists in the game: the plugin tells the server which there are. Whom a player takes requests from (`Askers`) goes along with every presence call. What the server does with that is under [Friend requests](../server/README.md#friend-requests).
- **Addresses:** `Core/Link.cs` builds the address of a known site from the site and the name in the profile. For "Other", `Core/WebAddress.cs` and `server/src/validate.ts` take only `https://` on a named host in one spelling.

## Known limits

Those that have to do with trust are under [Risks we accept](SECURITY.md#risks-we-accept).

- **The secret is only in the plugin's settings.** If something damaged the file, `Configuration.Load` takes the copy Dalamud keeps of it. Whoever loses both (new PC) or resets them ("Reset plugin data") gets the profile, friends and blocks back with the same Discord account, but not notes, Circles and settings.
- **Two PCs in turn:** the character belongs to the one it was last used on, and the other one takes it over with its profile at the next login, unless that profile is empty. What was changed there without a connection meanwhile is lost.
- **A renamed or transferred character is new to Bolla.** Friends have to add them again, and the old profile stays until it expires.
- **Keys belong to one server address.** Another address means other keys, so `Core/BollaServer.cs` keeps making them for the first one, although Bolla is not reached there any more.
- **Two game clients on one PC** each keep the settings in memory, and the last one to save wins.
- **In a crowd the game loads only some players.** Two of them see each other's bubbles only while both have the other loaded.
- **Bubbles draw through walls**, because ImGui can't sort against the world.
- **Postimages has one size for each picture.** The small ones in bubbles are downloaded as large as a banner and made smaller afterwards.

## The server

No packages to install, one encrypted SQLite database, and who is online only in memory. How it all works, and how it is run, is in the [server README](../server/README.md). Two things to know before you change it:

- **The live connections only save waiting.** The server uses one only for something the player gets to see (`nearAudience` and `friendAudience` in `server/src/profiles.ts`). Anything else would tell that someone is there who does not want to be seen.
- **When the database layout changes, it starts with an empty database.** The plugins register and publish again, but friends are lost. So look for another way first, and never do it without the owner's yes.

The owner can remove, ban and unban a profile, and give a character back, from the command line.

## Tests

`Bolla.Tests/` covers `Core/` and the saved settings, and runs the plugin's network code against the real server. `server/tests/` covers the server. CI runs both on every change to the code. Drawing, game windows and game actions can't be tested that way and have to be checked in the game.
