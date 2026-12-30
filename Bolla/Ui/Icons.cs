namespace Bolla.Ui;

// Phosphor glyphs in Fonts/Phosphor.ttf. The filled ones are moved up by 0x1000, since both styles use the same code points.
// The two hearts at F700 are made of its heart and the signs of its user icons. Its dice is at F702.
internal static class Icons
{
    public const char User = '\uE4C2', CaretDown = '\uE136', CaretUp = '\uE13C', CaretRight = '\uE13A', SignOut = '\uE42A', Power = '\uE3DA', Gear = '\uE270', X = '\uE4F6', Pencil = '\uE3B4',
        Note = '\uE34C', Chat = '\uE168', Users = '\uE4D6', House = '\uE2C4', Plate = '\uE2C8', Block = '\uE3DE', UserPlus = '\uE4D0', UserCheck = '\uEAFA',
        UserMinus = '\uE4CE', Clock = '\uE19A', Check = '\uE182', More = '\uE1FE', Copy = '\uE1CA', Show = '\uE220', Hide = '\uE224', Palette = '\uE6C8',
        Plus = '\uE3D4', HeartPlus = '\uF700', HeartMinus = '\uF701', Trash = '\uE4A6', Back = '\uE058', Heart = '\uE2A8', Globe = '\uE28E', Link = '\uE2E2',
        HeartFill = '\uF2A8', Info = '\uE2CE', Dice = '\uF702', Smiley = '\uE436', Grip = '\uEAE2', Pipette = '\uE568', Undo = '\uE08A', Redo = '\uE08C',
        Picture = '\uE2CA', Move = '\uE0A4', Zoom = '\uE310', Warning = '\uE4E2', Reset = '\uE038', CaretUpDown = '\uE140', Outside = '\uE5DE';

    // Of the rows in the settings.
    public const char PlugFill = '\uFB5A', UserFill = '\uF4C2', TalkFill = '\uF16C', ChatFill = '\uF168', SwordFill = '\uF5BA', UserPlusFill = '\uF4D0', PictureFill = '\uF2CA', DiscordFill = '\uF61A',
        CloudFill = '\uF1AE', ShieldFill = '\uF40C', TrashFill = '\uF4A6', RulerFill = '\uF6B8', StackFill = '\uF466', SizeFill = '\uF0A2', OpacityFill = '\uF566', UpDownFill = '\uFB04', ClickFill = '\uF7C8',
        HideFill = '\uF224', BlockFill = '\uF3DE', ScalesFill = '\uF750', FileFill = '\uF23A', ShowFill = '\uF220', SmileyFill = '\uF436', BuoyFill = '\uF63A';

    public static char OfSite(string kind) => kind switch
    {
        "discord" => '\uE61A',
        "instagram" => '\uE2D0',
        "kofi" => Heart,
        "twitch" => '\uE5CE',
        "x" => '\uE4BC',
        "bluesky" => '\uEA6E',
        "youtube" => '\uE4FC',
        "spotify" => '\uE66E',
        "other" => '\uE0F4',
        _ => Globe,
    };
}
