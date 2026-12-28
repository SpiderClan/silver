using System.Numerics;
using Content.Shared.Research.Prototypes;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Timing;

namespace Content.Client.Silver.Research.UI;

/// <summary>
/// A technology in the tree: a framed icon with a mark for its state.
/// It is placed and clicked by <see cref="TechTreeView"/>.
/// </summary>
public sealed class TechTreeNode : Control
{
    /// <summary>
    /// Space between the frame and the icon.
    /// </summary>
    private const float IconPadding = 8;

    private const float MarkSize = 18;
    private const float MarkInset = 3;

    /// <summary>
    /// The smallest side of the mark in pixels, so that it can still be told apart at small UI scales.
    /// </summary>
    private const float MarkMinPixels = 12;

    /// <summary>
    /// How far the selection ring is from the node: a gap and the ring itself.
    /// </summary>
    private const float SelectionMargin = 4;

    /// <summary>
    /// The bar that fills while the button is held lies along the top edge, inside the frame.
    /// The mark of the state is in the bottom corner, so it is not covered.
    /// </summary>
    private const float HoldBarHeight = 5;
    private const float HoldBarInset = 4;

    /// <summary>
    /// How long the flash of a researched node lasts, in seconds, and how bright it starts.
    /// </summary>
    private const float FlashDuration = 0.6f;
    private const float FlashAlpha = 0.5f;

    public readonly TechnologyPrototype Technology;
    public readonly Vector2i Cell;

    private readonly Color _disciplineColor;

    private readonly Texture? _icon;

    public TechNodeState State { get; private set; }
    public bool Selected { get; private set; }

    /// <summary>
    /// How much of <see cref="TechTreeLayout.HoldDuration"/> the button has been held, from 0 to 1.
    /// The tree sets it, 0 means there is no bar.
    /// </summary>
    public float HoldProgress { get; private set; }

    /// <summary>
    /// How big the tree is shown, 1 is 100%. The tree sets it together with the size of the node.
    /// </summary>
    public float Zoom = 1;

    private bool _stateKnown;
    private float _flash;

    public TechTreeNode(TechnologyPrototype technology, Vector2i cell, Texture? icon, Color disciplineColor)
    {
        Technology = technology;
        Cell = cell;
        _disciplineColor = disciplineColor;
        _icon = icon;

        // The tree places the node and takes the clicks, so the node itself ignores the mouse.
        MouseFilter = MouseFilterMode.Ignore;
    }

    public void SetState(TechNodeState state)
    {
        // The flash is the answer of the server: a technology that could be researched is researched now.
        // The first state of a node does not flash, and neither does a technology that could not be researched
        // before, so a window that opens on a researched tree is calm.
        if (_stateKnown && State == TechNodeState.Available && state == TechNodeState.Researched)
            _flash = FlashDuration;

        State = state;
        _stateKnown = true;
    }

    public void SetHoldProgress(float progress)
    {
        HoldProgress = Math.Clamp(progress, 0, 1);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        if (_flash > 0)
            _flash = MathF.Max(0, _flash - args.DeltaSeconds);
    }

    public void SetSelected(bool selected)
    {
        Selected = selected;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        // Frames, gaps and marks shrink and grow with the tree.
        var scale = UIScale * Zoom;
        var box = new UIBox2(0, 0, PixelSize.X, PixelSize.Y);

        if (Selected)
        {
            var margin = MathF.Round(SelectionMargin * scale);
            var ring = new UIBox2(box.Left - margin, box.Top - margin, box.Right + margin, box.Bottom + margin);
            TechTreeStyle.SelectionBox(scale).Draw(handle, ring, scale);
        }

        TechTreeStyle.NodeBox(State, scale).Draw(handle, box, scale);

        if (_icon is { } icon)
        {
            var padding = MathF.Round(IconPadding * scale);
            var inner = new UIBox2(box.Left + padding, box.Top + padding, box.Right - padding, box.Bottom - padding);

            // Icons are small pixel art: scale them up by whole steps, and only down when they do not fit.
            // Either way the size is whole pixels.
            var fit = MathF.Min(inner.Width / icon.Width, inner.Height / icon.Height);
            var size = fit >= 1
                ? new Vector2(icon.Width, icon.Height) * MathF.Floor(fit)
                : new Vector2(
                    MathF.Max(1, MathF.Round(icon.Width * fit)),
                    MathF.Max(1, MathF.Round(icon.Height * fit)));
            var corner = inner.Center - size / 2;
            var iconBox = UIBox2.FromDimensions(new Vector2(MathF.Round(corner.X), MathF.Round(corner.Y)), size);
            var modulate = State == TechNodeState.Unavailable ? TechTreeStyle.DimmedIcon : Color.White;
            handle.DrawTextureRect(icon, iconBox, modulate);
        }

        if (HoldProgress > 0)
        {
            var inset = MathF.Round(HoldBarInset * scale);
            var height = MathF.Max(3, MathF.Round(HoldBarHeight * scale));
            var track = UIBox2.FromDimensions(
                new Vector2(box.Left + inset, box.Top + inset),
                new Vector2(box.Width - inset * 2, height));
            handle.DrawRect(track, TechTreeStyle.HoldTrackColor);
            handle.DrawRect(
                UIBox2.FromDimensions(track.TopLeft, new Vector2(MathF.Round(track.Width * HoldProgress), height)),
                TechTreeStyle.HoldColor);
        }

        // The mark stays readable when zoomed out, but never covers most of a small node.
        var smallest = MathF.Min(MarkMinPixels, box.Width * 0.45f);
        var markSide = MathF.Round(MathF.Max(smallest, MarkSize * scale));
        var markInset = MathF.Round(MarkInset * scale);
        var mark = UIBox2.FromDimensions(
            new Vector2(box.Right - markInset - markSide, box.Bottom - markInset - markSide),
            new Vector2(markSide, markSide));
        TechTreeDrawing.DrawMark(handle, State, mark, scale);

        // Branches cross each other, so every node says which discipline it belongs to.
        var stripeInset = MathF.Round(4 * scale);
        var stripeHeight = MathF.Max(2, MathF.Round(4 * scale));
        handle.DrawRect(
            new UIBox2(
                stripeInset,
                box.Bottom - stripeInset - stripeHeight,
                MathF.Round(box.Width * 0.45f),
                box.Bottom - stripeInset),
            _disciplineColor);

        if (_flash > 0)
            handle.DrawRect(box, TechTreeStyle.FlashColor.WithAlpha(FlashAlpha * _flash / FlashDuration));
    }
}
