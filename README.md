# Bolla

Bolla is a free Final Fantasy XIV plugin that runs in Dalamud. Once you set up a profile, other players around you who also use Bolla see a small bubble above your character and can click it to open your profile, while your friends can open it from anywhere. It's made in our free time and it's still in beta, so things can change or break.

![Twelve of the moving backgrounds you can pick for your bubble](docs/pops.png)

## Install

You need XIVLauncher with Dalamud to run Bolla. Because it isn't in Dalamud's default plugin list, you add our link once, and from then on it updates just like your other plugins.

1. Type `/xlsettings` in the game, open "Experimental" and add this link under "Custom Plugin Repositories":
   `https://bolla.dev/plugin/repo.json`
2. Tick it as enabled and save.
3. Type `/xlplugins`, search for Bolla and install it. `/bolla` opens the window.

## What Bolla sends

To show profiles on your screen, our server needs your IP address, a code for your character and a short code for each nearby player. If you want to share your own profile, you need to connect Discord. Bolla doesn't send anything until you agree in the plugin, and you do that separately for each character. Your world, zone and position are never sent, but because we run our server, we could figure out your character's name and which Bolla users are around you. All the code for Bolla and our server is right here, so anyone can check this.

The whole list is on the [privacy page](https://bolla.dev/privacy).

## Questions, bugs and ideas

Anyone is welcome to report a bug or suggest an idea, either by opening an [issue](https://github.com/doatech/bolla/issues/new/choose) or by talking to us on the [Discord server](https://discord.gg/q3MrMVny9Q). Issues are public, so don't put other players' character names or profiles in them. If a profile breaks the rules, send a private message to a moderator on Discord or email bolla@sent.com instead. If you find a security problem, email bolla@sent.com rather than opening an issue.

You can change Bolla for yourself under the licence, though we aren't taking code from other people right now, so only we can open pull requests here. Reporting a bug or suggesting an idea helps the most.

## The code

Every version is under [Releases](https://github.com/doatech/bolla/releases), with a list of what changed.

- [How Bolla works](docs/how-it-works.md): a tour of the code
- [What Bolla protects](docs/SECURITY.md): the rules for privacy and security, and the risks we accept
- [The server](server/README.md): its API, and how to run one yourself
- [AGENTS.md](AGENTS.md): how to build and test

Bolla is under the [GNU Affero General Public License, version 3 only](LICENSE). The fonts and the emoji list keep [their own licences](Bolla/Ui/Fonts/).
