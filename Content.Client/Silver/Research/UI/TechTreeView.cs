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
    private readonly record struct Edge(TechTreeNode From, TechTreeNode To);

    private readonly Dictionary<string, TechTreeNode> _nodes = new();
    private readonly List<Edge> _edges = new();

    /// <summary>
    /// Scratch space for the corners of one arrow. The client sandbox does not allow stackalloc.
    /// </summary>
    private readonly Vector2[] _pathBuffer = new Vector2[4];

    /// <summary>
    /// Everything that can be panned over, in the coordinates of the tree before panning.
    /// </summary>
    private UIBox2 _content;

    /// <summary>
    /// How far the tree is moved from its own coordinates, in virtual pixels.
    /// </summary>
    private Vector2 _offset;

    /// <summary>
    /// The tree is centered once, when it first gets a size.
    /// </summary>
    private bool _centerPending = true;

    private TechTreeNode? _selected;
    private bool _pressed;
    private bool _dragging;
    private Vector2 _pressPosition;
    private Vector2 _lastPosition;
    private TechTreeNode? _pressedNode;

    /// <summary>
    /// The node the button is being held on, and for how long. Null when no hold is going.
    /// </summary>
    private TechTreeNode? _holdNode;
    private float _holdTime;

    /// <summary>
    /// A node was clicked and became the selected one.
    /// </summary>
    public Action<TechnologyPrototype>? OnNodeSelected;

    /// <summary>
    /// The button was held on a technology for <see cref="TechTreeLayout.HoldDuration"/>, so the player wants to
    /// research it. Only asks: the node does not become researched until the server says so.
    /// </summary>
    public Action<TechnologyPrototype>? OnResearchRequested;

    public TechnologyPrototype? SelectedTechnology => _selected?.Technology;

    public TechTreeView()
    {
        MouseFilter = MouseFilterMode.Stop;

        // Nodes and arrows must not be drawn over the rest of the window.
        RectClipContent = true;
    }

    /// <summary>
    /// Creates the nodes and arrows of the technologies that have a position.
    /// The pan and the selected technology are kept, if it is still there.
    /// </summary>
    public void Build(IEnumerable<TechnologyPrototype> technologies, SpriteSystem sprite)
    {
        var selectedId = _selected?.Technology.ID;
        var wasEmpty = _nodes.Count == 0;

        CancelHold();
        RemoveAllChildren();
        _nodes.Clear();
        _edges.Clear();
        _selected = null;
        _pressedNode = null;
        _pressed = false;
        _dragging = false;

        foreach (var technology in technologies)
        {
            if (technology.Position is not { } cell)
                continue;

            var node = new TechTreeNode(technology, cell, sprite.Frame0(technology.Icon));
            AddChild(node);
            _nodes.Add(technology.ID, node);
        }

        // An arrow goes from every prerequisite to the technology, if both are on this page.
        foreach (var node in _nodes.Values)
        {
            foreach (var prerequisite in node.Technology.TechnologyPrerequisites)
            {
                if (_nodes.TryGetValue(prerequisite, out var from))
                    _edges.Add(new Edge(from, node));
            }
        }

        _content = TechTreeLayout.ContentBounds(_nodes.Values.Select(node => node.Cell));

        // A tree that had nothing to show has not been centered on anything yet.
        if (wasEmpty)
            _centerPending = true;

        if (selectedId != null && _nodes.TryGetValue(selectedId, out var restored))
        {
            _selected = restored;
            restored.SetSelected(true);
        }

        InvalidateArrange();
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
    /// Pans the tree so that its middle is in the middle of the view.
    /// </summary>
    public void Center()
    {
        SetOffset(TechTreeLayout.CenterOffset(_content, Size));
    }

    protected override Vector2 ArrangeOverride(Vector2 finalSize)
    {
        // A tree that is arranged before it has a size can't be centered yet.
        if (_centerPending && finalSize.X > 0 && finalSize.Y > 0)
        {
            _offset = TechTreeLayout.CenterOffset(_content, finalSize);
            _centerPending = false;
        }

        // The view may have been resized.
        _offset = TechTreeLayout.ClampOffset(_offset, _content, finalSize);

        var nodeSize = new Vector2(TechTreeLayout.NodeSize, TechTreeLayout.NodeSize);
        foreach (var node in _nodes.Values)
        {
            node.Arrange(UIBox2.FromDimensions(TechTreeLayout.NodePosition(node.Cell) + _offset, nodeSize));
        }

        return finalSize;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        // The nodes are children, so they are drawn after this and cover the ends of the arrows.
        var scale = UIScale;
        var thickness = TechTreeStyle.PixelThickness(TechTreeLayout.ArrowThickness, scale);
        var visible = new UIBox2(0, 0, PixelSize.X, PixelSize.Y);
        Span<Vector2> path = _pathBuffer;

        foreach (var edge in _edges)
        {
            var from = PixelBox(edge.From);
            var to = PixelBox(edge.To);

            // An arrow lies between its two nodes, so it can only be seen if some of that area is in the view.
            var area = new UIBox2(
                MathF.Min(from.Left, to.Left),
                MathF.Min(from.Top, to.Top),
                MathF.Max(from.Right, to.Right),
                MathF.Max(from.Bottom, to.Bottom));
            if (!visible.Intersects(area))
                continue;

            var count = TechTreeLayout.ArrowPath(from, to, TechTreeLayout.Gutter * scale, path);
            if (count < 2)
                continue;

            TechTreeDrawing.DrawArrow(handle, path[..count], thickness, scale, TechTreeStyle.ArrowColor);
        }
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        if (_holdNode is not { } node)
            return;

        // The technology can't be researched any more, for instance the points were spent while the button was down.
        if (node.State != TechNodeState.Available)
        {
            CancelHold();
            return;
        }

        _holdTime += args.DeltaSeconds;
        if (_holdTime < TechTreeLayout.HoldDuration)
        {
            node.SetHoldProgress(_holdTime / TechTreeLayout.HoldDuration);
            return;
        }

        // Done. The button has to be released and pressed again for another hold.
        CancelHold();
        OnResearchRequested?.Invoke(node.Technology);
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

        // A hold only starts on a technology that can be researched. Pressing it selects it too, so the panel
        // shows what is being held. Any other node is selected by a click, as before.
        if (_pressedNode is { State: TechNodeState.Available } node)
        {
            Select(node);
            _holdNode = node;
            _holdTime = 0;
        }

        args.Handle();
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);

        if (!_pressed)
            return;

        // A press that barely moves is a click, not a drag.
        if (!_dragging && (args.RelativePosition - _pressPosition).Length() < TechTreeLayout.DragThreshold)
        {
            // The cursor left the node the button is held on.
            if (_holdNode != null && NodeAt(args.RelativePosition) != _holdNode)
                CancelHold();

            return;
        }

        // A drag pans the tree, it is not a hold.
        CancelHold();
        _dragging = true;
        SetOffset(_offset + args.RelativePosition - _lastPosition);
        _lastPosition = args.RelativePosition;
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);

        if (args.Function != EngineKeyFunctions.UIClick || !_pressed)
            return;

        CancelHold();
        _pressed = false;

        // Clicking selects the node under the mouse, dragging only pans.
        if (!_dragging && _pressedNode != null)
            Select(_pressedNode);

        _dragging = false;
        _pressedNode = null;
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
    }

    private void Select(TechTreeNode node)
    {
        if (_selected == node)
            return;

        // Another node became the selected one.
        if (_holdNode != node)
            CancelHold();

        _selected?.SetSelected(false);
        _selected = node;
        node.SetSelected(true);
        OnNodeSelected?.Invoke(node.Technology);
    }

    private void SetOffset(Vector2 offset)
    {
        var clamped = TechTreeLayout.ClampOffset(offset, _content, Size);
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

    /// <summary>
    /// Where a node really is on the screen, in pixels, as the engine draws it.
    /// </summary>
    private static UIBox2 PixelBox(TechTreeNode node)
    {
        return UIBox2.FromDimensions(node.PixelPosition, node.PixelSize);
    }
}
