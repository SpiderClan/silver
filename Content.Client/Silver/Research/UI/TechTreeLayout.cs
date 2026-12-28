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
    /// Distance between the left edges of two neighbouring columns.
    /// </summary>
    public const float ColumnStep = 84;

    /// <summary>
    /// Distance between the top edges of two neighbouring rows. The tree grows upwards: the four main
    /// technologies are in the bottom row and everything requires something below it.
    /// </summary>
    public const float RowStep = 112;

    /// <summary>
    /// Gap between two columns. Long arrows go up through it, past the nodes in their way.
    /// </summary>
    public const float ColumnGap = ColumnStep - NodeSize;

    /// <summary>
    /// Gap between two rows. Arrows turn in it.
    /// </summary>
    public const float RowGap = RowStep - NodeSize;

    /// <summary>
    /// Distance between the ends of the arrows that enter the same node.
    /// </summary>
    public const float PortSpacing = 16;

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
    public const float HoldDuration = 1f;

    /// <summary>
    /// The sizes the tree can be shown at, from 25% to 200%. The wheel and the buttons go one step at a time.
    /// </summary>
    public static readonly float[] ZoomSteps = { 0.25f, 0.33f, 0.5f, 0.67f, 0.75f, 1f, 1.25f, 1.5f, 1.75f, 2f };

    /// <summary>
    /// The index of 100% in <see cref="ZoomSteps"/>.
    /// </summary>
    public const int DefaultZoomStep = 5;

    /// <summary>
    /// Nodes whose centers are this close in a row are joined with a straight arrow.
    /// </summary>
    private const float StraightTolerance = 1.5f;

    public static Vector2 NodePosition(Vector2i cell)
    {
        return new Vector2(cell.X * ColumnStep, cell.Y * RowStep);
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
            min.X * ColumnStep - ContentPadding,
            min.Y * RowStep - ContentPadding,
            max.X * ColumnStep + NodeSize + ContentPadding,
            max.Y * RowStep + NodeSize + ContentPadding);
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
    /// Picks how the arrow between two cells gets past the nodes that lie between their rows.
    /// </summary>
    public static ArrowRoute ChooseRoute(Vector2i from, Vector2i to, Func<Vector2i, bool> occupied)
    {
        bool Clear(int column)
        {
            for (var row = Math.Min(from.Y, to.Y) + 1; row < Math.Max(from.Y, to.Y); row++)
            {
                if (occupied(new Vector2i(column, row)))
                    return false;
            }

            return true;
        }

        if (Clear(to.X))
            return ArrowRoute.TurnAtSource;

        return Clear(from.X) ? ArrowRoute.TurnAtTarget : ArrowRoute.Channel;
    }

    /// <summary>
    /// Works out the corners of the arrow from one node to another, in any coordinate space.
    /// The arrow leaves the top of <paramref name="from"/> and enters the bottom of <paramref name="to"/> above it
    /// (the other way round if the target is lower), turning inside the gaps between rows.
    /// </summary>
    /// <param name="lane">
    /// Where in a gap between rows the arrow turns, from 0 (top) to 1 (bottom). Every discipline has its own,
    /// so that the arrows of two disciplines do not run over each other.
    /// </param>
    /// <param name="port">How far from the middle of the target the arrow enters it.</param>
    /// <param name="path">Receives the corners, from the source to the target. Needs room for six.</param>
    /// <returns>How many corners were written: 2 to 6.</returns>
    public static int ArrowPath(
        UIBox2 from,
        UIBox2 to,
        ArrowRoute route,
        float lane,
        float port,
        float rowGap,
        float columnGap,
        Span<Vector2> path)
    {
        var fromX = from.Center.X;
        var toX = to.Center.X + port;

        // Both in one row: over the top, through the gap above them.
        if (MathF.Abs(from.Top - to.Top) <= StraightTolerance)
        {
            var over = from.Top - rowGap * (1 - lane);
            path[0] = new Vector2(fromX, from.Top);
            path[1] = new Vector2(fromX, over);
            path[2] = new Vector2(toX, over);
            path[3] = new Vector2(toX, to.Top);
            return 4;
        }

        var up = to.Top < from.Top;
        var start = up ? from.Top : from.Bottom;
        var end = up ? to.Bottom : to.Top;
        var nearSource = up ? start - rowGap * (1 - lane) : start + rowGap * lane;
        var nearTarget = up ? end + rowGap * lane : end - rowGap * (1 - lane);

        if (route == ArrowRoute.Channel)
        {
            var side = from.Center.X > to.Center.X ? 1 : -1;
            var channel = to.Center.X + side * (to.Width + columnGap) / 2;

            path[0] = new Vector2(fromX, start);
            path[1] = new Vector2(fromX, nearSource);
            path[2] = new Vector2(channel, nearSource);
            path[3] = new Vector2(channel, nearTarget);
            path[4] = new Vector2(toX, nearTarget);
            path[5] = new Vector2(toX, end);
            return 6;
        }

        if (MathF.Abs(toX - fromX) <= StraightTolerance)
        {
            path[0] = new Vector2(fromX, start);
            path[1] = new Vector2(fromX, end);
            return 2;
        }

        var turn = route == ArrowRoute.TurnAtSource ? nearSource : nearTarget;
        path[0] = new Vector2(fromX, start);
        path[1] = new Vector2(fromX, turn);
        path[2] = new Vector2(toX, turn);
        path[3] = new Vector2(toX, end);
        return 4;
    }
}

/// <summary>
/// How an arrow gets from the row of its source to the row of its target.
/// </summary>
public enum ArrowRoute : byte
{
    /// <summary>
    /// Sideways right after the source, then straight along the column of the target.
    /// </summary>
    TurnAtSource,

    /// <summary>
    /// Straight along the column of the source, sideways right before the target.
    /// </summary>
    TurnAtTarget,

    /// <summary>
    /// Both columns have nodes in the way, so it goes through the gap next to the column of the target.
    /// </summary>
    Channel,
}
