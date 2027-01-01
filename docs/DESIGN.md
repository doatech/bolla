# How Bolla should look and feel

Read this before you change a screen or a text. The examples are real: what the owner liked, and what had to be done again.

## Screens

- **One window.** Settings, your profile and everyone else's open in the same one. It takes on the colours of the profile you look at and has the name in its title, so it is always clear whose it is.
- **Change things where you see them,** not in one long form. Click the name, the picture or a connection right on the page, the choices open next to it, and one Save keeps it all.
- **Don't just add at the end.** Put a new thing in the group where it belongs, with a small title and a line. If none fits, tidy the screen first. When groups grow many, as in the Pop tab, they go into a dropdown and get fewer, with short names and no "&". Long texts are one click away.
- **Settings are cards**, because one long list of texts and switches felt chaotic and bland. A card holds what belongs together. Each row has an icon, a name, at most one short text below it, and its control at the right: a switch, a button, or a list to choose from. How something stands is in that text too, such as "Connected, 38 ms", not in a row of its own. A new setting is a row on the card where it fits (`Ui/Cards.cs`).
- **What we have to tell everyone is a banner.** News has the window's own colours, a warning is amber and a problem red, each with an icon of its own. It lies on the bottom of every page, so that nothing moves when it comes or goes. It has a title that says it all, a few lines below it, and an X that hides it for good. It comes from the server (`server/message.ts`), so it needs no update of the plugin. Use it rarely, or nobody reads it.
- **A second click closes** what the first one opened: a preview, the Adventurer Plate, the teleport window.
- **Nothing jumps.** Things keep their place while something loads, and the logo stays where it is when the window is minimized.
- **Show what is going on.** After a click you see that Bolla is waiting, and then that it is done or what went wrong.
- **No empty headings.** What a player left empty isn't there for others.
- **Online friends come first,** also in Circles you sorted yourself.
- **Circles have their own list above Friends in the wide window**, closed until you open one, so that the friends stay in sight. The small window has none, because there is no room next to the profile.
- **A preset is only a look**: theme, colours and Pop, at most five. Pictures, texts and the settings for bubbles aren't part of it. It is an undoable change of the draft like any other, and Save also puts the new look into the preset that is worn.
- **It has to work in the small window too,** with light and dark themes.

## Texts

**A label has to work on its own.** An explanation stays only if someone could share something by accident, lose something or get stuck without it. The full privacy text is the exception: it stays complete.

**Talk to the player, the way a friend would who made this for fun and shows it to them.** The owner picked this text, and everything should sound like it:

> Bolla is a small Dalamud plugin for Final Fantasy XIV. You make a profile that feels like you, and a personalised bubble sits over your character's head.

- **It is about the player.** "You make a profile", not "players who share a profile have a bubble". What they get comes before how it works.
- **Short, whole sentences with one thought each.** Not notes, and no long chain of "so", "because" and "which" either. Two that belong together can stay one.
- **Calm and a bit warm by being simple,** not by being cute. No slogans, no hype. It stops when it has said it.
- **The tone fits the moment,** as in [Apple's guidelines on writing](https://developer.apple.com/design/human-interface-guidelines/writing). Warm where someone meets Bolla or where something is still empty, plain for errors, deleting and data.
- **An error says what to do,** and doesn't blame the player. Where something is empty, it says what to do next.
- **"We" only where people do something,** such as reading a report or running the server. Otherwise it is "Bolla".

Buttons, switches and titles stay short.

| Before | Now | Why |
| --- | --- | --- |
| "Click opens the page" | "Clickable" | The label is enough |
| "Drag the picture to move it." | A move sign on the picture | The picture shows it |
| "What you wrote stays on this PC" | "Your profile stays on this PC" | Say what it is, the way a person would |
| "See who the players around you are, and show them who you are." | "A profile that feels like you, and a bubble over your character's head." | Says what you get, not a slogan |
| "You already have 5 presets, which is the limit, so you'll need to delete one before you can save another." | "You already have 5 presets, and that's the limit. Delete one to save another." | One thought each |
| "You're still editing your own Adventurer Plate, so finish that first and try again." | "Finish editing your own Adventurer Plate first, then try again." | Says what to do |
| "No harassment, hate, impersonation, stalking, …" | "Don't harass, stalk or impersonate anyone, and don't post hate, …" | Talks to the player, not a list of nouns |
| "Not connected. You said no on Discord." | "You declined on Discord's page, so Discord isn't connected." | Whole sentence, not notes |
| No title above the themes made from your pictures | "From your pictures" | Without it, nobody knew what they were |

- **One word for one thing.** "Status" is what a player writes, "online status" is AFK, busy and so on. "Share" is about what others see, "Show" about your own screen. Two friends have a "friend connection", not a "friendship".
- **Plain English that sounds like a person.** With contractions, and nothing nobody would say out loud. Leave out what someone who uses plugins knows anyway, such as that Square Enix has nothing to do with this.
- **What Bolla does for the player comes first, then what it needs for that.** "To show you pictures, Bolla loads them straight from Discord or Postimages, so those sites see your IP address", not "Discord and Postimages see your IP address when pictures load". Nothing is left out or made to sound smaller for it, and where there is no reason, don't make one up. This goes for every text about data, also the [privacy policy](../server/privacy.html).
- **No dots between texts,** such as "·" or "•". Use space or a new line.
- **Notifications only when needed:** a friend request, something that went wrong, or a result you can't see on the screen.

## Colours and pictures

- **A status and the colours a player picked for name and texts follow one rule everywhere:** the colour itself where it can be read, otherwise the same hue, only as much lighter or darker as it takes. No shadow and no glow. Exact colours were tried and were hard to read.
- **In the bubble, name and background adapt by themselves.** The rule for the status goes there too.
- **The bubble and its preview each have a colour of their own**. "Bubble" is only for the bubble above the character, and no theme or Pop changes it once it is picked. The colour in the Pop tab is only for the preview.
- **The game's own icons** for jobs and online status, as they are, without a circle behind them.
- **Icons in the settings** are filled Phosphor icons on a flat, pale square of the same colour. Not round and shiny: flat and minimal is right.
- **Don't invent a new style.** Start from the screens that are there.

## Motion

Only the bubble, its preview and the window move: they pop up and shrink away in the same manner. Everything else is instant. More animations were offered and turned down, so a new one needs a yes first. These got it:

- **The Pop**: a pattern along the bottom of the opened bubble, or a background that fills it. It moves in a few steps a second, like an old game, and only while the bubble is open. Read [How a new Pop should look](POPS.md) before you add or change one.
- **A soft glow** around the bubble the mouse is on. It gets slowly weaker and stronger to show that it can be clicked, and stays the same around an opened one.
- **A few little bubbles** that pop out of the edge for half a second when a click opens a profile, different with every click.
- **The small bubble on the logo**, to the right of the last "a": green with a soft glow while bubbles are near, and it drifts up and down, a little and slowly but clearly. One pixel was too little to see. Grey and still when there are none, and left out while Bolla can't tell.

All of it follows Dalamud's setting for reduced motion.

Pride is flags and nothing else: scenes in a flag's colours were turned down. A flag fills the bubble and keeps its exact colours, whatever colour the bubble has. It is satin that waves, with folds of light and shade, and a broad calm fold lies behind the name and the status. So they are as easy to read there as anywhere else.

## Before you build

Show a new or redone screen as a picture, or as something to click, before you build it. Small changes don't need that.
