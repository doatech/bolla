# Bolla

Bolla is a small Dalamud plugin for Final Fantasy XIV. You make a profile that feels like you, with your own pictures, colours and texts, and a personalised bubble sits over your character's head. Once you share your profile, players nearby who also use Bolla can click the bubble to open it, and your friends can open it from anywhere.

Bolla is free, and we make it in our free time. It's still in beta, so things can change or break.

![Twelve of the moving backgrounds you can pick for your bubble](docs/pops.png)

## Install

You need XIVLauncher with Dalamud. Bolla isn't in Dalamud's own plugin list, so you add our link once. After that, it updates like your other plugins.

1. Type `/xlsettings` in the game, open "Experimental" and add this link under "Custom Plugin Repositories":
   `https://bolla.dev/plugin/repo.json`
2. Tick it as enabled and save.
3. Type `/xlplugins`, search for Bolla and install it. `/bolla` opens the window.

## What Bolla sends

Bolla doesn't send anything until you agree in the plugin, and you do that separately for each character. To show you profiles, our server needs your IP address, a code for your character and a short code for each player nearby. To share your own profile, you connect Discord.

Your world, zone and position are never sent. We run the server, so we could still work out your character's name and which Bolla users are around you. All the code for Bolla and our server is right here, so anyone can check this.

The whole list is on the [privacy page](https://bolla.dev/privacy).

## Questions, bugs and ideas

If you find a bug or have an idea, open an [issue](https://github.com/doatech/bolla/issues/new/choose) or talk to us on the [Discord server](https://discord.gg/q3MrMVny9Q). Issues are public, so leave other players' character names and profiles out of them.

If a profile breaks the rules, send a private message to a moderator on Discord or email bolla@sent.com. If you find a security problem, email bolla@sent.com and don't open an issue.

You can change Bolla for yourself under the licence. We aren't taking code from other people right now, so only we can open pull requests here. Bug reports and ideas help us the most.

## The code

Every version is under [Releases](https://github.com/doatech/bolla/releases), with a list of what changed.

- [How Bolla works](docs/how-it-works.md): a tour of the code
- [What Bolla protects](docs/SECURITY.md): the rules for privacy and security, and the risks we accept
- [The server](server/README.md): its API, and how to run one yourself
- [AGENTS.md](AGENTS.md): how to build and test

Bolla is under the [GNU Affero General Public License, version 3 only](LICENSE). The fonts and the emoji list keep [their own licences](Bolla/Ui/Fonts/).
