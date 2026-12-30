using System.Linq;
using System.Numerics;
using Content.Shared.Research.Prototypes;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Input;
using Robust.Shared.Timing;

namespace Content.Client.Silver.Research.UI;

/// <summary>
/// One page of the technology tree: nodes on a grid, arrows between them, panning by dragging.
/// The tree is built once. After that only the states of the nodes change, so the pan and the selection stay.
/// </summary>
public sealed class TechTreeView : Control
{
    private readonly record struct Edge(
        TechTreeNode From,
        TechTreeNode To,
        ArrowRoute Route,
        float Lane,
        float Port,
        Color Color);

    public Action? OnZoomChanged;

    /// <summary>
    /// A node was clicked and became the selected one, or a click on empty space cleared the selection.
    /// </summary>
    public Action<TechnologyPrototype?>? OnNodeSelected;

    /// <summary>
    /// The button was held on an available technology for <see cref="TechTreeLayout.HoldDuration"/>.
    /// The server checks everything again, the node only changes when the server says it is researched.
    /// </summary>
    public Action<TechnologyPrototype>? OnResearchRequested;

    /// <summary>
    /// Whether the player may research with this console at all. Without access holding does nothing.
    /// </summary>
    public bool CanResearch = true;

    private readonly Dictionary<string, TechTreeNode> _nodes = new();
    private readonly List<Edge> _edges = new();

    // Technologies that require nothing. The tree is opened on them.
    private readonly List<TechTreeNode> _roots = new();

    // The selected technology and everything that has to be researched before it.
    private readonly HashSet<TechTreeNode> _chain = new();

    // Scratch space for the corners of one arrow. The client sandbox does not allow stackalloc.
    private readonly Vector2[] _pathBuffer = new Vector2[6];

    private readonly UIBox2 _content; // everything that can be panned over, before panning
    private Vector2 _offset; // the pan, in virtual pixels
    private bool _centerPending = true; // centered once, when the tree first gets a size
    private int _zoomStep = TechTreeLayout.DefaultZoomStep;

    private TechTreeNode? _selected;
    private bool _pressed;
    private bool _dragging;
    private Vector2 _pressPosition;
    private Vector2 _lastPosition;
    private TechTreeNode? _pressedNode;

    // The node the button is being held on. Once the hold is done it stays here until the button
    // is released, so that holding longer does not ask again.
    private TechTreeNode? _holdNode;
    private float _holdTime;
    private bool _holdDone;

    /// <summary>
    /// How big the tree is shown, 1 is 100%.
    /// </summary>
    public float Zoom => TechTreeLayout.ZoomSteps[_zoomStep];

    public TechnologyPrototype? SelectedTechnology => _selected?.Technology;

    /// <summary>
    /// Creates the nodes and arrows of the technologies that have a position.
    /// </summary>
    public TechTreeView(
        IEnumerable<TechnologyPrototype> technologies,
        SpriteSystem sprite,
        Func<TechnologyPrototype, Color> getColor)
    {
        MouseFilter = MouseFilterMode.Stop;

        // Nodes and arrows must not be drawn over the rest of the window.
        RectClipContent = true;

        foreach (var technology in technologies)
        {
            if (technology.Position is not { } cell)
                continue;

            var node = new TechTreeNode(technology, cell, sprite.Frame0(technology.Icon), getColor(technology));
            AddChild(node);
            _nodes.Add(technology.ID, node);
        }

        BuildEdges(getColor);
        _content = TechTreeLayout.ContentBounds(_nodes.Values.Select(node => node.Cell));
    }

    /// <summary>
    /// An arrow goes from every prerequisite to the technology, if both are on this page.
    /// Everything about it that does not depend on pan and zoom is worked out here, once.
    /// </summary>
    private void BuildEdges(Func<TechnologyPrototype, Color> getColor)
    {
        var cells = _nodes.Values.Select(node => node.Cell).ToHashSet();

        // Every discipline turns its arrows at its own height, in the order of their main technologies.
        var disciplines = _nodes.Values
            .OrderByDescending(node => node.Cell.Y)
            .ThenBy(node => node.Cell.X)
            .Select(node => node.Technology.Discipline)
            .Distinct()
            .ToList();

        foreach (var node in _nodes.Values)
        {
            if (node.Technology.TechnologyPrerequisites.Count == 0)
                _roots.Add(node);

            var sources = new List<TechTreeNode>();
            foreach (var prerequisite in node.Technology.TechnologyPrerequisites)
            {
                if (_nodes.TryGetValue(prerequisite, out var from))
                    sources.Add(from);
            }

            // Arrows that enter the same node are spread out, in the order their sources stand in.
            sources = sources.OrderBy(source => source.Cell.X).ToList();
            var spacing = MathF.Min(
                TechTreeLayout.PortSpacing,
                TechTreeLayout.NodeSize * 0.7f / Math.Max(1, sources.Count - 1));

            for (var i = 0; i < sources.Count; i++)
            {
                var from = sources[i];
                var lane = disciplines.Count < 2
                    ? 0.5f
                    : 0.2f + 0.6f * disciplines.IndexOf(from.Technology.Discipline) / (disciplines.Count - 1);

                _edges.Add(new Edge(
                    from,
                    node,
                    TechTreeLayout.ChooseRoute(from.Cell, node.Cell, cells.Contains),
                    lane,
                    (i - (sources.Count - 1) / 2f) * spacing,
                    getColor(from.Technology)));
            }
        }
    }

    private void RecomputeChain()
    {
        _chain.Clear();
        if (_selected == null)
            return;

        var open = new Stack<TechTreeNode>();
        open.Push(_selected);

        while (open.TryPop(out var node))
        {
            if (!_chain.Add(node))
                continue;

            foreach (var edge in _edges)
            {
                if (edge.To == node)
                    open.Push(edge.From);
            }
        }
    }

    /// <summary>
    /// The pan that shows the tree from its start: the main technologies at the bottom, in the middle.
    /// </summary>
    private Vector2 HomeOffset(Vector2 viewSize)
    {
        var content = ZoomedContent();
        var offset = TechTreeLayout.CenterOffset(content, viewSize);
        if (_roots.Count == 0)
            return offset;

        var middle = _roots.Average(root =>
            TechTreeLayout.NodePosition(root.Cell).X + TechTreeLayout.NodeSize / 2);

        offset = new Vector2(viewSize.X / 2 - middle * Zoom, viewSize.Y - content.Bottom);
        return TechTreeLayout.ClampOffset(offset, content, viewSize);
    }

    /// <summary>
    /// Sets the state of every node. Nothing is rebuilt and the pan and the selection are left alone.
    /// </summary>
    public void UpdateStates(Func<TechnologyPrototype, TechNodeState> getState)
    {
        foreach (var node in _nodes.Values)
        {
            node.SetState(getState(node.Technology));
        }
    }

    /// <summary>
    /// Pans back to the main technologies.
    /// </summary>
    public void Center()
    {
        SetOffset(HomeOffset(Size));
    }

    public void ZoomIn()
    {
        SetZoomStep(_zoomStep + 1, Size / 2);
    }

    public void ZoomOut()
    {
        SetZoomStep(_zoomStep - 1, Size / 2);
    }

    // The point of the tree under the anchor stays where it is, as far as the limits of panning allow.
    private void SetZoomStep(int step, Vector2 anchor)
    {
        step = Math.Clamp(step, 0, TechTreeLayout.ZoomSteps.Length - 1);
        if (step == _zoomStep)
            return;

        // The node moves from under the cursor.
        CancelHold();

        var point = (anchor - _offset) / Zoom;
        _zoomStep = step;
        _offset = TechTreeLayout.ClampOffset(anchor - point * Zoom, ZoomedContent(), Size);

        InvalidateArrange();
        OnZoomChanged?.Invoke();
    }

    private UIBox2 ZoomedContent()
    {
        return new UIBox2(_content.Left * Zoom, _content.Top * Zoom, _content.Right * Zoom, _content.Bottom * Zoom);
    }

    protected override void MouseWheel(GUIMouseWheelEventArgs args)
    {
        base.MouseWheel(args);

        if (args.Delta.Y == 0)
            return;

        SetZoomStep(_zoomStep + Math.Sign(args.Delta.Y), args.RelativePosition);
        args.Handle();
    }

    protected override Vector2 ArrangeOverride(Vector2 finalSize)
    {
        // A tree that is arranged before it has a size can't be centered yet.
        if (_centerPending && finalSize.X > 0 && finalSize.Y > 0)
        {
            _offset = HomeOffset(finalSize);
            _centerPending = false;
        }

        // The view may have been resized.
        _offset = TechTreeLayout.ClampOffset(_offset, ZoomedContent(), finalSize);

        var nodeSize = new Vector2(TechTreeLayout.NodeSize, TechTreeLayout.NodeSize) * Zoom;
        foreach (var node in _nodes.Values)
        {
            node.Zoom = Zoom;
            node.Arrange(UIBox2.FromDimensions(TechTreeLayout.NodePosition(node.Cell) * Zoom + _offset, nodeSize));
        }

        return finalSize;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        // The nodes are children, so they are drawn after this and cover the ends of the arrows.
        var scale = UIScale * Zoom;
        var thickness = TechTreeStyle.PixelThickness(TechTreeLayout.ArrowThickness, scale);

        // With a technology selected, the way to it is drawn on top and the rest fades.
        foreach (var edge in _edges)
        {
            if (_selected == null)
                DrawEdge(handle, edge, scale, thickness, edge.Color);
            else if (!IsHighlighted(edge))
                DrawEdge(handle, edge, scale, thickness, edge.Color.WithAlpha(TechTreeStyle.FadedArrowAlpha));
        }

        if (_selected == null)
            return;

        foreach (var edge in _edges)
        {
            if (IsHighlighted(edge))
                DrawEdge(handle, edge, scale, thickness + 1, edge.Color);
        }
    }

    // Arrows on the way to the selected technology, and the ones to what it opens.
    private bool IsHighlighted(Edge edge)
    {
        return _chain.Contains(edge.To) || edge.From == _selected;
    }

    private void DrawEdge(DrawingHandleScreen handle, Edge edge, float scale, float thickness, Color color)
    {
        Span<Vector2> path = _pathBuffer;
        var count = TechTreeLayout.ArrowPath(
            PixelBox(edge.From),
            PixelBox(edge.To),
            edge.Route,
            edge.Lane,
            edge.Port * scale,
            TechTreeLayout.RowGap * scale,
            TechTreeLayout.ColumnGap * scale,
            path);

        TechTreeDrawing.DrawArrow(handle, path[..count], thickness, scale, color);
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);

        if (args.Function != EngineKeyFunctions.UIClick)
            return;

        _pressed = true;
        _dragging = false;
        _pressPosition = args.RelativePosition;
        _lastPosition = args.RelativePosition;
        _pressedNode = NodeAt(args.RelativePosition);

        // Only a technology that can be researched right now starts a hold.
        if (CanResearch && _pressedNode is { State: TechNodeState.Available } node)
        {
            CancelHold();
            _holdNode = node;
        }

        args.Handle();
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        if (_holdNode is not { } node || _holdDone)
            return;

        // The state came from the server and says it can't be researched any more, e.g. someone else did it.
        if (!CanResearch || node.State != TechNodeState.Available)
        {
            CancelHold();
            return;
        }

        _holdTime += args.DeltaSeconds;
        node.SetHoldProgress(_holdTime / TechTreeLayout.HoldDuration);

        if (_holdTime < TechTreeLayout.HoldDuration)
            return;

        _holdDone = true;
        node.SetHoldProgress(0);
        Select(node);
        OnResearchRequested?.Invoke(node.Technology);
    }

    protected override void MouseExited()
    {
        base.MouseExited();
        CancelHold();
    }

    private void CancelHold()
    {
        _holdNode?.SetHoldProgress(0);
        _holdNode = null;
        _holdTime = 0;
        _holdDone = false;
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);

        if (!_pressed)
            return;

        // The hold only goes on while the cursor stays on the node.
        if (_holdNode != null && NodeAt(args.RelativePosition) != _holdNode)
            CancelHold();

        // A press that barely moves is a click, not a drag.
        if (!_dragging && (args.RelativePosition - _pressPosition).Length() < TechTreeLayout.DragThreshold)
            return;

        _dragging = true;
        CancelHold();
        SetOffset(_offset + args.RelativePosition - _lastPosition);
        _lastPosition = args.RelativePosition;
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);

        if (args.Function != EngineKeyFunctions.UIClick || !_pressed)
            return;

        _pressed = false;
        CancelHold();

        // Clicking selects the node under the mouse, dragging only pans.
        if (!_dragging)
            Select(_pressedNode);

        _dragging = false;
        _pressedNode = null;
    }

    private void Select(TechTreeNode? node)
    {
        if (_selected == node)
            return;

        if (_holdNode != null && _holdNode != node)
            CancelHold();

        _selected?.SetSelected(false);
        _selected = node;
        node?.SetSelected(true);
        RecomputeChain();
        OnNodeSelected?.Invoke(node?.Technology);
    }

    private void SetOffset(Vector2 offset)
    {
        var clamped = TechTreeLayout.ClampOffset(offset, ZoomedContent(), Size);
        if (clamped == _offset)
            return;

        _offset = clamped;
        InvalidateArrange();
    }

    private TechTreeNode? NodeAt(Vector2 point)
    {
        foreach (var node in _nodes.Values)
        {
            if (UIBox2.FromDimensions(node.Position, node.Size).Contains(point))
                return node;
        }

        return null;
    }

    // Where a node really is on the screen, in pixels, as the engine draws it.
    private static UIBox2 PixelBox(TechTreeNode node)
    {
        return UIBox2.FromDimensions(node.PixelPosition, node.PixelSize);
    }
}
