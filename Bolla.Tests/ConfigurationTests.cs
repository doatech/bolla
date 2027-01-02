using System.Collections;
using System.Reflection;
using Bolla.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Bolla.Tests;

// The settings hold the secret that proves a profile is ours: whoever loses it can't change or delete the profile any more.
public class ConfigurationTests : IDisposable
{
    // As PluginConfigurations in Dalamud. It writes the names of our classes into the file, so those can't be renamed or moved.
    private static readonly JsonSerializerSettings Dalamud = new()
    {
        TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple, TypeNameHandling = TypeNameHandling.Objects,
    };
    private static readonly string Alice = Ident.ForCharacter("Alice Example", 73), Bob = Ident.ForCharacter("Bob Example", 73);

    private readonly List<Configuration> saved = [], loaded = [];
    private readonly DirectoryInfo folder;

    public ConfigurationTests()
    {
        Plugin.PluginInterface.Stored = null;
        Plugin.PluginInterface.Saving = config => saved.Add((Configuration)config);
        folder = Directory.CreateTempSubdirectory("bolla-tests");
        // As in Dalamud: the file, and next to it a folder with the plugin's name.
        Plugin.PluginInterface.ConfigFile = new(Path.Combine(folder.FullName, "Bolla.json"));
        Plugin.PluginInterface.ConfigDirectory = folder.CreateSubdirectory("Bolla");
    }

    public void Dispose()
    {
        // It saves in the background, and what is still on its way would land in the next test.
        loaded.ForEach(config => config.FinishSaving());
        Plugin.PluginInterface.Saving = null;
        (Plugin.PluginInterface.Failing, Plugin.PluginInterface.Backup) = (null, null);
        folder.Delete(recursive: true);
    }

    // The classes are in another assembly here than in the game.
    private static string InTests(string file) => file.Replace(", Bolla\"", ", Bolla.Tests\"").Replace(", Bolla]", ", Bolla.Tests]");

    private Configuration Load(string file)
    {
        Plugin.PluginInterface.Stored = JsonConvert.DeserializeObject<global::Dalamud.Configuration.IPluginConfiguration>(InTests(file), Dalamud);
        loaded.Add(Configuration.Load());
        return loaded[^1];
    }

    [Fact]
    public void EverythingInASavedFileIsLoadedAndSavedAgain()
    {
        // From 0.2.39. A setting that is renamed or of another type needs a conversion in Repair, and its own test: don't change the file for it.
        var file = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "saved-settings.json"));

        var config = Load(file);
        config.Save();
        config.FinishSaving();

        var now = JObject.Parse(JsonConvert.SerializeObject(Assert.Single(saved), Dalamud));
        // Version goes up. Agreed is no setting: it is worked out from AgreedTerms, and false for everyone again when CurrentTerms goes up.
        // HideOnline is part of Invisible now. IsWithheld was worked out as well, and is gone.
        // Pictures no longer come from Imgur, so a link to one is dropped.
        Assert.All(JObject.Parse(InTests(file)).Descendants().OfType<JValue>().Where(value => value.Parent is not JProperty { Name: nameof(OwnCharacter.Agreed) or nameof(Configuration.Version) or nameof(Configuration.HideOnline) or "IsWithheld" } && !$"{value}".StartsWith("https://i.imgur.com/")), value =>
            Assert.True(JToken.DeepEquals(value, now.SelectToken(value.Path)), $"{value.Path}: {value} became {now.SelectToken(value.Path)}"));
        Assert.All(config.Characters.Values, character => Assert.Equal(("", ""), (character.Profile.Avatar, character.Profile.Banner)));
    }

    [Fact]
    public void PicturesAndHowTheyAreCutAreKept()
    {
        var (avatar, banner) = ("https://i.postimg.cc/AbCdE123/picture.png", "https://cdn.discordapp.com/banners/123456789012345678/0123456789abcdef0123456789abcdef.png");
        var before = new Configuration { Characters = { [Alice] = new() { Profile = new() { Avatar = avatar, Banner = banner, AvatarFrame = new(200, 1, 2), BannerFrame = new(150, 3, 4) } } } };

        var profile = Load(JsonConvert.SerializeObject(before, Dalamud)).Characters[Alice].Profile;

        Assert.Equal((avatar, banner, new PictureFrame(200, 1, 2), new PictureFrame(150, 3, 4)), (profile.Avatar, profile.Banner, profile.AvatarFrame, profile.BannerFrame));
    }

    [Fact]
    public void TheSecretIsMadeOnceAndSavedAtOnce()
    {
        var config = Configuration.Load();
        config.FinishSaving();

        Assert.Matches("^[A-Za-z0-9_-]{43}$", config.Secret);
        Assert.Equal(config.Secret, Assert.Single(saved).Secret);

        Plugin.PluginInterface.Stored = saved[0];
        Assert.Equal(config.Secret, Configuration.Load().Secret);
        Assert.Single(saved);
        Plugin.PluginInterface.Stored = null;
        var other = Configuration.Load();
        other.FinishSaving(); // or it lands in the next test
        Assert.NotEqual(config.Secret, other.Secret);
    }

    [Theory]
    [InlineData(1, "https://bolla.frieren.pro", "https://bolla.dev")]
    [InlineData(3, "https://bolla.frieren.pro", "https://bolla.dev")]
    [InlineData(3, "https://example.com", "https://bolla.dev")]
    [InlineData(3, "http://127.0.0.1:9999", "https://bolla.dev")]
    [InlineData(3, "not a url", "https://bolla.dev")]
    [InlineData(3, "", "https://bolla.dev")]
    [InlineData(3, "https://bolla.dev", "https://bolla.dev")]
    public void AServerThatIsNotOfferedIsLeftAndTheSecretStays(int version, string url, string expected)
    {
        var config = Load($$"""{"$type":"Bolla.Configuration, Bolla","Version":{{version}},"ServerUrl":"{{url}}","Secret":"mine"}""");

        Assert.Equal((4, expected, "mine"), (config.Version, config.ServerUrl, config.Secret));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void NobodyWhoWasHiddenBecomesVisible(bool invisible, bool offline, bool expected)
    {
        var config = Load($$"""{"$type":"Bolla.Configuration, Bolla","Version":3,"Invisible":{{(invisible ? "true" : "false")}},"HideOnline":{{(offline ? "true" : "false")}}}""");
        Assert.Equal((expected, false), (config.Invisible, config.HideOnline));

        // Turned off later, it stays off.
        config.Invisible = false;
        config.Repair();
        Assert.False(config.Invisible);
    }

    [Fact]
    public void TheBubblesKeepTheirHeightUntilTheyAreReset()
    {
        // The card had a height of its own for a while.
        var config = Load("""{"$type":"Bolla.Configuration, Bolla","Version":3,"PillOffset":-5.0,"CardOffset":40.0}""");
        Assert.Equal(-5f, config.PillOffset);

        (config.BubblePictureOnly, config.PreviewOnClick, config.ShareBubbleStatus) = (true, false, false);
        config.ResetBubbles();
        Assert.True(config.HasDefaultBubbles);
        // That one is about what others see, and stays.
        Assert.Equal((0f, false, true, false), (config.PillOffset, config.BubblePictureOnly, config.PreviewOnClick, config.ShareBubbleStatus));
    }

    [Fact]
    public void NewPlayersSeeTheirOwnBubbleAndOthersKeepWhatTheyHad()
    {
        Assert.True(new Configuration().ShowOwnPill);
        Assert.False(Load("""{"$type":"Bolla.Configuration, Bolla","Version":3,"ShowOwnPill":false}""").ShowOwnPill);
    }

    [Fact]
    public void NewPlayersOpenThePreviewWithAClickAndOthersKeepWhatTheyHad()
    {
        Assert.True(new Configuration().PreviewOnClick);
        Assert.False(Load("""{"$type":"Bolla.Configuration, Bolla","Version":4,"PreviewOnClick":false}""").PreviewOnClick);
        Assert.True(Load("""{"$type":"Bolla.Configuration, Bolla","Version":4,"PreviewOnClick":true}""").PreviewOnClick);
        // From before there was a choice.
        Assert.False(Load("""{"$type":"Bolla.Configuration, Bolla","Version":4}""").PreviewOnClick);
    }

    [Fact]
    public void TheFreeCompanyIsTheFirstCircleToChooseAndWithoutOneTheLast()
    {
        var (me, best, raid) = (new OwnCharacter(), new FriendCircle { Name = "Best" }, new FriendCircle { Name = "Raid" });
        Assert.Equal([null], me.CircleChoices());

        me.Circles.AddRange([best, raid]);
        Assert.Equal([best, raid, null], me.CircleChoices());

        me.FreeCompany = new("Moonlight Cafe");
        var company = me.CircleChoices()[0]!;
        Assert.Equal((4, FriendCircle.Crest, 2), (me.CircleChoices().Length, company.Icon, me.Circles.Count));

        me.PutInCircle(Alice, company);
        Assert.Equal([company, best, raid], me.Circles);
        me.Circles.Reverse();
        Assert.Equal([company, raid, best, null], me.CircleChoices());
    }

    [Fact]
    public void AFriendIsInOneCircleAtMost()
    {
        var (me, best, raid) = (new OwnCharacter(), new FriendCircle { Name = "Best" }, new FriendCircle { Name = "Raid" });
        me.Circles.AddRange([best, raid]);

        me.PutInCircle(Alice, null);
        Assert.True(me.InCircles(Alice) && me.CircleOf(Alice) is null);
        me.PutInCircle(Alice, best);
        me.PutInCircle(Alice, raid);
        Assert.Same(raid, me.CircleOf(Alice));
        Assert.Empty(best.Friends);
        Assert.Empty(me.Circle);

        me.PutInCircle(Bob, raid);
        Assert.True(me.LeaveCircles(Bob));
        Assert.False(me.InCircles(Bob) || me.LeaveCircles(Bob));
        me.DeleteCircle(raid);
        Assert.False(me.InCircles(Alice));
    }

    [Fact]
    public void WhoIsNoFriendAnyMoreIsOutOfTheCircles()
    {
        Uri ours = new(BollaServer.Url), other = new("https://test.example");
        var carol = Ident.ForCharacter("Carol Example", 73);
        var (me, raid) = (new OwnCharacter(), new FriendCircle { Name = "Raid", Friends = [Alice, Bob] });
        me.Circles.Add(raid);
        me.Circle.Add(carol);

        // Left from before friends were compared at all.
        Assert.True(me.SetFriends(ours, new HashSet<string> { Alice, Bob }));
        Assert.Equal([Alice, Bob], raid.Friends);
        Assert.Empty(me.Circle);
        Assert.False(me.SetFriends(ours, new HashSet<string> { Bob, Alice }));

        Assert.True(me.SetFriends(ours, new HashSet<string> { Alice }));
        Assert.True(me.SetFriends(ours, new HashSet<string> { Alice, Bob }));
        Assert.False(me.InCircles(Bob));

        // Another server has other friends.
        Assert.True(me.SetFriends(other, new HashSet<string>()));
        Assert.Equal([Alice], raid.Friends);
        me.SetFriends(other, new HashSet<string> { carol });
        me.PutInCircle(carol, raid);
        Assert.False(me.SetFriends(ours, new HashSet<string> { Alice, Bob }));
        Assert.Equal([Alice, carol], raid.Friends);
        me.SetFriends(other, new HashSet<string>());
        Assert.Equal([Alice], raid.Friends);

        // The last one too.
        me.SetFriends(ours, new HashSet<string> { Alice });
        me.SetFriends(ours, new HashSet<string>());
        Assert.Empty(raid.Friends);
    }

    [Fact]
    public void AFriendOnAnotherServerStaysInTheCircles()
    {
        Uri ours = new(BollaServer.Url), other = new("https://test.example");
        var (me, raid) = (new OwnCharacter(), new FriendCircle { Name = "Raid", Friends = [Alice, Bob] });
        me.Circles.Add(raid);

        me.SetFriends(other, new HashSet<string> { Bob });
        me.SetFriends(ours, new HashSet<string> { Alice }); // the first from there
        Assert.Equal([Alice, Bob], raid.Friends);

        me.SetFriends(other, new HashSet<string> { Alice, Bob });
        me.SetFriends(other, new HashSet<string> { Bob });
        Assert.Equal([Alice, Bob], raid.Friends);
        me.SetFriends(ours, new HashSet<string>());
        Assert.Equal([Bob], raid.Friends);
    }

    [Fact]
    public void AServerThatLostEveryFriendEmptiesNoCircle()
    {
        Uri ours = new(BollaServer.Url);
        var (me, raid) = (new OwnCharacter(), new FriendCircle { Name = "Raid", Friends = [Alice, Bob] });
        me.Circles.Add(raid);
        me.SetFriends(ours, new HashSet<string>()); // also with the first list
        Assert.Equal([Alice, Bob], raid.Friends);

        // They come back one after the other.
        me.SetFriends(ours, new HashSet<string> { Alice, Bob });
        me.SetFriends(ours, new HashSet<string>());
        me.SetFriends(ours, new HashSet<string> { Alice });
        Assert.Equal([Alice, Bob], raid.Friends);
        me.SetFriends(ours, new HashSet<string> { Alice, Bob });
        me.SetFriends(ours, new HashSet<string> { Alice });
        Assert.Equal([Alice], raid.Friends);
    }

    [Fact]
    public void PresetsAreSavedAndRepaired()
    {
        var look = Look.Of(new Profile { Color = 1, Background = 2, Bubble = 3, Glow = 4, Pattern = "sakura", PatternInBubbleColour = true, PatternColour = 5, ShortBubble = true });
        var before = new Configuration { Characters = { [Alice] = new() { Presets = [new("Every day", look), new("", default)], LoadedPreset = 1 } } };

        var me = Load(JsonConvert.SerializeObject(before, Dalamud)).Characters[Alice];
        Assert.Equal([new("Every day", look), new("Preset 1", Look.Of(new Profile { Color = 0 }))], me.Presets);
        Assert.Equal(1, me.LoadedPreset);

        // From before there were any.
        me = Load($$"""{"$type":"Bolla.Configuration, Bolla","Secret":"mine","Characters":{"{{Alice}}": {"Online":true} } }""").Characters[Alice];
        Assert.Equal((0, -1), (me.Presets.Count, me.LoadedPreset));
    }

    [Fact]
    public void CirclesAreSavedAndRepaired()
    {
        var config = Load($$$"""
            {"$type":"Bolla.Configuration, Bolla","Secret":"mine","Characters":{"{{{Alice}}}":{"Circle":["{{{Alice}}}","{{{Bob}}}"],"Circles":[
              {"Name":"Raid group","Icon":"\u2764\uFE0F!","Open":false,"Friends":["{{{Bob}}}",null],"Order":["{{{Alice}}}",null,"{{{Bob}}}","{{{Bob}}}"]}, null,
              {"Name":null,"Icon":null,"Friends":["{{{Bob}}}"]}, {"Name":"{{{new string('a', 50)}}}","Icon":"crest","Friends":null}
            ],"FriendsOn":{"https://bolla.dev/":["{{{Bob}}}"],"https://test.example/":null}} } }
            """);

        config.Save();
        config.FinishSaving();
        var me = Assert.Single(saved).Characters[Alice];
        Assert.Equal([("Raid group", "\u2764\uFE0F", false, 1), ("", FriendCircle.FirstIcon, true, 0), (new string('a', FriendCircle.MaxName), FriendCircle.Crest, true, 0)],
            me.Circles.Select(circle => (circle.Name, circle.Icon, circle.Open, circle.Friends.Count)));
        Assert.Equal([Alice], me.Circle);
        Assert.Equal([Bob], Assert.Single(me.FriendsOn).Value);
        Assert.NotSame(config.Characters[Alice].Circles[0], me.Circles[0]);
        Assert.NotSame(config.Characters[Alice].Circles[0].Friends, me.Circles[0].Friends);
        // Without an order in the file, as from an earlier version, there is still none.
        Assert.Equal([Bob], me.Circles[0].Order);
        Assert.Null(me.Circles[1].Order);
        Assert.NotSame(config.Characters[Alice].Circles[0].Order, me.Circles[0].Order);
    }

    [Fact]
    public void ADamagedFileIsRepairedWithoutLosingTheSecret()
    {
        var config = Load($$$"""
            {
              "$type": "Bolla.Configuration, Bolla", "Secret": "mine", "ServerUrl": null, "BubbleSize": 9000, "CardSize": -1, "BubbleOpacity": 101, "Askers": 7,
              "PublishedIdents": ["{{{Alice}}}", null], "Hidden": null, "Notes": {"{{{Bob}}}": null}, "Known": {"{{{Bob}}}": {"Name": null}, "{{{Alice}}}": null},
              "Characters": {"{{{Alice}}}": {"Profile": null, "Circle": null, "Blocked": ["{{{Bob}}}", null], "FreeCompany": {"Name": ""}}, "{{{Bob}}}": null}
            }
            """);

        Assert.Equal(("mine", BollaServer.Url), (config.Secret, config.ServerUrl));
        Assert.Equal((Configuration.LargestSize, Configuration.SmallestSize, 100), (config.BubbleSize, config.CardSize, config.BubbleOpacity));
        Assert.Equal(Askers.Everyone, config.Askers);
        Assert.Equal([Alice], config.PublishedIdents);
        Assert.Empty(config.Hidden);
        Assert.Empty(config.Notes);
        Assert.Empty(config.Known);
        var (ident, me) = Assert.Single(config.Characters);
        Assert.Equal(Alice, ident);
        Assert.NotNull(me.Profile);
        Assert.Empty(me.Circle);
        Assert.Equal([Bob], me.Blocked);
        Assert.Null(me.FreeCompany);
    }

    // One that Dalamud reads as nothing (null), or can't read at all.
    private Configuration LoadDamaged(string file, bool throws, string? backup)
    {
        File.WriteAllText(Plugin.PluginInterface.ConfigFile.FullName, file);
        Plugin.PluginInterface.Failing = throws ? new TargetInvocationException(new JsonReaderException("damaged")) : null;
        Plugin.PluginInterface.Stored = throws ? null : JsonConvert.DeserializeObject<Configuration>(file);
        Plugin.PluginInterface.Backup = backup;
        loaded.Add(Configuration.Load());
        loaded[^1].FinishSaving();
        return loaded[^1];
    }

    private string[] Kept() => [.. Plugin.PluginInterface.ConfigDirectory.GetFiles().Select(file => File.ReadAllText(file.FullName))];

    private static readonly string Backup = $$$"""{"$type":"Bolla.Configuration, Bolla","Version":3,"Secret":"mine","Notes":{"{{{Alice}}}":"nice"},"Characters":{"{{{Alice}}}":{"AgreedTerms":3,"Circle":["{{{Bob}}}"]} } }""";

    [Theory]
    [InlineData("", false)]
    [InlineData("\0\0\0\0", false)]
    [InlineData("""{"Secret":"mi""", true)]
    [InlineData("""{"Version":3}""", false)]
    [InlineData("""{"Secret":null}""", false)]
    public void ADamagedFileIsReplacedByTheBackup(string file, bool throws)
    {
        var config = LoadDamaged(file, throws, Backup);

        Assert.Equal(("mine", "nice"), (config.Secret, config.Notes[Alice]));
        Assert.Equal([Bob], config.Characters[Alice].Circle);
        Assert.Equal("mine", Assert.Single(saved).Secret); // so the next start finds a whole file
        Assert.Equal([file], Kept());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("\0\0")]
    [InlineData("""{"Secret":"mi""")]
    [InlineData("""{"Version":3}""")]
    public void WithoutABackupAnEmptyFileStartsAnew(string? backup)
    {
        var config = LoadDamaged("", throws: false, backup);

        Assert.Matches("^[A-Za-z0-9_-]{43}$", config.Secret);
        Assert.Equal(config.Secret, Assert.Single(saved).Secret);
        Assert.Equal([""], Kept());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("""{"Version":3}""")]
    public void AFileThatMayStillHoldTheSecretIsNeverOverwritten(string? backup)
    {
        Assert.Throws<InvalidDataException>(() => LoadDamaged("""{"Secret":"mine",,""", throws: true, backup));
        Assert.Empty(saved);
    }

    [Fact]
    public void WithoutABackupAFileThatOnlyLostTheSecretKeepsTheRest()
    {
        var config = LoadDamaged($$$"""{"Notes":{"{{{Alice}}}":"nice"}}""", throws: false, backup: null);

        Assert.Matches("^[A-Za-z0-9_-]{43}$", config.Secret);
        Assert.Equal(("nice", config.Secret), (Assert.Single(saved).Notes[Alice], saved[0].Secret));
    }

    // Another program may only have it open for a moment.
    [Fact]
    public void AFileThatCantBeOpenedIsLeftAlone()
    {
        File.WriteAllText(Plugin.PluginInterface.ConfigFile.FullName, "{}");
        (Plugin.PluginInterface.Failing, Plugin.PluginInterface.Backup) = (new TargetInvocationException(new IOException("in use")), Backup);

        Assert.Throws<TargetInvocationException>(Configuration.Load);
        Assert.Empty(saved);
        Assert.Empty(Kept());
    }

    // "Reset plugin data" deletes the file, but Dalamud's backup is still there.
    [Fact]
    public void AfterAResetTheBackupIsNotUsed()
    {
        Plugin.PluginInterface.Backup = Backup;
        var config = Configuration.Load();
        config.FinishSaving();

        Assert.Matches("^[A-Za-z0-9_-]{43}$", config.Secret);
        Assert.Empty(config.Characters);
        Assert.Equal(config.Secret, Assert.Single(saved).Secret);
        Assert.Empty(Kept());
    }

    private static OwnCharacter Own(bool agreed, bool online, bool share) =>
        new() { AgreedTerms = agreed ? OwnCharacter.CurrentTerms : 0, Online = online, ShareProfile = share, Profile = new() { Name = "Secret name" }, Blocked = [Bob] };

    // Also when it did before the terms changed.
    [Theory]
    [InlineData(0)]
    [InlineData(OwnCharacter.CurrentTerms - 1)]
    public void ACharacterThatHasNotAgreedSendsNothing(int agreedTo)
    {
        var (alice, bob) = (Own(agreed: false, online: true, share: true), Own(agreed: true, online: true, share: false));
        alice.AgreedTerms = agreedTo;
        var config = new Configuration { Characters = { [Alice] = alice, [Bob] = bob } };

        foreach (var ident in new[] { Alice, "unknown", null })
        {
            var settings = config.RelaySettings(ident);
            Assert.False(settings.Online || settings.Share);
            Assert.Equal("", settings.Profile.Name);
            Assert.Empty(settings.Withdrawn);
            Assert.Empty(settings.Blocked!);
        }
    }

    [Fact]
    public void WhatACharacterSetIsWhatIsSent()
    {
        var config = new Configuration { Secret = "mine", Invisible = true, ShareJob = false, ShareFc = false, ShareBubbleStatus = false, Askers = Askers.Near, PublishedIdents = [Alice], Characters = { [Alice] = Own(agreed: true, online: true, share: true) } };

        var settings = config.RelaySettings(Alice);
        Assert.True(settings.Online && settings.Share && settings.Invisible);
        Assert.False(settings.ShareJob || settings.ShareFc || settings.ShareBubbleStatus);
        Assert.Equal(Askers.Near, settings.Askers);
        Assert.Equal((BollaServer.Url, "mine", "Secret name"), (settings.ServerUrl, settings.Secret, settings.Profile.Name));
        Assert.Equal([Alice], settings.PublishedIdents);
        Assert.Equal([Bob], settings.Blocked);
    }

    // What is in Withdrawn gets taken down from the server.
    [Fact]
    public void OnlyProfilesThatAreNoLongerSharedAreTakenDown()
    {
        var (sharing, stopped, unasked) = (Ident.ForCharacter("Sharing Example", 73), Ident.ForCharacter("Stopped Example", 73), Ident.ForCharacter("Unasked Example", 73));
        var config = new Configuration
        {
            Characters =
            {
                [Alice] = Own(agreed: true, online: true, share: true), [sharing] = Own(agreed: true, online: false, share: true),
                [stopped] = Own(agreed: true, online: false, share: false), [unasked] = Own(agreed: false, online: false, share: false),
            },
        };

        Assert.Equal([stopped], config.RelaySettings(Alice).Withdrawn);
        Assert.Empty(config.RelaySettings(Alice).Deleted!);
    }

    [Fact]
    public void ADeletionIsSentWhileDisconnectedOnlyForTheCharacterItself()
    {
        var config = new Configuration { Characters = { [Alice] = Own(agreed: true, online: false, share: false), [Bob] = Own(agreed: true, online: false, share: false) } };

        Assert.Equal([Alice], config.RelaySettings(Alice).Withdrawn);
        config.Characters[Alice].Online = true;
        Assert.Equal([Alice, Bob], config.RelaySettings(Alice).Withdrawn);
    }

    // Also by someone who doesn't agree to newer terms, and never one that is shared again.
    [Fact]
    public void WhatIsToBeDeletedNeedsNoConsent()
    {
        var alice = Own(agreed: false, online: true, share: true);
        alice.AgreedTerms = OwnCharacter.CurrentTerms - 1;
        (alice.Circle, alice.FriendsOn) = ([Bob], new() { ["https://bolla.dev"] = [Bob] });
        var bob = Own(agreed: true, online: true, share: false);
        var config = new Configuration { PublishedIdents = [Alice, Bob], NotShownIdents = [Bob], Characters = { [Alice] = alice, [Bob] = bob } };
        Assert.Empty(config.RelaySettings(Alice).Deleted!);

        alice.DeleteData();
        var settings = config.RelaySettings(Alice);
        Assert.False(settings.Online || settings.Share);
        Assert.Equal([Alice], settings.Deleted);
        Assert.Empty(settings.Withdrawn);
        Assert.Empty(alice.Circle);
        Assert.Empty(alice.FriendsOn);
        Assert.Equal(("Secret name", 0), (alice.Profile.Name, alice.AgreedTerms));
        // Whoever connects does it for the others too.
        Assert.Equal([Alice], config.RelaySettings(Bob).Deleted);

        Assert.True(config.SetStored(Bob, true));
        Assert.False(config.SetStored(Alice, false)); // only this one is told to the player
        Assert.True(config.SetStored(Alice, false));
        Assert.False(alice.DeletionDue);
        Assert.Equal([Bob], config.PublishedIdents);
        Assert.Empty(config.RelaySettings(Bob).Deleted!);
        Assert.True(config.SetStored(Bob, false));
        Assert.Empty(config.NotShownIdents);

        bob.DeletionDue = bob.ShareProfile = true;
        Assert.Empty(config.RelaySettings(Bob).Deleted!);
        config.FinishSaving();
    }

    [Fact]
    public void NobodyIsSaidToSeeAProfileOnlyWhenThatIsTrue()
    {
        var me = Own(agreed: true, online: true, share: true);
        var config = new Configuration { PublishedIdents = [Alice], Characters = { [Alice] = me } };
        config.Enter(Alice, "Alice Example");
        Assert.Equal(Configuration.Seen.Shared, config.SeenBy(isLate: true, isConnected: true));

        me.ShareProfile = false;
        Assert.Equal((Configuration.Seen.NobodyButKept, Configuration.Seen.Still), (config.SeenBy(isLate: false, isConnected: true), config.SeenBy(isLate: true, isConnected: true)));
        me.AgreedTerms--;
        Assert.Equal(Configuration.Seen.UntilContinue, config.SeenBy(isLate: false, isConnected: true));
        me.DeletionDue = true;
        Assert.Equal((Configuration.Seen.Nobody, Configuration.Seen.Still), (config.SeenBy(isLate: false, isConnected: true), config.SeenBy(isLate: true, isConnected: true)));

        (config.NotShownIdents, me.DeletionDue, me.AgreedTerms) = ([Alice], false, OwnCharacter.CurrentTerms);
        Assert.Equal(Configuration.Seen.NobodyButKept, config.SeenBy(isLate: true, isConnected: true));
        Assert.Equal(Configuration.Seen.NotFromHereButKept, config.SeenBy(isLate: true, isConnected: false)); // another PC may share it
        (config.NotShownIdents, config.PublishedIdents) = ([], []);
        Assert.Equal(Configuration.Seen.Nobody, config.SeenBy(isLate: true, isConnected: true));
        Assert.Equal(Configuration.Seen.NotFromHere, config.SeenBy(isLate: true, isConnected: false));
    }

    [Fact]
    public void WhoeverStoppedSharingWhenThatDeletedEverythingGetsItDeleted()
    {
        var (sharing, done) = (Ident.ForCharacter("Sharing Example", 73), Ident.ForCharacter("Done Example", 73));
        var before = new Configuration
        {
            Version = 3, PublishedIdents = [Alice, sharing],
            Characters = { [Alice] = Own(agreed: true, online: true, share: false), [sharing] = Own(agreed: true, online: true, share: true), [done] = Own(agreed: true, online: true, share: false) },
        };

        var config = Load(JsonConvert.SerializeObject(before, Dalamud));
        Assert.Equal([Alice], config.Characters.Where(character => character.Value.DeletionDue).Select(character => character.Key));

        // Not whoever stops from now on.
        config.Characters[sharing].ShareProfile = false;
        config = Load(JsonConvert.SerializeObject(config, Dalamud));
        Assert.False(config.Characters[sharing].DeletionDue);
    }

    // It is written in the background, while the game goes on changing the settings.
    [Fact]
    public void WhatIsSavedSharesNoCollectionThatCanStillChange()
    {
        var config = Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "saved-settings.json")));
        config.Save();
        config.FinishSaving();

        AssertCopied(config, Assert.Single(saved));
        AssertCopied(config.Characters[Alice], saved[0].Characters[Alice]);

        static void AssertCopied(object from, object to)
        {
            foreach (var property in from.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public).Where(p => p.PropertyType != typeof(string)))
            {
                // These are replaced as a whole, never changed.
                if (property.Name is nameof(Configuration.PublishedIdents) or nameof(Configuration.NotShownIdents) or nameof(OwnCharacter.Blocked) || property.GetValue(from) is not IEnumerable value) continue;
                Assert.False(ReferenceEquals(value, property.GetValue(to)), property.Name);
            }
        }
    }

    [Fact]
    public async Task ABurstSavesOnlyTheLatestSettingsAndIdleFramesWriteNothing()
    {
        long now = 0;
        var config = Load("""{"$type":"Bolla.Configuration, Bolla","Secret":"mine"}""");
        config.Clock = () => now;
        config.ShowOverlay = false;
        config.Save();
        now = 400;
        config.BubbleSize = 120;
        config.Save();
        now = 600;
        await config.SaveIfDueAsync();
        Assert.Empty(saved);

        now = 1000;
        await config.SaveIfDueAsync();
        var copy = Assert.Single(saved);
        Assert.False(copy.ShowOverlay);
        Assert.Equal(120, copy.BubbleSize);

        config.Save();
        now += 1000;
        await config.SaveIfDueAsync();
        now += 60_000;
        await config.SaveIfDueAsync();
        config.FinishSaving();
        Assert.Single(saved);
    }

    [Fact]
    public async Task ContinuousChangesStillReachDiskAndUnloadKeepsTheLastOne()
    {
        long now = 0;
        var config = new Configuration { Clock = () => now };
        for (; now <= 2400; now += 100)
        {
            config.PillOffset = now / 100;
            config.Save();
            await config.SaveIfDueAsync();
        }
        Assert.Equal(20f, Assert.Single(saved).PillOffset);
        config.FinishSaving();
        Assert.Equal(24f, saved[1].PillOffset);
    }

    [Fact]
    public async Task ARefusedPublicationAndUnchangedSocialDataDoNotRewriteTheFile()
    {
        var me = new OwnCharacter { FreeCompany = new("Cafe") };
        var server = new Uri(BollaServer.Url);
        me.SetFriends(server, new HashSet<string> { Bob });
        var before = new Configuration { Secret = "mine", Characters = { [Alice] = me } };
        var config = Load(JsonConvert.SerializeObject(before, Dalamud));
        long now = 0;
        config.Clock = () => now;
        var character = config.Characters[Alice];
        Assert.False(character.SetFriends(server, new HashSet<string> { Bob }));
        character.FreeCompany = new("Cafe");
        config.SetStored(Alice, true);
        config.SetStored(Alice, false);
        now = 1000;
        await config.SaveIfDueAsync();
        config.FinishSaving();
        Assert.Empty(saved);
    }

    [Fact]
    public void UnloadKeepsAnOpenNoteEvenWithoutASaveRequest()
    {
        var config = Load("""{"$type":"Bolla.Configuration, Bolla","Secret":"mine"}""");
        config.Notes[Alice] = "still typing";
        config.FinishSaving();
        Assert.Equal("still typing", Assert.Single(saved).Notes[Alice]);
    }

    [Fact]
    public async Task ChangesDuringAWriteWaitAndOnlyTheLatestIsKept()
    {
        long now = 0;
        var config = new Configuration { Clock = () => now };
        using var release = new ManualResetEventSlim();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Plugin.PluginInterface.Saving = copy =>
        {
            started.TrySetResult();
            release.Wait();
            saved.Add((Configuration)copy);
        };
        config.Notes[Alice] = "first";
        config.Save();
        now = 1000;
        var writing = config.SaveIfDueAsync();
        try
        {
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            config.Notes[Alice] = "second";
            config.Save();
            now += 1000;
            _ = config.SaveIfDueAsync();
            config.Notes[Alice] = "still typing";
        }
        finally
        {
            release.Set();
            await writing;
        }
        config.FinishSaving();
        Assert.Equal(["first", "still typing"], saved.Select(copy => copy.Notes[Alice]));
    }

    [Fact]
    public async Task AFailedWriteIsRetriedOnUnloadEvenIfNothingElseChanged()
    {
        long now = 0;
        var config = new Configuration { Secret = "mine", Clock = () => now };
        Plugin.PluginInterface.Saving = _ => throw new IOException("disk full");
        config.Save();
        now = 1000;
        await config.SaveIfDueAsync();
        Plugin.PluginInterface.Saving = copy => saved.Add((Configuration)copy);
        config.FinishSaving();

        Assert.Equal("mine", Assert.Single(saved).Secret);
    }

    [Fact]
    public void EachCharacterIsAskedForConsentOnce()
    {
        var config = new Configuration();
        Assert.True(config.Enter(Alice, "Alice Example"));
        Assert.False(config.Me.Agreed || config.HasReadTerms);
        config.Me.AgreedTerms = OwnCharacter.CurrentTerms;
        config.Me.ShareProfile = true;

        Assert.True(config.Enter(Bob, "Bob Example"));
        Assert.False(config.Me.Agreed || config.Me.ShareProfile);
        Assert.True(config.HasReadTerms);
        Assert.False(config.Enter(null, ""));
        Assert.False(config.Me.Agreed || config.Me.ShareProfile);

        Assert.False(config.Enter(Bob, "Bob Example")); // didn't agree, but was asked
        Assert.False(config.Enter(Alice, "Alice Example"));
        Assert.True(config.Me.Agreed && config.Me.ShareProfile);
        config.Me.AskedTerms = config.Me.AgreedTerms = OwnCharacter.CurrentTerms - 1;
        Assert.True(config.Enter(Alice, "Alice Example")); // new terms
        Assert.True(config.Enter(Alice, "Alice Example")); // still not agreed to them
        Assert.False(config.HasReadTerms);
        config.FinishSaving();
    }
}
