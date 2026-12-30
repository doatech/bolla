using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// The switch for sharing, which only hides the profile, and the button that deletes everything the server has of the character, after a question.
internal sealed class DeleteBox(Configuration config, Action changed)
{
    public const string Label = "Delete my data";
    private const float Width = 320f;
    // So long the server may take before the page says that it hasn't answered. Otherwise that would flash up with every click.
    private const long Patience = 2000;

    private readonly WrappedText question = new();
    // Who was asked about; someone else may have logged in since.
    private OwnCharacter asked = new();
    private Vector2 anchorMin, anchorMax;
    private long clicked = -Patience;

    // Whether there is something to delete, and nothing on its way.
    public bool Offered => config.IsStored && !config.Me.DeletionDue;
    public bool IsWaiting => config.IsStored && config.Me.DeletionDue;
    public string WaitingText => IsLate ? PrivacyText.NotDeletedYet : PrivacyText.Deleting;
    private bool IsLate => Environment.TickCount64 - clicked >= Patience;

    // Who can see the profile now.
    public string ShareText(bool isConnected) => config.SeenBy(IsLate, isConnected) switch
    {
        Configuration.Seen.Shared => PrivacyText.Share,
        Configuration.Seen.UntilContinue => PrivacyText.UntilContinue,
        Configuration.Seen.Still => PrivacyText.StillShown,
        Configuration.Seen.NobodyButKept => PrivacyText.NotSharedKept,
        Configuration.Seen.NotFromHereButKept => PrivacyText.NotSharedHereKept,
        Configuration.Seen.NotFromHere => PrivacyText.NotSharedHere,
        _ => PrivacyText.NotShared,
    };

    public void SetShared(bool share)
    {
        var me = config.Me;
        me.ShareProfile = share;
        if (share) (me.Online, me.DeletionDue) = (true, false);
        Changed();
    }

    // Next to the item just drawn. Draw has to follow in the same window.
    public void Ask()
    {
        asked = config.Me;
        question.Text = PrivacyText.DeleteData(ScreenshotMode.Name(config.MyName, "this character"));
        (anchorMin, anchorMax) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        ImGui.OpenPopup("##confirm");
    }

    public void Draw(in Canvas c)
    {
        var height = 74f + question.Height(c, Fonts.Body, Width - 32f, 21f);
        if (!Popup.Begin("##confirm", c.P, Width, height, anchorMin, anchorMax, out var box)) return;
        if (Popup.Ask(box, question, Width, height, "Delete"))
        {
            asked.DeleteData();
            Changed();
        }
        Popup.End();
    }

    private void Changed()
    {
        clicked = Environment.TickCount64;
        config.Save();
        changed();
    }
}
