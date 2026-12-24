using System.Numerics;
using Robust.Client.Graphics;

namespace Content.Client.Silver.Research.UI;

/// <summary>
/// Drawing of the arrows and the marks of the technology tree. All coordinates here are real pixels.
/// </summary>
public static class TechTreeDrawing
{
    /// <summary>
    /// How far the tip of an arrow reaches into its node. The node is drawn over it, so no gap is left
    /// when the pixel position of the node was rounded.
    /// </summary>
    private const float TipOverlap = 2;

    // The client sandbox does not allow stackalloc, so the scratch space is reused instead.
    // The UI is drawn on one thread, and the three buffers are never in use for two things at once.
    private static readonly Vector2[] PointsBuffer = new Vector2[4];
    private static readonly Vector2[] HeadBuffer = new Vector2[3];
    private static readonly Vector2[] QuadBuffer = new Vector2[6];

    /// <summary>
    /// Draws an arrow along the corners in <paramref name="path"/>, which must be 2 to 4 long and made of
    /// horizontal and vertical segments.
    /// </summary>
    /// <param name="thickness">Thickness of the line in whole pixels.</param>
    /// <param name="scale">The UI scale, which sizes the arrowhead.</param>
    public static void DrawArrow(
        DrawingHandleScreen handle,
        ReadOnlySpan<Vector2> path,
        float thickness,
        float scale,
        Color color)
    {
        // Lines are put on whole pixels so that they stay sharp.
        Span<Vector2> points = PointsBuffer.AsSpan(0, path.Length);
        for (var i = 0; i < path.Length; i++)
        {
            points[i] = new Vector2(SnapLineCenter(path[i].X, thickness), SnapLineCenter(path[i].Y, thickness));
        }

        var tip = points[^1];
        var lastSegment = tip - points[^2];
        var lastLength = lastSegment.Length();
        if (lastLength <= 0)
            return;

        var direction = lastSegment / lastLength;
        var headLength = MathF.Min(MathF.Round(TechTreeLayout.ArrowHeadLength * scale), lastLength);
        var headBase = tip - direction * headLength;

        // The line stops at the base of the head, or it would show around the point of the head.
        points[^1] = headBase;
        for (var i = 0; i < points.Length - 1; i++)
        {
            DrawThickLine(handle, points[i], points[i + 1], thickness, thickness / 2, color);
        }

        var side = new Vector2(-direction.Y, direction.X) * (TechTreeLayout.ArrowHeadHalfWidth * scale);
        Span<Vector2> head = HeadBuffer;
        head[0] = tip + direction * TipOverlap;
        head[1] = headBase + side;
        head[2] = headBase - side;
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, head, color);
    }

    /// <summary>
    /// Draws a straight line of the given thickness.
    /// </summary>
    /// <param name="extend">How far both ends are lengthened, to close the corners between segments.</param>
    public static void DrawThickLine(
        DrawingHandleScreen handle,
        Vector2 from,
        Vector2 to,
        float thickness,
        float extend,
        Color color)
    {
        var direction = to - from;
        var length = direction.Length();
        if (length <= 0)
            return;

        direction /= length;
        from -= direction * extend;
        to += direction * extend;

        var half = new Vector2(-direction.Y, direction.X) * (thickness / 2);
        Span<Vector2> quad = QuadBuffer;
        quad[0] = from + half;
        quad[1] = from - half;
        quad[2] = to - half;
        quad[3] = from + half;
        quad[4] = to - half;
        quad[5] = to + half;
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, quad, color);
    }

    /// <summary>
    /// Draws the mark of a state in the corner of a node: a lock, a check mark or three dots.
    /// Nothing for an available node.
    /// </summary>
    /// <param name="box">The square of the mark.</param>
    public static void DrawMark(DrawingHandleScreen handle, TechNodeState state, UIBox2 box, float scale)
    {
        if (state == TechNodeState.Available)
            return;

        TechTreeStyle.BadgeBox(state, scale).Draw(handle, box, scale);

        var color = TechTreeStyle.StateColor(state);
        var unit = box.Width;
        var origin = box.TopLeft;

        switch (state)
        {
            case TechNodeState.Researched:
            {
                var thickness = MathF.Max(1, MathF.Round(unit * 0.12f));
                var a = origin + new Vector2(0.22f, 0.52f) * unit;
                var b = origin + new Vector2(0.42f, 0.72f) * unit;
                var c = origin + new Vector2(0.78f, 0.28f) * unit;
                DrawThickLine(handle, a, b, thickness, thickness / 2, color);
                DrawThickLine(handle, b, c, thickness, thickness / 2, color);
                break;
            }
            case TechNodeState.NotEnoughPoints:
            {
                var side = MathF.Max(1, MathF.Round(unit * 0.13f));
                for (var i = 0; i < 3; i++)
                {
                    var center = origin + new Vector2(0.27f + 0.23f * i, 0.5f) * unit;
                    var corner = new Vector2(MathF.Round(center.X - side / 2), MathF.Round(center.Y - side / 2));
                    handle.DrawRect(UIBox2.FromDimensions(corner, new Vector2(side, side)), color);
                }

                break;
            }
            default:
            {
                // A lock: a body and a shackle above it.
                var thickness = MathF.Max(1, MathF.Round(unit * 0.09f));
                var bodyCorner = origin + new Vector2(0.25f, 0.50f) * unit;
                var bodyEnd = origin + new Vector2(0.75f, 0.80f) * unit;
                var bodyLeft = MathF.Round(bodyCorner.X);
                var bodyTop = MathF.Round(bodyCorner.Y);
                var bodyRight = MathF.Max(MathF.Round(bodyEnd.X), bodyLeft + 1);
                var bodyBottom = MathF.Max(MathF.Round(bodyEnd.Y), bodyTop + 1);
                handle.DrawRect(new UIBox2(bodyLeft, bodyTop, bodyRight, bodyBottom), color);

                var leftBottom = origin + new Vector2(0.34f, 0.50f) * unit;
                var leftTop = origin + new Vector2(0.34f, 0.28f) * unit;
                var rightTop = origin + new Vector2(0.66f, 0.28f) * unit;
                var rightBottom = origin + new Vector2(0.66f, 0.50f) * unit;
                DrawThickLine(handle, leftBottom, leftTop, thickness, thickness / 2, color);
                DrawThickLine(handle, leftTop, rightTop, thickness, thickness / 2, color);
                DrawThickLine(handle, rightTop, rightBottom, thickness, thickness / 2, color);
                break;
            }
        }
    }

    /// <summary>
    /// Moves the center of a line to where its edges fall on whole pixels.
    /// </summary>
    private static float SnapLineCenter(float value, float thickness)
    {
        var even = ((int) MathF.Round(thickness) & 1) == 0;
        return even ? MathF.Round(value) : MathF.Floor(value) + 0.5f;
    }
}
