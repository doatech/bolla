using System;
using System.Collections.Generic;
using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;

namespace Bolla.Ui;

public sealed class Overlay
{
    // How far above the head a bubble is, and how much of that it goes down when it leaves.
    private const float BaseLift = 48f, Fall = 40f;
    // How long a character's last height is reused while the game reports it as not ready to draw.
    private const double RideOverSeconds = 0.3;
    private const ImGuiWindowFlags CardFlags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground
        | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav
        | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoDocking;
    // Bubbles stay behind every other window.
    private const ImGuiWindowFlags BubbleFlags = CardFlags | ImGuiWindowFlags.NoBringToFrontOnFocus;

    private readonly Configuration config;
    private readonly NearbyPlayers nearby;
    private readonly MainWindow mainWindow;
    private readonly Pictures pictures;

    private readonly Dictionary<uint, Place> places = [];
    // No longer among the pills, but still closing.
    private readonly List<Place> leaving = [];
    private readonly Dictionary<(uint? Bubble, uint Accent), BubbleColours> colours = [];
    private readonly BubbleCard previewCard = new();
    // Above the player while they edit their profile, null otherwise.
    private Place? previewPlace;
    private readonly HashSet<uint> live = [];
    private readonly GameUi gameUi = new();
    private readonly List<string> windowIds = [];
    private IReadOnlyList<Pill>? prunedFor;
    // Whose bubble is open as a card: the one the mouse was on in the last frame, or, with PreviewOnClick, the one that was clicked, for as
    // long as the mouse is on its card.
    private uint? hoveredId;
    // Whose card was drawn in the last frame.
    private uint? cardId;

    public Overlay(Configuration config, NearbyPlayers nearby, MainWindow mainWindow, Pictures pictures)
    {
        this.config = config;
        this.nearby = nearby;
        this.mainWindow = mainWindow;
        this.pictures = pictures;
    }

    public void Draw()
    {
        PopArt.Tidy();
        var pills = nearby.Pills; // nearest first
        Prune(pills);
        var (cardOf, hovered) = (hoveredId, (uint?)null);
        hoveredId = null;
        var lastCard = cardId;
        cardId = null;
        var me = Plugin.ObjectTable.LocalPlayer;
        var preview = me is null ? null : Preview();
        if (preview is null) previewPlace = null;
        if (pills.Count + leaving.Count == 0 && preview is null)
        {
            // Without bubbles nothing may ask for a picture any more, for example after a logout.
            pictures.ReleaseIfOff();
            return;
        }
        if (Fonts.Resize(config.BubbleSize / 100f, config.CardSize / 100f, !config.BubblePictureOnly)) pictures.ResizeSmall();
        var letters = Fonts.BubbleName;

        var now = ImGui.GetTime();
        var deltaTime = ImGui.GetIO().DeltaTime;
        var reduced = Plugin.PluginInterface.UiBuilder.ShouldUseReducedMotion;

        var scale = ImGuiHelpers.GlobalScale;
        var lift = (BaseLift + config.PillOffset) * scale;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, Vector2.One);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        var (windows, uiKnown) = (0, false);
        try
        {
            for (var i = 0; i < pills.Count + leaving.Count; i++)
            {
                var isLeaving = i >= pills.Count;
                var place = isLeaving ? leaving[i - pills.Count] : places[pills[i].EntityId];
                var (pill, motion) = (place.Pill, place.Motion);
                // The preview is in its place.
                if (preview is not null && pill.EntityId == me!.EntityId) continue;
                // The slot may have been reused since the last scan.
                var obj = Plugin.ObjectTable[pill.ObjectIndex] is { } found && found.EntityId == pill.EntityId ? found : null;
                // Without this the bubbles of the old place would close on the loading screen.
                if (obj is null && GameState.ChangingArea) continue;
                var distance = isLeaving || obj is null ? float.MaxValue : me is null ? pill.Distance : Vector3.Distance(me.Position, obj.Position);
                if (motion.Look.Alpha <= 0f && distance > config.BubbleDistance) continue;
                // With no head to follow it closes where it was last.
                var followed = obj is not null && Follow(place, obj, now, deltaTime);
                var look = motion.Update(followed ? distance : float.MaxValue, config.BubbleDistance, now, reduced);
                if (look.Alpha <= 0f || !Plugin.GameGui.WorldToScreen(place.Anchor, out var projected)) continue;
                // The projection jitters by a fraction of a pixel per frame even when camera and character are still
                // (likely temporal AA / upscaler jitter), which rounding turns into 1 px hops.
                var screen = place.Screen.Update(projected);

                var colour = ColoursOf(pill.Profile);
                var picture = pictures.Avatar(pill.Profile, PictureUse.Bubble);
                var name = ScreenshotMode.Covers(pill.DisplayName, pill.CharacterName) ? "" : pill.DisplayName;
                var content = ContentOf(name, pill.Profile, colour, pill.FriendState ?? pill.State, !pill.Profile.NoBubbleStatus);
                look = content.Look(look);
                var size = Bubble.Size(content, look, letters);
                var full = Bubble.Size(content, BubbleLook.Settled, letters);
                var middle = new Vector2(screen.X, screen.Y - lift - full.Y / 2f + look.Drop * Fall * scale);
                // Rounded on purpose: ImGui would truncate, which turns sub-pixel motion into uneven 1 px steps.
                var pos = Rounded(middle - size / 2f);
                // Only once there is a bubble to draw: everyone near may be behind the camera.
                if (!uiKnown) gameUi.Refresh();
                uiKnown = true;
                if (gameUi.Covers(Rounded(middle - full / 2f), full)) continue;
                // Numbered in the order they are drawn, not per player: ImGui keeps every window it has ever seen, and puts each new one
                // of this kind behind those before it. So the nearest player's bubble is on top.
                var id = WindowId(windows++);
                var wanted = pill.EntityId == cardOf && motion.Clickable;
                var card = CardOf(place, wanted, now, reduced);
                var start = new Bubble.Start(pos, size, content, letters, look, colour, place.Glow.Strength);
                if (wanted)
                {
                    place.Glow.Update(false, now, reduced);
                    // ImGui only knows from the next frame on that the mouse is on a window that is new, or that moved here from another bubble.
                    if (DrawCard(place, card!, start, picture, now) || lastCard != cardOf) hovered = pill.EntityId;
                    cardId = cardOf;
                    DrawLittleBubbles(place, start, now);
                    continue;
                }
                // One that is still closing can be opened again wherever it still is.
                var (hitPos, hitSize, cardAt, cardSize) = (pos, size, default(Vector2), default(Vector2));
                if (card is not null)
                {
                    cardSize = card.Card.Measure(pill.DisplayName, pill.CharacterName, pill.Profile, pill.Profile.Fc);
                    cardAt = CardPlace(pos, size, cardSize);
                    (hitPos, hitSize) = BubbleCard.Shape(pos, size, cardAt, cardSize, card.Motion.Look.Grown);
                }
                ImGui.SetNextWindowPos(hitPos);
                // Only as big as what can be clicked: ImGui keeps the mouse from the game over the whole window.
                ImGui.SetNextWindowSize(hitSize);
                // With Dalamud's multi-monitor windows on, one that reaches past the edge of the game window would become a window of its own.
                ImGuiHelpers.ForceNextWindowMainViewport();
                var open = ImGui.Begin(id, motion.Clickable ? BubbleFlags : BubbleFlags | ImGuiWindowFlags.NoInputs);
                try
                {
                    var pointed = false;
                    if (open && motion.Clickable)
                    {
                        var clicked = ImGui.InvisibleButton("##hit", hitSize);
                        // Already when the button goes down: until it comes up, another player's bubble may have taken over this window.
                        if (config.PreviewOnClick ? ImGui.IsItemActivated() : clicked)
                        {
                            // While the profile is open, a click closes it with or without the preview.
                            if (config.PreviewOnClick && !mainWindow.Shows(pill.Ident)) hovered = pill.EntityId;
                            else Click(place, now, start, (hitPos, hitSize));
                        }
                        pointed = ImGui.IsItemHovered();
                        if (!config.PreviewOnClick && pointed) hovered ??= pill.EntityId;
                    }
                    // Otherwise the card opens at once.
                    var shine = place.Glow.Update(config.PreviewOnClick && pointed, now, reduced);
                    if (open && card is null)
                    {
                        var dl = ImGui.GetWindowDrawList();
                        var first = dl.VtxBuffer.Size;
                        dl.PushClipRectFullScreen();
                        Bubble.Draw(dl, pos + size / 2f, content, pill.Profile, picture, colour, config.Opacity, look, letters, shine);
                        Bubble.Stretch(dl, first, pos + size / 2f, place.Click.At(now));
                        dl.PopClipRect();
                    }
                }
                finally
                {
                    ImGui.End();
                }
                if (card is not null) DrawClosing(place, card, start, cardAt, cardSize, picture, now);
                DrawLittleBubbles(place, start, now);
            }
            if (preview is { } shown) DrawPreview(shown, me!, now, deltaTime, lift, uiKnown);
        }
        finally
        {
            ImGui.PopStyleVar(3);
        }
        hoveredId = hovered;
    }

    // The card of a bubble that is open, opening or closing. Null for all others.
    private static OpenCard? CardOf(Place place, bool wanted, double now, bool reduced)
    {
        var frame = ImGui.GetFrameCount();
        // A bubble that was hidden in between comes back without its card.
        if (place.Card is { } last && last.Frame < frame - 1) place.Card = null;
        if (wanted) place.Card ??= new OpenCard();
        if (place.Card is not { } card) return null;
        card.Frame = frame;
        if (card.Motion.Update(wanted, now, reduced).Grown <= 0f && !wanted) place.Card = null;
        return place.Card;
    }

    // In place of the bubble, for as long as the mouse is anywhere on it. False once it has left.
    // From the start it takes the mouse over all of the room it is going to have.
    private bool DrawCard(Place place, OpenCard card, in Bubble.Start bubble, IDalamudTextureWrap? picture, double now)
    {
        var pill = place.Pill;
        var size = card.Card.Measure(pill.DisplayName, pill.CharacterName, pill.Profile, pill.Profile.Fc);
        var (screen, room) = (ImGuiHelpers.MainViewport.Pos, ImGuiHelpers.MainViewport.Size);
        var at = CardPlace(bubble.Pos, bubble.Size, size);
        // A bubble that is wider than its card still counts: the card would close under the mouse at its ends, and open again.
        var from = Vector2.Min(at, Vector2.Max(screen, bubble.Pos));
        var area = Vector2.Max(at + size, Vector2.Min(screen + room, bubble.Pos + bubble.Size)) - from;
        // New windows go in front of older ones, so the one for closing cards has to be there first: they belong behind this one.
        BeginClosing();
        ImGui.End();
        ImGui.SetNextWindowPos(from);
        ImGui.SetNextWindowSize(area);
        ImGuiHelpers.ForceNextWindowMainViewport();
        var open = ImGui.Begin("##BollaCard", CardFlags);
        try
        {
            if (!open) return false;
            if (ImGui.InvisibleButton("##hit", area)) Click(place, now, bubble, BubbleCard.Shape(bubble.Pos, bubble.Size, at, size, card.Motion.Look.Grown));
            var hovered = ImGui.IsItemHovered();
            DrawContent(place, card, bubble, at, size, picture, now);
            return hovered;
        }
        finally
        {
            ImGui.End();
        }
    }

    // In front of all bubbles, like the open card. All that are closing share one window, which the mouse goes through.
    private void DrawClosing(Place place, OpenCard card, in Bubble.Start bubble, Vector2 at, Vector2 size, IDalamudTextureWrap? picture, double now)
    {
        var open = BeginClosing();
        try
        {
            if (open) DrawContent(place, card, bubble, at, size, picture, now);
        }
        finally
        {
            ImGui.End();
        }
    }

    private static bool BeginClosing()
    {
        ImGui.SetNextWindowPos(ImGuiHelpers.MainViewport.Pos);
        ImGui.SetNextWindowSize(Vector2.One);
        ImGuiHelpers.ForceNextWindowMainViewport();
        return ImGui.Begin("##BollaCardClosing", CardFlags | ImGuiWindowFlags.NoInputs);
    }

    private void DrawContent(Place place, OpenCard card, in Bubble.Start bubble, Vector2 at, Vector2 size, IDalamudTextureWrap? picture, double now)
    {
        var pill = place.Pill;
        var (dl, state, look, colour) = (ImGui.GetWindowDrawList(), pill.FriendState ?? pill.State, card.Motion.Look, CardColoursOf(pill.Profile));
        var (first, glow) = (dl.VtxBuffer.Size, BubbleColours.GlowOf(pill.Profile.Glow, bubble.Colours.Fill));
        dl.PushClipRectFullScreen();
        if (look == CardLook.Open) card.Card.Draw(dl, at, pill.DisplayName, pill.CharacterName, pill.Profile, picture, colour, glow, config.Opacity, state);
        else card.Card.DrawOpening(dl, at, bubble, look, pill.DisplayName, pill.CharacterName, pill.Profile, picture, colour, glow, config.Opacity, state);
        var (corner, shape) = BubbleCard.Shape(bubble.Pos, bubble.Size, at, size, look.Grown);
        Bubble.Stretch(dl, first, corner + shape / 2f, place.Click.At(now));
        dl.PopClipRect();
    }

    // Where the bubble was, but always inside the game window.
    private static Vector2 CardPlace(Vector2 bubble, Vector2 bubbleSize, Vector2 size)
    {
        var (screen, room) = (ImGuiHelpers.MainViewport.Pos, ImGuiHelpers.MainViewport.Size);
        return Rounded(Vector2.Max(screen, Vector2.Min(screen + room - size, bubble + new Vector2((bubbleSize.X - size.X) / 2f, bubbleSize.Y - size.Y))));
    }

    // Beside the bubble, so that both are at the height they are going to have.
    private static Vector2 PlaceNextTo(Vector2 bubble, Vector2 bubbleSize, Vector2 size)
    {
        var gap = 10f * ImGuiHelpers.GlobalScale;
        var side = (bubbleSize.X + size.X) / 2f + gap;
        var fits = bubble.X + bubbleSize.X + gap + size.X <= ImGuiHelpers.MainViewport.Pos.X + ImGuiHelpers.MainViewport.Size.X;
        return CardPlace(bubble + new Vector2(fits ? side : -side, 0f), bubbleSize, size);
    }

    // Also for someone who doesn't show their own bubble or is not connected: nobody else sees it. But not where bubbles are never shown.
    private BubblePreview? Preview() =>
        !config.ShowOverlay || Plugin.ClientState.IsPvP || GameState.ChangingArea || GameState.HidesBubbles(config) ? null : mainWindow.Preview;

    // The card the player's own bubble opens into, with what they are changing, and the bubble itself if it is wanted too. The mouse goes through.
    private void DrawPreview(in BubblePreview shown, IGameObject me, double now, float deltaTime, float lift, bool uiKnown)
    {
        var place = previewPlace ??= new Place(null!);
        if (!Follow(place, me, now, deltaTime) || !Plugin.GameGui.WorldToScreen(place.Anchor, out var projected)) return;
        var screen = place.Screen.Update(projected);
        var name = ScreenshotMode.Covers(shown.Name, shown.CharacterName) ? "" : shown.Name;
        var colour = ColoursOf(shown.Profile);
        var content = ContentOf(name, shown.Profile, colour, shown.State, config.ShareBubbleStatus);
        var bubble = Bubble.Size(content, BubbleLook.Settled, Fonts.BubbleName);
        var corner = Rounded(new Vector2(screen.X - bubble.X / 2f, screen.Y - lift - bubble.Y));
        if (!uiKnown) gameUi.Refresh();
        if (gameUi.Covers(corner, bubble)) return;
        var size = previewCard.Measure(shown.Name, shown.CharacterName, shown.Profile, config.ShareFc ? config.Me.FreeCompany : null);
        var at = shown.WithBubble ? PlaceNextTo(corner, bubble, size) : CardPlace(corner, bubble, size);
        var from = shown.WithBubble ? Vector2.Min(at, corner) : at;
        ImGui.SetNextWindowPos(from);
        ImGui.SetNextWindowSize(shown.WithBubble ? Vector2.Max(at + size, corner + bubble) - from : size);
        ImGuiHelpers.ForceNextWindowMainViewport();
        var open = ImGui.Begin("##BollaPreview", BubbleFlags | ImGuiWindowFlags.NoInputs);
        try
        {
            if (!open) return;
            var dl = ImGui.GetWindowDrawList();
            dl.PushClipRectFullScreen();
            var picture = pictures.Avatar(shown.Profile, PictureUse.Bubble);
            if (shown.WithBubble) Bubble.Draw(dl, corner + bubble / 2f, content, shown.Profile, picture, colour, config.Opacity, content.Look(BubbleLook.Settled), Fonts.BubbleName);
            previewCard.Draw(dl, at, shown.Name, shown.CharacterName, shown.Profile, picture, CardColoursOf(shown.Profile), BubbleColours.GlowOf(shown.Profile.Glow, colour.Fill), config.Opacity, shown.State);
            dl.PopClipRect();
        }
        finally
        {
            ImGui.End();
        }
    }

    // As the player wants to see all of them. state: one of SocialStates. shared: whether its owner lets the status show here.
    private Bubble.Content ContentOf(string name, Profile profile, BubbleColours colour, string state, bool shared) =>
        config.BubblePictureOnly ? Bubble.Content.PictureOnly(name)
        : shared && profile.Status.Length > 0 ? Bubble.Content.Text(name, profile.Status, Fonts.BubbleName, Ink.On(StatusColour.Of(state), colour.Surface))
        : Bubble.Content.Text(name, "", Fonts.BubbleName);

    private BubbleColours ColoursOf(Profile profile) => ColoursOf(profile.Bubble, profile.Color);

    // Of the card: those of its background, if there is one.
    private BubbleColours CardColoursOf(Profile profile) =>
        Pops.ColoursOf(profile) ?? ColoursOf(Pops.Background(profile.Pattern) is null ? profile.Bubble : profile.PatternColour, profile.Color);

    private BubbleColours ColoursOf(uint? bubble, uint accent)
    {
        var picked = (bubble, accent);
        if (colours.TryGetValue(picked, out var colour)) return colour;
        // Someone trying out colours would fill it up.
        if (colours.Count > 200) colours.Clear();
        return colours[picked] = BubbleColours.For(bubble, accent);
    }

    // clicked: the bubble or its card, as large as it is at this moment.
    private void Click(Place place, double now, in Bubble.Start bubble, (Vector2 Corner, Vector2 Size) clicked)
    {
        var pill = place.Pill;
        if (!Plugin.PluginInterface.UiBuilder.ShouldUseReducedMotion)
        {
            place.Click.Start(now);
            if (!mainWindow.Shows(pill.Ident)) place.Popped = (Random.Shared.Next(), now, clicked.Corner + clicked.Size / 2f - bubble.Pos, clicked.Size);
        }
        mainWindow.Toggle(new ProfileTarget(pill.Ident, pill.CharacterName, pill.World, pill.Job, pill.State, pill.Profile));
    }

    // Out of what was clicked to open a profile, also once that is a bubble again. Behind the open card and the window, and the mouse goes through.
    private static void DrawLittleBubbles(Place place, in Bubble.Start bubble, double now)
    {
        var (click, at, middle, size) = place.Popped;
        if (now - at >= LittleBubbles.Length) return;
        try
        {
            if (!BeginClosing()) return;
            var (dl, s) = (ImGui.GetWindowDrawList(), ImGuiHelpers.GlobalScale);
            var colour = BubbleColours.GlowOf(place.Pill.Profile.Glow, bubble.Colours.Fill);
            dl.PushClipRectFullScreen();
            for (var i = 0; i < LittleBubbles.Most; i++)
            {
                var (from, radius, visible) = LittleBubbles.Of(click, i, now - at, size / s);
                if (radius <= 0f) continue;
                var (centre, r) = (bubble.Pos + middle + from * s, radius * s);
                dl.AddCircleFilled(centre, r, Rgb.ToAbgr(colour, 0.4f * visible));
                dl.AddCircle(centre, r, Rgb.ToAbgr(colour, 0.95f * visible), 0, 1.2f * s);
                dl.AddCircleFilled(centre - new Vector2(0.3f, 0.35f) * r, 0.24f * r, Rgb.ToAbgr(0xFFFFFF, 0.9f * visible));
            }
            dl.PopClipRect();
        }
        finally
        {
            ImGui.End();
        }
    }

    private static Vector2 Rounded(Vector2 at) => new(MathF.Round(at.X), MathF.Round(at.Y));

    private string WindowId(int index)
    {
        while (windowIds.Count <= index) windowIds.Add($"##BollaBubble{windowIds.Count}");
        return windowIds[index];
    }

    // The raw anchor bobs with the character's animation; followed frame by frame that shows as pixel jitter.
    // So use the root X/Z and a steadied height above the root, and ride over brief not-ready frames.
    // False when the game no longer draws them.
    private static bool Follow(Place place, IGameObject obj, double now, float deltaTime)
    {
        var position = obj.Position;
        if (NamePlatePosition(obj) is { } anchor)
        {
            place.Height.Update(AsDrawn(obj, anchor.Y - position.Y, ref place.Standing), deltaTime);
            place.Measured = now;
        }
        else if (now - place.Measured > RideOverSeconds)
        {
            return false;
        }
        else
        {
            place.Height.Update(null, deltaTime);
        }
        // The camera and the game's own name plate are one frame behind the position: taken as it is, the bubble
        // runs ahead of the name by a frame of movement, and jumps to another side of it with every turn.
        place.Anchor = place.Before.Update(position + new Vector3(0f, place.Height.Value, 0f), ImGui.GetFrameCount());
        return true;
    }

    private void Prune(IReadOnlyList<Pill> pills)
    {
        if (ReferenceEquals(pills, prunedFor)) return;
        prunedFor = pills;
        live.Clear();
        leaving.Clear();
        foreach (var pill in pills)
        {
            live.Add(pill.EntityId);
            if (places.TryGetValue(pill.EntityId, out var place)) place.Pill = pill;
            else places[pill.EntityId] = new Place(pill);
        }
        foreach (var (id, place) in places)
        {
            if (live.Contains(id)) continue;
            if (place.Motion.Look.Alpha > 0f && !GameState.ChangingArea && nearby.MayShow(place.Pill.Ident)) leaving.Add(place);
            else places.Remove(id);
        }
    }

    // Null when the game isn't drawing the character (not loaded, or over the display limit): a bubble over a hidden player is wrong,
    // and the call for the name plate may touch the draw object.
    // The try is for functions the client structs no longer find after a game patch, and for fields an update of them removed: those throw.
    // A field that is gone keeps the whole method that uses it from running, so what reads the game is in methods of its own. One that only
    // moved does not throw: until the client structs are updated it reads something else, or crashes the game.
    private static Vector3? NamePlatePosition(IGameObject obj)
    {
        try
        {
            if (!drawnFailed && !IsDrawn(obj)) return null;
        }
        catch (Exception e)
        {
            drawnFailed = namePlateFailed = true; // without knowing this, the call for the name plate isn't safe either
            Plugin.Log.Error(e, "Could not read which players are drawn");
        }
        try
        {
            if (!namePlateFailed) return ReadNamePlate(obj);
        }
        catch (Exception e)
        {
            namePlateFailed = true;
            Plugin.Log.Error(e, "Could not read the height of the name plate");
        }
        return AtFixedHeight(obj);
    }

    private static bool drawnFailed, namePlateFailed;

    private static Vector3 AtFixedHeight(IGameObject obj) => obj.Position + new Vector3(0f, 2f, 0f);

    private static unsafe bool IsDrawn(IGameObject obj)
    {
        var native = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)obj.Address;
        return native != null && native->DrawObject != null;
    }

    // Native call: the game's own nameplate anchor follows mounts, scale and race height,
    // which Position + a fixed height does not. Read-only and on the game thread. Only for one that is drawn.
    private static unsafe Vector3? ReadNamePlate(IGameObject obj)
    {
        var native = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)obj.Address;
        if (native == null || !native->IsReadyToDraw()) return null;
        FFXIVClientStructs.FFXIV.Common.Math.Vector3 pos = default;
        native->GetNamePlateWorldPosition(&pos);
        Vector3 result = pos;
        // Guard against an unset anchor (e.g. model not loaded yet).
        return Vector3.DistanceSquared(result, obj.Position) < 100f ? result : AtFixedHeight(obj);
    }

    // The game's name stays at the height of the race and size it knows, whatever other plugins draw.
    private static float AsDrawn(IGameObject obj, float name, ref float standing)
    {
        if (bodyFailed || drawnFailed) return name;
        try
        {
            return DrawnCharacter.Read(obj) is { } body ? bodies.Above(name, body, ref standing) : name;
        }
        catch (Exception e)
        {
            bodyFailed = true;
            Plugin.Log.Error(e, "Could not read how tall players are drawn");
            return name;
        }
    }

    private static bool bodyFailed;
    private static readonly BodyHeight bodies = new();

    // One player's bubble from frame to frame.
    private sealed class Place(Pill pill)
    {
        public Pill Pill = pill;
        public readonly BubbleMotion Motion = new();
        public readonly ClickPop Click = new();
        public readonly HoverGlow Glow = new();
        // When a click last opened the profile, and what was clicked: its middle, from the corner of the bubble, and its size.
        public (int Click, double At, Vector2 Middle, Vector2 Size) Popped = (0, double.NegativeInfinity, default, default);
        public readonly SteadyHeight Height = new();
        public readonly PreviousFrame Before = new();
        public readonly SteadyPoint Screen = new();
        // When the game last told where the head is.
        public double Measured = double.NegativeInfinity;
        public Vector3 Anchor;
        // For BodyHeight.
        public float Standing;
        // Only while it is not closed.
        public OpenCard? Card;
    }

    private sealed class OpenCard
    {
        public readonly BubbleCard Card = new();
        public readonly CardMotion Motion = new();
        // When it was last there.
        public int Frame;
    }
}
