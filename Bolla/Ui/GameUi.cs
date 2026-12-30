using System;
using System.Linq;
using System.Numerics;
using Bolla.Core;
using Dalamud.Interface.Utility;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace Bolla.Ui;

// Where the game's own UI is right now. Dalamud draws above all of it, so without this a bubble sits on top of open windows.
// Field reads only (no game function is called), on the game thread. The list holds addons in every state of
// loading and closing, so every pointer is checked and anything not shown or without a size is skipped.
internal sealed unsafe class GameUi
{
    private readonly Occluders occluders = new(Drawn);
    private bool failed;

    // Looks into the HUD parts it touches, so it reads the game as well.
    public bool Covers(Vector2 min, Vector2 size)
    {
        try
        {
            return occluders.Covers(min, size);
        }
        catch (Exception e)
        {
            Fail(e);
            return false;
        }
    }

    // Once per frame.
    public void Refresh()
    {
        occluders.Clear();
        if (failed) return;
        try
        {
            AddWindows();
        }
        catch (Exception e)
        {
            Fail(e);
        }
    }

    // Client structs throw when they no longer find a function, or an update of them removed a field, but not when a field only moved (see
    // Overlay.NamePlatePosition). It would be the same in every frame, so it is not tried again: the bubbles are then drawn over the game's windows.
    private void Fail(Exception e)
    {
        failed = true;
        occluders.Clear();
        Plugin.Log.Error(e, "Could not read the game's windows");
    }

    private void AddWindows()
    {
        var stage = AtkStage.Instance();
        if (stage == null) return;
        var manager = stage->RaptureAtkUnitManager;
        if (manager == null) return;
        var list = &manager->AllLoadedUnitsList;
        var entries = list->Entries;
        var count = Math.Min((int)list->Count, entries.Length);
        // Addon coordinates are relative to the game window; WorldToScreen adds the main viewport's position too.
        var origin = ImGuiHelpers.MainViewport.Pos;
        var screen = ImGuiHelpers.MainViewport.Size;
        for (var i = 0; i < count; i++)
        {
            var unit = entries[i].Value;
            if (unit == null || !unit->IsVisible) continue;
            var root = unit->RootNode;
            if (root == null || (root->NodeFlags & NodeFlags.Visible) == 0 || root->Color.A == 0) continue;
            if (IsOverlayLayer(unit->Name)) continue;
            // Only a real window has a frame. A part of the HUD keeps its full box while it shows little or nothing.
            var part = unit->WindowNode == null ? (nint)unit : 0;
            occluders.Add(origin + new Vector2(unit->X, unit->Y), new Vector2(root->Width * root->ScaleX, root->Height * root->ScaleY), screen, part);
        }
    }

    // The box around everything an addon really draws; the wrong way round when that is nothing.
    private static (Vector2 Min, Vector2 Max) Drawn(nint part)
    {
        var unit = (AtkUnitBase*)part;
        var (min, max) = (new Vector2(float.PositiveInfinity), new Vector2(float.NegativeInfinity));
        AddDrawn(&unit->UldManager, unit->RootNode->ScaleX, 0, ref min, ref max);
        var origin = ImGuiHelpers.MainViewport.Pos;
        return (min + origin, max + origin);
    }

    private static void AddDrawn(AtkUldManager* nodes, float scale, int depth, ref Vector2 min, ref Vector2 max)
    {
        if (nodes->NodeList == null) return;
        for (var i = 0; i < nodes->NodeListCount; i++)
        {
            var node = nodes->NodeList[i];
            if (node == null || !IsShown(node)) continue;
            if ((ushort)node->Type >= 1000)
            {
                var component = ((AtkComponentNode*)node)->Component;
                if (component != null && depth < 5) AddDrawn(&component->UldManager, scale, depth + 1, ref min, ref max);
            }
            else if (Draws(node))
            {
                var at = new Vector2(node->ScreenX, node->ScreenY);
                min = Vector2.Min(min, at);
                max = Vector2.Max(max, at + new Vector2(node->Width, node->Height) * scale);
            }
        }
    }

    // A node goes with everything it is in.
    private static bool IsShown(AtkResNode* node)
    {
        for (var steps = 0; node != null && steps < 32; node = node->ParentNode, steps++)
        {
            if ((node->NodeFlags & NodeFlags.Visible) == 0 || node->Color.A == 0) return false;
        }
        return true;
    }

    private static bool Draws(AtkResNode* node) => node->Type switch
    {
        NodeType.Text => HasText(((AtkTextNode*)node)->NodeText.StringPtr),
        NodeType.Counter => HasText(((AtkCounterNode*)node)->NodeText.StringPtr),
        NodeType.Image => HasPicture(((AtkImageNode*)node)->PartsList, ((AtkImageNode*)node)->PartId),
        NodeType.NineGrid => HasPicture(((AtkNineGridNode*)node)->PartsList, ((AtkNineGridNode*)node)->PartId),
        _ => false,
    };

    private static bool HasText(byte* text) => text != null && *text != 0;

    private static bool HasPicture(AtkUldPartsList* parts, uint id) =>
        parts != null && parts->Parts != null && id < parts->PartCount && parts->Parts[id].UldAsset != null
        && parts->Parts[id].UldAsset->AtkTexture is { TextureType: not 0, Resource: not null };

    // Addons that are shown without being a window: layers drawn across the world view (target cursor, screen
    // texts, fades), HUD parts that report themselves visible while showing nothing, and plugin-made overlay
    // layers. Names taken from plugins that do the same (FateLimit UiMaskService, Una.Drawing ClipRectProvider).
    private static readonly byte[][] OverlayNames =
    [
        .. new[]
        {
            "NamePlate", "_ScreenText", "_FlyText", "_MiniTalk", "_TextError", "_WideText", "_AreaText", "_PopUpText",
            "_TextClassChange", "_LocationTitle", "_LocationTitleShort", "FadeMiddle", "FadeBack", "FadeBlack",
            "ScreenFrameSystem", "_Image", "_Image3", "_TargetCursor", "_TargetCursorGround", "_LimitBreak",
            "_FocusTargetInfo", "JobHudNotice",
        }.Select(System.Text.Encoding.ASCII.GetBytes),
    ];
    // Prefixes: the alliance lists stay "shown" as empty frames outside alliances; the overlay layers of KamiToolKit and of Dalamud itself.
    private static readonly byte[][] OverlayPrefixes = [.. new[] { "_AllianceList", "KTK_Overlay", "_DalamudOverlay" }.Select(System.Text.Encoding.ASCII.GetBytes)];

    private static bool IsOverlayLayer(ReadOnlySpan<byte> name)
    {
        var end = name.IndexOf((byte)0);
        if (end >= 0) name = name[..end];
        foreach (var overlay in OverlayNames)
        {
            if (name.SequenceEqual(overlay)) return true;
        }
        foreach (var prefix in OverlayPrefixes)
        {
            if (name.StartsWith(prefix)) return true;
        }
        return false;
    }
}
