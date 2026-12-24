using Content.Client.Stylesheets.Colorspace;
using Content.Client.Stylesheets.Palette;
using Robust.Client.Graphics;

namespace Content.Client.Silver.Research.UI;

/// <summary>
/// Colors and frames of the technology tree.
/// Everything comes from the palettes of the existing stylesheets and is drawn as flat boxes,
/// so the tree has no textures.
/// </summary>
public static class TechTreeStyle
{
    public static readonly Color UnavailableColor = Palettes.Slate.Base;
    public static readonly Color AvailableColor = Palettes.Cyan.Base.NudgeLightness(0.28f);
    public static readonly Color NotEnoughPointsColor = Palettes.Amber.Base;
    public static readonly Color ResearchedColor = Palettes.Green.Base.NudgeLightness(0.10f);
    public static readonly Color SelectionColor = Palettes.Gold.Base.NudgeLightness(0.20f);

    /// <summary>
    /// The arrows between the nodes, the same for every state.
    /// </summary>
    public static readonly Color ArrowColor = Color.White;

    /// <summary>
    /// The bar on a node that fills while the button is held, and the empty part of it.
    /// </summary>
    public static readonly Color HoldColor = ResearchedColor;
    public static readonly Color HoldTrackColor = Color.Black.WithAlpha(0.6f);

    /// <summary>
    /// The flash of a node that the server has just said is researched.
    /// </summary>
    public static readonly Color FlashColor = Color.White;

    /// <summary>
    /// The words of the info panel that say something is done or is missing: light green for a researched
    /// technology, light red for a technology that is not researched and for a state that lacks resources.
    /// </summary>
    public static readonly Color DoneTextColor = Palettes.Green.Base.NudgeLightness(0.25f);
    public static readonly Color MissingTextColor = Palettes.Red.Base.NudgeLightness(0.25f);

    /// <summary>
    /// What the icon of a technology that can't be researched is multiplied with.
    /// </summary>
    public static readonly Color DimmedIcon = Color.White.WithAlpha(0.4f);

    // The frames also differ in thickness, so the states can be told apart without colors.
    private const float UnavailableThickness = 1;
    private const float AvailableThickness = 3;
    private const float NotEnoughPointsThickness = 2;
    private const float ResearchedThickness = 2;
    private const float BadgeThickness = 1;
    private const float SelectionThickness = 2;

    private enum Kind : byte
    {
        Node,
        Badge,
        Selection,
    }

    private readonly record struct BoxKey(Kind Kind, TechNodeState State);

    // Frames are made for the UI scale they are drawn at: a frame of the same thickness in virtual pixels would be
    // half a pixel thick at scale 0.5, and blurry at scales like 1.25. Only the frames of the current scale are kept.
    private static readonly Dictionary<BoxKey, StyleBoxFlat> Boxes = new();
    private static float _boxesScale;

    /// <summary>
    /// A thickness in whole pixels: the given virtual thickness at the given scale, but never thinner than a pixel.
    /// </summary>
    public static float PixelThickness(float thickness, float scale)
    {
        return MathF.Max(1, MathF.Round(thickness * scale));
    }

    /// <summary>
    /// The frame and fill of a node. Draw it with the same scale.
    /// </summary>
    public static StyleBoxFlat NodeBox(TechNodeState state, float scale)
    {
        UseScale(scale);
        var key = new BoxKey(Kind.Node, state);
        if (Boxes.TryGetValue(key, out var box))
            return box;

        box = state switch
        {
            TechNodeState.Available => Frame(Palettes.Slate.Background, AvailableColor, AvailableThickness, scale),
            TechNodeState.NotEnoughPoints =>
                Frame(Palettes.Slate.Background, NotEnoughPointsColor, NotEnoughPointsThickness, scale),
            TechNodeState.Researched =>
                Frame(Palettes.Green.BackgroundDark, ResearchedColor, ResearchedThickness, scale),
            _ => Frame(Palettes.Slate.BackgroundDark, UnavailableColor, UnavailableThickness, scale),
        };
        Boxes.Add(key, box);
        return box;
    }

    /// <summary>
    /// The little square behind the mark of a node.
    /// </summary>
    public static StyleBoxFlat BadgeBox(TechNodeState state, float scale)
    {
        UseScale(scale);
        var key = new BoxKey(Kind.Badge, state);
        if (Boxes.TryGetValue(key, out var box))
            return box;

        box = Frame(Palettes.Slate.BackgroundDark, StateColor(state), BadgeThickness, scale);
        Boxes.Add(key, box);
        return box;
    }

    /// <summary>
    /// The ring around the selected node. It has no fill.
    /// </summary>
    public static StyleBoxFlat SelectionBox(float scale)
    {
        UseScale(scale);
        var key = new BoxKey(Kind.Selection, default);
        if (Boxes.TryGetValue(key, out var box))
            return box;

        box = new StyleBoxFlat
        {
            BackgroundColor = Color.Transparent,
            BorderColor = SelectionColor,
            BorderThickness = new Thickness(PixelThickness(SelectionThickness, scale) / scale),
        };
        Boxes.Add(key, box);
        return box;
    }

    /// <summary>
    /// The color of the frame and the mark of a node in this state.
    /// </summary>
    public static Color StateColor(TechNodeState state)
    {
        return state switch
        {
            TechNodeState.Available => AvailableColor,
            TechNodeState.NotEnoughPoints => NotEnoughPointsColor,
            TechNodeState.Researched => ResearchedColor,
            _ => UnavailableColor,
        };
    }

    private static void UseScale(float scale)
    {
        if (scale == _boxesScale)
            return;

        Boxes.Clear();
        _boxesScale = scale;
    }

    private static StyleBoxFlat Frame(Color background, Color border, float thickness, float scale)
    {
        // A box scales its border by the UI scale when it is drawn, so this gives whole pixels.
        return new StyleBoxFlat
        {
            BackgroundColor = background,
            BorderColor = border,
            BorderThickness = new Thickness(PixelThickness(thickness, scale) / scale),
        };
    }
}
