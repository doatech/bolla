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
            "Players nearby who use Bolla can open your profile and see that you're online. Your friends can open it from anywhere, and they also see your job and online status. You can set your whole profile or parts of it to \"Friends only\"."),
        ("Rules",
            "Don't harass, stalk or impersonate anyone, and don't post hate, illegal content or other people's private info. If you do any of this, we can delete your profile and ban your character."),
        ("No warranty",
            "Bolla is a free hobby project, made with care. It can still have bugs, go offline or lose your friend list, so you use it at your own risk."),
    ];

    public const string Needs = "What Bolla needs to work";
    // In the settings, where the rest is one click away.
    public const string NeedsInOneLine = "To show you profiles, our server needs your IP address, your character and who's near you.";

    // Each on a line of its own, above the full text and on the start screen. Those who agreed before 0.2.60 were not told there about the players around them.
    public static readonly string[] InShort =
    [
        "When you connect, our server needs your IP address to answer you, like any website does. It also uses the address to stop abuse.",
        "To show you the profiles of players nearby, Bolla sends our server one code for your character and one short code for each player nearby. We run the server, so from those codes we can find out your character's name and which Bolla users are around you.",
        "To show you pictures, Bolla loads them straight from Discord or Postimages, so those sites see your IP address.",
        "When you share your profile, our server stores it with your Free Company so that others can see it. It also stores your friends and blocks for next time. All of it stays there until you delete it, or until your character hasn't connected for 60 days.",
        "To share a character, you have to connect Discord. That way it stays yours, even on a new PC. Our server asks Discord which account it is and keeps only a code.",
    ];

    public const string Connect = "See the profiles of players nearby.";
    public const string Share = "When you share your profile, players nearby and your friends can see it.";
    public const string NotShared = "Nobody can see your profile.";
    public const string NotSharedKept = "Nobody can see your profile. You keep your friends and blocks.";
    public const string NotSharedHere = "This PC isn't sharing your profile.";
    public const string NotSharedHereKept = "This PC isn't sharing your profile. Turning sharing off doesn't delete your friends and blocks.";
    public const string UntilContinue = "Others can still see your profile until you click \"Continue\".";
    public const string StillShown = "Others can still see your profile. Stay logged in until our server has taken it down.";
    public const string BubbleStatus = "When this is off, others only see your status after they open your bubble.";
    public const string NeedsDiscord = "To share your profile, connect Discord first. You only have to do this once. On a new PC, connect the same Discord account to get your profile back.";
    public const string OpenOther = "Bolla doesn't know where this link goes. Check the address before you open it.";
    public const string Offline = "When this is on, you look offline to everyone in Bolla, even your friends. Your bubble is hidden too.";

    // While requests are only taken from players near this one: nobody counts as near then.
    public const string NoneOffline = "You won't get any friend requests while you appear offline.";
    public const string NoneNotShared = "You won't get any friend requests while your profile isn't shared.";

    public const string StillOpen = "Your friends can still open your profile while Connect is off.";
    public const string SendClaim = "To get your character back, send us the claim code in a private message.";

    public const string WhoAsks = "Bolla can't check who's really behind a friend request.";

    public const string Deletes = "This deletes your profile, friends, requests and blocks from our server. You can't undo it.";
    public const string Deleting = "Deleting...";
    public const string NotDeletedYet = "Your data isn't deleted yet. Stay logged in until it is.";

    // Not why: the server only says that nothing is registered to this PC. Another PC may have the character now, with everything this one had,
    // or an earlier try got through and only its answer was lost.
    public const string NothingToDelete = "There's nothing left of that character on our server that this PC can delete. If you've used Bolla with that character on another PC since, the data might still be there. In that case, delete it from that PC.";

    public static string DeleteData(string character) =>
        $"Delete everything our server has saved for {character}? You'll lose your friends and blocks. Your profile stays on this PC.";

    public static readonly (string Title, string[] Text)[] Full =
    [
        ("Your character",
        [
            "To show you players who also have you around them, our server has to know which character you are. It also needs that to know which profile, friends and blocks are yours. So when you connect, Bolla sends it a hash: a code made from your character's name and home world.",
            "The hash is no secret. We run the server, so we can work out your character's name and home world from it. We can also see it together with your IP address.",
            "To answer you, our server needs your IP address, like any website does. It also uses the address to stop abuse.",
            "Bolla doesn't need to know the world and zone you're in, or your position there. It doesn't send them.",
        ]),
        ("Players around you",
        [
            "To show you who around you has a profile, and to show them yours, Bolla has to ask our server about those players. So it makes a hash like that for each player loaded around you too, and sends the first four letters or digits of it. "
            + "It does this about every 10 seconds, and sooner when someone new loads in or your online status changes, but only while bubbles can be shown or yours can be seen. It also does it when you send a friend request.",
            "Those four are enough to find the profiles, but they don't say who it is. About 1 in 65,000 characters has the same four, and that's hundreds in the whole game.",
            "Our server answers with those of them who share and also have you around them. Bolla then downloads their profiles.",
            "We can compare the four with the profiles on our server and with everyone else who is connected. That way, we can work out which Bolla users are in the same place as you, including those who don't share.",
            "Our server never writes the four down. If you share, it keeps them in memory for up to 40 seconds. If you don't, it doesn't keep them at all.",
        ]),
        ("When you share your profile",
        [
            "To keep your character yours, even on a new PC, Bolla registers it with your Discord account first. What happens then is under \"Connect Discord\".",
            "To show your profile to others, Bolla sends our server what you wrote. It also sends the name and crest of your Free Company, unless you turn that off.",
            "So that only you can change it, Bolla also sends a key that proves the profile is yours. "
            + "This key is made for this one server and this one character, from a secret that never leaves your PC.",
            "To protect all this, our server stores it encrypted: which character you are, your profile and your friends. The key to read it is kept apart from the database, so a copy of the database alone tells nobody who you are. "
            + "The encryption hides nothing from us, because we have that key.",
        ]),
        ("When you turn sharing off",
        [
            "Nobody can open your profile any more, not even friends, and nobody sees that you're online. Our server deletes what you wrote, the links to your pictures and your Free Company. All of that stays saved on this PC and is sent again when you share again. If you use Bolla on several PCs, turn sharing off on the one you last played this character on.",
            "You don't lose your friends, because our server keeps them. It also keeps your requests and blocks, who can send you requests, the code from \"Connect Discord\" and the key that proves the profile is yours. Friends still have you in their list, as offline, and are told that you don't share. "
            + "You still see your friends and can add or block players.",
            "If our server can't be reached at that moment, this happens later, even if another of your characters is connected by then. Until then, your profile stays visible.",
            "To have all of it deleted, use \"Delete\" in the danger zone.",
        ]),
        ("Who can see you",
        [
            "Our server shows your profile, and that you're online, only to your friends and to players near you. Near you means that you have them around you, and that they have you around them. Our server never says where you are, and gives nobody a list of who shares.",
            "Someone with a changed copy of Bolla who knows who is around you could pretend to be near you, and see what players near you see.",
            "Anyone else who asks about you gets the same answer as for a character without a profile. Only someone who pretends to be your character learns that it is taken.",
            "To stop anyone from trying out many names that way, our server remembers which characters each IP address connected with that had no profile yet, or someone else's. It keeps this in memory, for up to a day.",
            "A player you blocked can't see you with the character you blocked. They still can with another character, or with a changed copy of Bolla. Setting your whole profile to \"Friends only\" closes that gap.",
        ]),
        ("Friends only",
        [
            "Our server gives what you mark \"Friends only\" to your friends alone. We can still read it.",
            "If you mark a single connection, others don't learn that you have it.",
            "The same goes for a friend you hide a connection from in My Circles. For that, our server stores who it is hidden from, as the hash of their character. "
            + "If everyone else can see the connection, that friend can too, with another character.",
            "\"Share my status in my bubble\" only decides where your status shows. When it's off, your status is still sent to the same people, for the preview and your profile. To keep it to friends, mark it \"Friends only\".",
        ]),
        ("Friends and blocks",
        [
            "So that friends see each other's names, Bolla sends our server your character's name and home world when you add or accept a friend, together with the hash of their character. Our server stores this, and shows your name to that player as soon as they share a profile.",
            "Our server doesn't tell you whether they share one. A request to someone without Bolla stays open until you cancel it or delete your data. We could work out their name from the hash.",
            "You choose who can send you requests: everyone, only players near you, or nobody. Our server keeps your choice. It also keeps the requests you don't want and shows them if you change it. The other player isn't told.",
            "To tell who is near, Bolla also sends the four letters or digits of the players around you when you send a request. While the request is open, our server stores whether you two were near each other when you sent it. "
            + "Someone who only takes requests from players near them can tell from yours that you were near them.",
            "When Bolla fetches your requests, it sends the list of worlds your game has. That keeps friend requests from worlds that don't exist out of your list.",
            "Our server can't check that a player really has the character they use Bolla with.",
            "To show your friends what you're up to, Bolla also sends your online status while you share (online, AFK, busy, in party, role-playing or camera mode, as in the game) and, unless you turn that off, your job. "
            + "Our server shows both to them, and keeps them only while you're online.",
            "To keep players you blocked away from your profile, our server stores who you blocked, and so does this PC. Bolla sends it to our server with your profile, so that they stay blocked if our server has forgotten you.",
        ]),
        ("While you're online",
        [
            "To show you news right away, Bolla keeps a line to our server open while you're connected and sharing. Over it, our server only says that there's something new, never what. Bolla then asks for it, as it does every 10 seconds anyway.",
            "Our server only says so about something you get to see anyway. When it's about you, only those who see you, or who you send a friend request to, get that signal.",
            "To know where to send that signal, and to stop abuse, our server keeps in memory which character the line belongs to and your IP address. It does that for as long as the line is open.",
        ]),
        ("What stays on this PC",
        [
            "Your notes, your Circles and who is in them, who you hid, and the looks you saved as presets stay on this PC.",
            "Bolla also keeps here who your friends are, to take them out of your Circles when a friend connection ends.",
        ]),
        ("All your characters",
        [
            "Each character has its own profile, friends, Circles, and switches for connecting and sharing. Nothing is sent for a character until you've agreed with that character. The other settings, your notes and who you hid are the same for all of them.",
            "Other players aren't told which characters are yours. But if two of them have the same texts, pictures or links, that gives it away. We also see the same IP address, and the same Discord account when they are registered.",
        ]),
        ("Turning Connect off, and deleting",
        [
            "If you turn Connect off while you share, you just stop being shown as online. Your profile stays on our server, and your friends can still open it. What you change in the meantime is sent when you connect again.",
            "\"Delete\" in the danger zone deletes everything our server stores for this character: its profile, friends, the requests you sent, blocks and the code from \"Connect Discord\". It also turns sharing off and empties My Circles. "
            + "If you use Bolla on several PCs, click \"Delete\" on the one you last played this character on.",
            "If our server can't be reached at that moment, this happens later, even if another of your characters is connected by then.",
            "A request or block that another player made for you stays with them.",
            "What was deleted can stay in encrypted backups of our server for up to a few weeks.",
            "If this character doesn't connect for 60 days, all of that is deleted too, even if you don't share. When you come back and share, Bolla publishes your profile again and blocks the same players again, if Discord is still connected. You have to add your friends again.",
        ]),
        ("Connections",
        [
            "Nobody checks that an account or a page belongs to the player who shows it. Under \"Other\", players can enter any https address.",
            "Bolla shows you the whole address and asks before it opens. Nothing is loaded before that. A site you open in your browser sees your IP address, like any site you visit.",
        ]),
        ("Connect Discord",
        [
            "None of this happens before you click \"Connect Discord\" and approve it on Discord's page. Bolla then asks Discord for your name, ID, picture and banner. Discord also sends a few other details, such as your language, which Bolla ignores. Bolla doesn't ask for your email address, messages, friends or servers.",
            "When you share a character, Bolla registers it so that it stays yours. For that, it sends our server a pass for your Discord account, which can read the same things and nothing more. "
            + "With that pass, our server asks Discord whose account it is, and so sees your Discord name, ID, picture and those other details for a moment. It keeps none of that, and not the pass either.",
            "Our server stores a code for each character, made from your Discord ID and that character. The code doesn't say who you are or which characters are yours. "
            + "But because we have the key, we can check whether a Discord ID that we know fits a character. A Discord picture in a profile contains such an ID.",
            "On a new PC, you get your characters back with the same Discord account. Anyone who gets into that account can do the same, so protect it well. Once you delete a character's data, or it is deleted after 60 days, anyone can register it.",
            "If we ban a character, we keep its code, so that the same person can't share another one.",
            "You stay connected until you disconnect, with all your characters. For that, Bolla keeps your Discord name and a key to ask Discord again, only on this PC and encrypted for your Windows user, so that a copy is of no use on another PC. "
            + "Other programs that you run could still read it. On Linux and Mac, the encryption hardly protects it.",
            "Bolla asks Discord again when you click \"Connect Discord\" or one of the \"Update\" buttons, and when it registers a character.",
            "\"Disconnect\" ends Bolla's access to your Discord account and deletes the name and key that Bolla kept for it on this PC. Characters you share stay shared. \"Delete\" in the danger zone deletes the code. If Discord can't be reached when you disconnect, Bolla tells you, and you can remove it on Discord under Authorized Apps.",
            "Name, picture and banner become part of your profile only when you save it.",
        ]),
        ("Pictures",
        [
            "To show pictures, Bolla loads them straight from Discord or Postimages, which then see your IP address and which picture it is. We don't store the pictures, and you can turn them off.",
            "Pictures in the bubbles around you load by themselves. The others load when you open a preview or a profile.",
            "A link to a Discord picture contains its owner's Discord user ID.",
        ]),
    ];
}
