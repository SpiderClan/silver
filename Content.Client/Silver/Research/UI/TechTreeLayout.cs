using System.Numerics;
using Robust.Client.Graphics;

namespace Content.Client.Silver.Research.UI;

/// <summary>
/// Layout of the technology tree and the geometry of its arrows.
/// Sizes are in virtual pixels, as the engine lays out controls. Only drawing works in real pixels.
/// </summary>
public static class TechTreeLayout
{
    /// <summary>
    /// Side of a node.
    /// </summary>
    public const float NodeSize = 56;

    /// <summary>
    /// Distance between the nodes of two neighbouring cells, from one node's corner to the same corner of the next.
    /// </summary>
    public const float CellStep = 96;

    /// <summary>
    /// Gap between the nodes of two neighbouring cells. Arrows turn in it.
    /// </summary>
    public const float Gutter = CellStep - NodeSize;

    /// <summary>
    /// Space around the outermost nodes that can still be panned over.
    /// </summary>
    public const float ContentPadding = 40;

    public const float ArrowThickness = 2;
    public const float ArrowHeadLength = 10;
    public const float ArrowHeadHalfWidth = 5;

    /// <summary>
    /// How far the mouse has to move with the button down before a click turns into a drag.
    /// </summary>
    public const float DragThreshold = 4;

    /// <summary>
    /// How long the left button has to be held on a technology that can be researched, in seconds.
    /// </summary>
    public const float HoldDuration = 1.5f;

    /// <summary>
    /// Nodes whose centers are this close in a row are joined with a straight arrow.
    /// </summary>
    private const float StraightTolerance = 1.5f;

    public static Vector2 NodePosition(Vector2i cell)
    {
        return new Vector2(cell.X * CellStep, cell.Y * CellStep);
    }

    /// <summary>
    /// Bounds of everything that can be panned over, in the coordinates of the tree before panning.
    /// </summary>
    public static UIBox2 ContentBounds(IEnumerable<Vector2i> cells)
    {
        var any = false;
        var min = Vector2i.Zero;
        var max = Vector2i.Zero;

        foreach (var cell in cells)
        {
            if (!any)
            {
                min = max = cell;
                any = true;
                continue;
            }

            min = new Vector2i(Math.Min(min.X, cell.X), Math.Min(min.Y, cell.Y));
            max = new Vector2i(Math.Max(max.X, cell.X), Math.Max(max.Y, cell.Y));
        }

        if (!any)
            return UIBox2.FromDimensions(Vector2.Zero, Vector2.Zero);

        return new UIBox2(
            min.X * CellStep - ContentPadding,
            min.Y * CellStep - ContentPadding,
            max.X * CellStep + NodeSize + ContentPadding,
            max.Y * CellStep + NodeSize + ContentPadding);
    }

    /// <summary>
    /// The pan that puts the middle of the content in the middle of the view.
    /// </summary>
    public static Vector2 CenterOffset(UIBox2 content, Vector2 viewSize)
    {
        return new Vector2(
            CenterAxis(content.Left, content.Width, viewSize.X),
            CenterAxis(content.Top, content.Height, viewSize.Y));
    }

    /// <summary>
    /// Keeps the pan inside the content: content that is smaller than the view stays centered,
    /// content that is bigger can't be dragged so far that an edge of it comes into the view.
    /// </summary>
    public static Vector2 ClampOffset(Vector2 offset, UIBox2 content, Vector2 viewSize)
    {
        return new Vector2(
            ClampAxis(offset.X, content.Left, content.Width, viewSize.X),
            ClampAxis(offset.Y, content.Top, content.Height, viewSize.Y));
    }

    private static float CenterAxis(float min, float size, float view)
    {
        return (view - size) / 2 - min;
    }

    private static float ClampAxis(float offset, float min, float size, float view)
    {
        if (size <= view)
            return CenterAxis(min, size, view);

        // The near edge of the content may not move past the near edge of the view, nor the far edge past the far one.
        return Math.Clamp(offset, view - (min + size), -min);
    }

    /// <summary>
    /// Works out the corners of the arrow from one node to another, in any coordinate space.
    /// The arrow leaves the side of <paramref name="from"/> that faces <paramref name="to"/> and enters the facing side
    /// of <paramref name="to"/>. If the nodes are in different columns it turns inside the gutter next to the source.
    /// </summary>
    /// <param name="gutter">The gap between neighbouring nodes in the same space as the boxes.</param>
    /// <param name="path">Receives the corners, from the source to the target. Needs room for four.</param>
    /// <returns>How many corners were written: 2 to 4, or 0 if the nodes overlap.</returns>
    public static int ArrowPath(UIBox2 from, UIBox2 to, float gutter, Span<Vector2> path)
    {
        if (to.Left >= from.Right || to.Right <= from.Left)
        {
            var toTheRight = to.Left >= from.Right;
            var start = new Vector2(toTheRight ? from.Right : from.Left, from.Center.Y);
            var end = new Vector2(toTheRight ? to.Left : to.Right, to.Center.Y);

            path[0] = start;
            if (MathF.Abs(end.Y - start.Y) <= StraightTolerance)
            {
                path[1] = new Vector2(end.X, start.Y);
                return 2;
            }

            var turnX = toTheRight ? start.X + gutter / 2 : start.X - gutter / 2;
            path[1] = new Vector2(turnX, start.Y);
            path[2] = new Vector2(turnX, end.Y);
            path[3] = end;
            return 4;
        }

        // The same column: straight up or down.
        var x = from.Center.X;
        if (to.Top >= from.Bottom)
        {
            path[0] = new Vector2(x, from.Bottom);
            path[1] = new Vector2(x, to.Top);
            return 2;
        }

        if (to.Bottom <= from.Top)
        {
            path[0] = new Vector2(x, from.Top);
            path[1] = new Vector2(x, to.Bottom);
            return 2;
        }

        return 0;
    }
}
