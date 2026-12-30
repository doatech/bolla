namespace Bolla.Ui;

// Everything Bolla says about what is sent and what is agreed to. Must stay true to the code: change both in the same commit.
// Each point starts with what Bolla does for the player and then says what it needs for that, also what that lets us know.
// "We" are those who run the server. One word for one thing: "status" is what a player writes, "online status" is AFK, busy and so on.
internal static class PrivacyText
{
    // Whoever agreed to other terms is asked again only when OwnCharacter.CurrentTerms goes up. The start screen has InShort above these.
    public static readonly (string Title, string Text)[] Terms =
    [
        ("Who sees your profile",
            "Anyone nearby who uses Bolla can open your profile and see that you're online. Your friends can open it from anywhere and also see your job and online status. You can set your whole profile or parts of it to \"Friends only\"."),
        ("Rules",
            "Harassment, hate, impersonation, stalking, illegal content and other people's private info aren't allowed. If you do any of that anyway, we can delete your profile and ban your character."),
        ("No warranty",
            "Bolla is a free hobby project made with care, but bugs, downtime and a lost friend list can still happen, so you use it at your own risk."),
    ];

    public const string Needs = "What Bolla needs to work";
    // In the settings, where the rest is one click away.
    public const string NeedsInOneLine = "To show you profiles, our server needs your IP address, your character and who's near you.";

    // Each on a line of its own, above the full text and on the start screen. Those who agreed before 0.2.60 were not told there about the players around them.
    public static readonly string[] InShort =
    [
        "To answer you when you connect, our server needs your IP address just like any website does, and it also uses the address to stop abuse.",
        "To show you the profiles of players nearby, Bolla sends our server one code for your character and one short code for each player nearby. Because we run the server, we can find out your character's name and which Bolla users are around you from those codes.",
        "To show you pictures, Bolla loads them straight from Discord or Postimages, so those sites see your IP address.",
        "To let others see your profile once you share it, our server stores it along with your Free Company, and to keep your friends and blocks for next time, it stores those too. All of it stays there until you delete it, or until your character hasn't connected for 60 days.",
        "So a character you share stays yours, including on a new PC, you have to connect Discord. Our server asks Discord which account it is and keeps only a code.",
    ];

    public const string Connect = "This lets you see the profiles of players nearby.";
    public const string Share = "When you share your profile, players nearby and your friends can see it.";
    public const string NotShared = "Nobody can see your profile.";
    public const string NotSharedKept = "Nobody can see your profile, but your friends and blocks aren't lost.";
    public const string NotSharedHere = "This PC isn't sharing your profile.";
    public const string NotSharedHereKept = "This PC isn't sharing your profile, and turning sharing off doesn't delete your friends and blocks.";
    public const string UntilContinue = "Others can still see your profile until you click \"Continue\".";
    public const string StillShown = "Others can still see your profile, so stay logged in until our server has taken it down.";
    public const string BubbleStatus = "When this is off, others only see your status after they open your bubble.";
    public const string NeedsDiscord = "To share your profile, you need to connect Discord first, but you only have to do it once. That also lets you get your profile back on a new PC by connecting the same Discord account there.";
    public const string OpenOther = "Bolla doesn't know where this link goes, so check the address before you open it.";
    public const string Offline = "When this is on, you look offline to everyone in Bolla, including your friends, and your bubble is gone too.";

    // While requests are only taken from players near this one: nobody counts as near then.
    public const string NoneOffline = "You won't get any friend requests while you appear offline.";
    public const string NoneNotShared = "You won't get any friend requests while your profile isn't shared.";

    public const string StillOpen = "Your friends can still open your profile even while you're not connected.";
    public const string SendClaim = "To get your character back, send us the claim code in a private message.";

    public const string WhoAsks = "Bolla has no way to check who's really behind a friend request.";

    public const string Deletes = "This deletes your profile, friends, requests and blocks from our server, and it can't be undone.";
    public const string Deleting = "Deleting...";
    public const string NotDeletedYet = "Your data isn't deleted yet, so don't log out until it is.";

    // Not why: the server only says that nothing is registered to this PC. Another PC may have the character now, with everything this one had,
    // or an earlier try got through and only its answer was lost.
    public const string NothingToDelete = "There's nothing left of that character on our server that this PC can delete. If you've used Bolla with that character on another PC since, the data might still be there, and you'd need to delete it from that other PC.";

    public static string DeleteData(string character) =>
        $"Do you want to delete everything our server has saved for {character}? You'll lose your friends and blocks, but your profile stays on this PC.";

    public static readonly (string Title, string[] Text)[] Full =
    [
        ("Your character",
        [
            "To show you players who also have you around them, and to know whose profile, friends and blocks are yours, the server has to know which character you are. So when you connect, Bolla sends it a hash: a code made from your character's name and home world.",
            "The hash is no secret. We run the server, so we can work out your character's name and home world from it, and see it together with your IP address.",
            "To answer, the server needs your IP address, as any website does. It also uses it to stop abuse.",
            "Bolla doesn't need the world and zone you're in, or your position there. They are not sent.",
        ]),
        ("Players around you",
        [
            "To show you who around you has a profile, and them yours, Bolla has to ask the server about those players. So it makes such a hash for each player loaded around you as well, and sends the first four letters or digits of it. "
            + "It does so about every 10 seconds, and sooner when someone new loads in or your online status changes, but only while bubbles can be shown or yours can be seen. It also does when you send a friend request.",
            "Four are enough to find the profiles, and don't say who it is: about 1 in 65,000 characters has the same four, which is hundreds in the whole game.",
            "The server answers with those of them who share and have you around them too. Bolla then downloads their profiles.",
            "We can compare the four with the profiles on the server and with everyone else who is connected, and so work out which Bolla users are in the same place as you. That includes those who don't share.",
            "The server never writes the four down. If you share, it keeps them in memory for up to 40 seconds. If you don't, it doesn't keep them at all.",
        ]),
        ("When you share your profile",
        [
            "To keep your character yours, also on a new PC, Bolla registers it with your Discord account first. What happens then is under \"Connect Discord\".",
            "To show your profile to others, Bolla sends the server what you wrote, and the name and crest of your Free Company unless you turn that off.",
            "So that only you can change it, Bolla also sends a key that proves the profile is yours. "
            + "This key is made for this one server and this one character, from a secret that never leaves your PC.",
            "To protect all this, the server stores it encrypted: which character you are, your profile and your friends. The key to read it is kept apart from the database, so a copy of the database alone tells nobody who you are. "
            + "It hides nothing from us, because we have that key.",
        ]),
        ("When you turn sharing off",
        [
            "Nobody can open your profile any more, not even friends, and nobody sees that you're online. The server deletes what you wrote, the links to your pictures and your Free Company. All of that stays saved on this PC and is sent again when you share again. If you use Bolla on several PCs, do it on the one you last played this character on.",
            "So that you don't lose your friends, the server keeps them, with your requests and blocks, who can send you requests, the code from \"Connect Discord\" and the key that proves the profile is yours. Friends still have you in their list, as offline, and are told that you don't share. "
            + "You still see your friends and can add or block players.",
            "If the server can't be reached then, it happens later, also while another of your characters is connected. Until then, your profile stays visible.",
            "To have all of it deleted, use \"Delete\" in the danger zone.",
        ]),
        ("Who can see you",
        [
            "The server shows your profile, and that you're online, only to your friends and to players near you: those you have around you, and who have you around them. It never says where you are, and gives nobody a list of who shares.",
            "Someone with a changed copy of Bolla who knows who is around you could pretend to be near you, and see what players near you see.",
            "Anyone else who asks about you gets the same answer as for a character without a profile. Only someone who pretends to be your character learns that it is taken.",
            "So that nobody tries out many names that way, the server remembers which characters each IP address connected with that had no profile yet, or someone else's. It keeps this in memory, for up to a day.",
            "A player you blocked can't see you with the character you blocked. They can with another one, or with a changed copy of Bolla. A profile for friends only closes that gap.",
        ]),
        ("Friends only",
        [
            "What you mark \"Friends only\", the server gives to your friends alone. We can still read it.",
            "If you mark a single connection, others don't learn that you have it.",
            "The same goes for a friend you hide a connection from in My Circles. For that, the server stores who it is hidden from, as the hash of their character. "
            + "If everyone else can see the connection, that friend can too, with another character.",
            "\"Share my status in my bubble\" only decides where your status shows. When it's off, your status is still sent to the same people, for the preview and your profile. To keep it to friends, mark it \"Friends only\".",
        ]),
        ("Friends and blocks",
        [
            "So that friends see each other's names, Bolla sends your character's name and home world to the server when you add or accept one, with the hash of theirs. The server stores this, and shows your name to that player as soon as they share a profile.",
            "It doesn't tell you whether they do. A request to someone without Bolla stays open until you cancel it or delete your data, and we could work out their name from the hash.",
            "You choose who can send you requests: everyone, only players near you, or nobody. The server keeps your choice. It also keeps the requests you don't want and shows them if you change it. The other player isn't told.",
            "To tell who is near, Bolla also sends the four letters or digits of the players around you when you send a request. While the request is open, the server stores whether you two were near each other when you sent it. "
            + "Someone who only takes requests from players near them can tell from yours that you were.",
            "To keep friend requests from worlds that don't exist out of your list, Bolla sends the list of worlds your game has when it fetches your requests.",
            "The server can't check that a player really has the character they use Bolla with.",
            "To show your friends what you're up to, Bolla also sends your online status while you share (online, AFK, busy, in party, role-playing or camera mode, as in the game) and, unless you turn that off, your job. "
            + "The server shows both to them, and keeps them only while you're online.",
            "To keep players you blocked away from your profile, the server stores whom you blocked, and so does this PC. Bolla sends it to the server with your profile, so that they stay blocked if the server has forgotten you.",
        ]),
        ("While you're online",
        [
            "To show you news right away, Bolla keeps a line to the server open while you're connected and share. Over it, the server only says that there is something new, never what. Bolla then asks, as it does every 10 seconds.",
            "The server only says so about something you get to see anyway. When it's about you, only those who see you, or whom you send a friend request, get that signal.",
            "To know where to send that signal, and to stop abuse, the server keeps in memory which character the line belongs to and your IP address, for as long as it is open.",
        ]),
        ("What stays on this PC",
        [
            "Your notes, your Circles with who is in them, who you hid, and the looks you saved as presets.",
            "Who your friends are is also kept here, to take them out of your Circles when a friend connection ends.",
        ]),
        ("All your characters",
        [
            "Each character has its own profile, friends, Circles, and switches for connecting and sharing. Nothing is sent for one before you agreed with it. The other settings, your notes and who you hid are the same for all of them.",
            "Other players aren't told which characters are yours. But the same texts, pictures or links on two of them give it away. We also see the same IP address, and the same Discord account when they are registered.",
        ]),
        ("Turning Connect off, and deleting",
        [
            "If you turn Connect off while you share, you just stop being shown as online. Your profile stays on the server, and your friends can still open it. What you change meanwhile is sent when you connect again.",
            "\"Delete\" in the danger zone deletes everything the server stores of this character: its profile, friends, the requests you sent, blocks and the code from \"Connect Discord\". It also turns sharing off and empties My Circles. "
            + "If you use Bolla on several PCs, do it on the one you last played this character on.",
            "If the server can't be reached then, it happens later, also while another of your characters is connected.",
            "A request or block that another player made for you stays with them.",
            "What was deleted can stay in encrypted backups of the server for up to a few weeks.",
            "If this character doesn't connect for 60 days, all of that is deleted too, also while you don't share. When you come back and share, Bolla publishes it again and blocks the same players again, if Discord is still connected. Friends have to be added again.",
        ]),
        ("Connections",
        [
            "Nobody checks that an account or a page belongs to the player who shows it. Under \"Other\", players can enter any https address.",
            "Bolla shows you all of that address and asks before it opens. Nothing is loaded before that. A site you open in your browser sees your IP address, as always.",
        ]),
        ("Connect Discord",
        [
            "Nothing of this happens before you click \"Connect Discord\" and approve it on Discord's page. Bolla then asks Discord for your name, ID, picture and banner. Discord also sends a few other details, such as your language, which Bolla ignores. Bolla doesn't ask for your email address, messages, friends or servers.",
            "To keep a character you share yours, Bolla registers it: it sends our server a pass for your Discord account, which can read the same things and nothing more. "
            + "Our server asks Discord with it whose account it is, and so sees your Discord name, ID, picture and those other details for a moment. It keeps none of that, and not the pass either.",
            "What it stores is a code for each character, made from your Discord ID and that character. The code doesn't say who you are or which characters are yours. "
            + "But because we have the key, we can check whether a Discord ID that we know fits a character. A Discord picture in a profile contains such an ID.",
            "On a new PC, you get your characters back with the same Discord account. So can whoever gets into that account, so protect it well. Once you delete a character's data, or it is deleted after 60 days, anyone can register it.",
            "If we ban a character, we keep its code, so that the same person can't share another one.",
            "You stay connected until you disconnect, with all your characters. For that, Bolla keeps your Discord name and a key to ask Discord again, only on this PC and encrypted for your Windows user, so that a copy is of no use on another PC. "
            + "Other programs that you run could still read it. On Linux and Mac, the encryption hardly protects it.",
            "Bolla asks Discord again when you click \"Connect Discord\" or one of the \"Update\" buttons, and when it registers a character.",
            "\"Disconnect\" ends Bolla's access at Discord and deletes what it kept on this PC. Characters that are shared stay so. \"Delete\" in the danger zone deletes the code. If Discord can't be reached then, Bolla tells you, and you can remove it there under Authorized Apps.",
            "Name, picture and banner become part of your profile only when you save it.",
        ]),
        ("Pictures",
        [
            "To show pictures, Bolla loads them straight from Discord or Postimages, which then see your IP address and which picture it is. We don't store them, and you can turn them off.",
            "Pictures in the bubbles around you load by themselves, the others when you open a preview or a profile.",
            "A link to a Discord picture contains its owner's Discord user ID.",
        ]),
    ];
}
