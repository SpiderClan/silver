using Content.Client.Stylesheets.Colorspace;
using Content.Client.Stylesheets.Palette;
using Robust.Client.Graphics;

namespace Content.Client.Silver.Research.UI;

/// <summary>
/// Colors and frames of the technology tree: flat boxes in the colors of the existing palettes, no textures.
/// </summary>
public static class TechTreeStyle
{
    public static readonly Color UnavailableColor = Palettes.Slate.Base;
    public static readonly Color AvailableColor = Palettes.Cyan.Base.NudgeLightness(0.28f);
    public static readonly Color NotEnoughPointsColor = Palettes.Amber.Base;
    public static readonly Color ResearchedColor = Palettes.Green.Base.NudgeLightness(0.10f);
    public static readonly Color SelectionColor = Palettes.Gold.Base.NudgeLightness(0.20f);

    // The bar that fills while the button is held on a node: the empty track and the filled part.
    public static readonly Color HoldTrackColor = Palettes.Slate.BackgroundDark.WithAlpha(0.85f);
    public static readonly Color HoldColor = SelectionColor;

    // Words of the info panel: something is done, or is missing.
    public static readonly Color DoneTextColor = Palettes.Green.Base.NudgeLightness(0.25f);
    public static readonly Color MissingTextColor = Palettes.Red.Base.NudgeLightness(0.25f);

    // What the icon of a technology that can't be researched is multiplied with.
    public static readonly Color DimmedIcon = Color.White.WithAlpha(0.4f);

    /// <summary>
    /// Alpha of the arrows that don't lead to the selected technology.
    /// </summary>
    public const float FadedArrowAlpha = 0.18f;

    // One box is refilled for every frame that is drawn. Drawing happens at once, so nothing has to be kept
    // per state or per UI scale, and nothing piles up when the scale changes.
    private static readonly StyleBoxFlat Box = new();

    /// <summary>
    /// A thickness in whole pixels: the given virtual thickness at the given scale, but never thinner than a pixel.
    /// </summary>
    public static float PixelThickness(float thickness, float scale)
    {
        return MathF.Max(1, MathF.Round(thickness * scale));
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

    /// <summary>
    /// The frame and fill of a node. The states also differ in thickness, so they can be told apart without colors.
    /// </summary>
    public static void DrawNode(DrawingHandleScreen handle, TechNodeState state, UIBox2 rect, float scale)
    {
        var (background, thickness) = state switch
        {
            TechNodeState.Available => (Palettes.Slate.Background, 3f),
            TechNodeState.NotEnoughPoints => (Palettes.Slate.Background, 2f),
            TechNodeState.Researched => (Palettes.Green.BackgroundDark, 2f),
            _ => (Palettes.Slate.BackgroundDark, 1f),
        };

        DrawFrame(handle, rect, background, StateColor(state), thickness, scale);
    }

    /// <summary>
    /// The little square behind the mark of a node.
    /// </summary>
    public static void DrawBadge(DrawingHandleScreen handle, TechNodeState state, UIBox2 rect, float scale)
    {
        DrawFrame(handle, rect, Palettes.Slate.BackgroundDark, StateColor(state), 1, scale);
    }

    /// <summary>
    /// The ring around the selected node. It has no fill.
    /// </summary>
    public static void DrawSelection(DrawingHandleScreen handle, UIBox2 rect, float scale)
    {
        DrawFrame(handle, rect, Color.Transparent, SelectionColor, 2, scale);
    }

    private static void DrawFrame(
        DrawingHandleScreen handle,
        UIBox2 rect,
        Color background,
        Color border,
        float thickness,
        float scale)
    {
        Box.BackgroundColor = background;
        Box.BorderColor = border;
        // A box scales its border by the UI scale when it is drawn, so this gives whole pixels.
        Box.BorderThickness = new Thickness(PixelThickness(thickness, scale) / scale);
        Box.Draw(handle, rect, scale);
    }
}
