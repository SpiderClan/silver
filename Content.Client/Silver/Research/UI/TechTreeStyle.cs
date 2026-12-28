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
    /// The bar that fills while the button is held on a node: the empty track and the filled part.
    /// </summary>
    public static readonly Color HoldTrackColor = Palettes.Slate.BackgroundDark.WithAlpha(0.85f);
    public static readonly Color HoldColor = Palettes.Gold.Base.NudgeLightness(0.20f);

    /// <summary>
    /// The short flash of a node that has just been researched. Its alpha is set when it is drawn.
    /// </summary>
    public static readonly Color FlashColor = Color.White;

    /// <summary>
    /// How see-through the arrows that don't lead to the selected technology are.
    /// </summary>
    public const float FadedArrowAlpha = 0.18f;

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

    private readonly record struct BoxKey(Kind Kind, TechNodeState State, float Scale);

    // Frames are made for each UI scale: a frame of the same thickness in virtual pixels would be half a pixel
    // thick at scale 0.5, and blurry at scales like 1.25.
    private static readonly Dictionary<BoxKey, StyleBoxFlat> Boxes = new();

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
        var key = new BoxKey(Kind.Node, state, scale);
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
        var key = new BoxKey(Kind.Badge, state, scale);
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
        var key = new BoxKey(Kind.Selection, default, scale);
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
    /// The color of the frame, the mark and the arrows leading to a node in this state.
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
