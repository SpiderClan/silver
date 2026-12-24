using System.Numerics;
using Content.Client.Lathe;
using Content.Shared.Research.Components;
using Content.Shared.Research.Prototypes;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client.Silver.Research.UI;

/// <summary>
/// The panel on the right of the research tree: what the selected technology is, what it needs and what it unlocks.
/// Without a selected technology it shows a hint instead.
/// It is kept short: the sections that have nothing in them are not shown.
/// What does not change while a technology stays selected (name, description, unlocks) is built once in
/// <see cref="SetTechnology"/>. What changes with the points and the database (requirements)
/// is rebuilt by <see cref="SetRequirements"/>. The panel only shows things, it sends nothing to the server.
/// </summary>
public sealed class TechInfoPanel : Control
{
    private const float IconSize = 32;
    private const int RowSeparation = 2;
    private const int SectionSeparation = 6;

    private readonly IPrototypeManager _prototype;
    private readonly IEntityManager _entity;
    private readonly SpriteSystem _sprite;
    private readonly LatheSystem _lathe;

    private readonly RichTextLabel _emptyLabel;
    private readonly ScrollContainer _scroll;
    private readonly RichTextLabel _name;
    private readonly RichTextLabel _description;
    private readonly RichTextLabel _requirementsHeading;
    private readonly BoxContainer _requirements;
    private readonly RichTextLabel _unlocksHeading;
    private readonly BoxContainer _unlocks;

    /// <summary>
    /// The technology the panel shows, or null while nothing is selected.
    /// </summary>
    public TechnologyPrototype? Technology { get; private set; }

    public TechInfoPanel(IPrototypeManager prototype, IEntityManager entity, SpriteSystem sprite, LatheSystem lathe)
    {
        _prototype = prototype;
        _entity = entity;
        _sprite = sprite;
        _lathe = lathe;

        _emptyLabel = new RichTextLabel
        {
            HorizontalAlignment = HAlignment.Center,
            VerticalAlignment = VAlignment.Center,
            Margin = new Thickness(10),
        };
        _emptyLabel.SetMessage(PlainText(Loc.GetString("research-tree-info-empty")));

        _name = new RichTextLabel();
        _description = new RichTextLabel { Visible = false };
        _requirementsHeading = Heading("research-tree-info-requirements");
        _requirements = NewColumn(RowSeparation);
        _unlocksHeading = Heading("research-tree-info-unlocks");
        _unlocks = NewColumn(RowSeparation);

        var content = NewColumn(SectionSeparation);
        content.Margin = new Thickness(10);
        content.HorizontalExpand = true;
        content.AddChild(_name);
        content.AddChild(_description);
        content.AddChild(_requirementsHeading);
        content.AddChild(_requirements);
        content.AddChild(_unlocksHeading);
        content.AddChild(_unlocks);

        _scroll = new ScrollContainer
        {
            HScrollEnabled = false,
            HorizontalExpand = true,
            VerticalExpand = true,
            Visible = false,
        };
        _scroll.AddChild(content);

        AddChild(_emptyLabel);
        AddChild(_scroll);
    }

    /// <summary>
    /// Shows a technology, or the empty state for null.
    /// Call <see cref="SetRequirements"/> after it, which fills in what depends on the state of the console.
    /// </summary>
    public void SetTechnology(TechnologyPrototype? technology)
    {
        if (ReferenceEquals(Technology, technology))
            return;

        Technology = technology;

        _emptyLabel.Visible = technology == null;
        _scroll.Visible = technology != null;
        _requirements.RemoveAllChildren();
        _unlocks.RemoveAllChildren();
        _unlocksHeading.Visible = false;

        if (technology == null)
            return;

        _name.SetMessage(Markup(Bold(Loc.GetString(technology.Name))));

        _description.Visible = technology.Description != null;
        if (technology.Description is { } description)
            _description.SetMessage(PlainText(Loc.GetString(description)));

        BuildUnlocks(technology);
    }

    /// <summary>
    /// Fills in the requirements.
    /// </summary>
    /// <param name="isUnlocked">Whether a technology is researched in the technology database of the console.</param>
    /// <param name="counters">
    /// The counters of the console, one for every kind of points that is not locked. The cost of the technology
    /// is shown for each of them, with the name and the color of that kind of points.
    /// </param>
    public void SetRequirements(
        Func<string, bool> isUnlocked,
        IReadOnlyList<ResearchConsoleCounter> counters)
    {
        if (Technology is not { } technology)
            return;

        _requirements.RemoveAllChildren();

        foreach (var prerequisite in technology.TechnologyPrerequisites)
        {
            string id = prerequisite;
            var name = _prototype.TryIndex<TechnologyPrototype>(prerequisite, out var prerequisiteProto)
                ? Loc.GetString(prerequisiteProto.Name)
                : id;
            var done = isUnlocked(id);

            AddRow(_requirements, Markup(Loc.GetString("research-tree-info-prerequisite",
                ("name", FormattedMessage.EscapeText(name)),
                ("status", Loc.GetString(done
                    ? "research-tree-info-prerequisite-done"
                    : "research-tree-info-prerequisite-missing")),
                ("color", done ? TechTreeStyle.DoneTextColor : TechTreeStyle.MissingTextColor))));
        }

        // One line for every kind of points the technology costs. A kind it costs nothing in has nothing to show,
        // and neither has a locked kind, which is not in the list of counters.
        // The color is the one of the kind of points, so it looks the same here as in the top bar.
        foreach (var counter in counters)
        {
            var need = technology.GetCost(counter.Id);
            if (need <= 0)
                continue;

            AddRow(_requirements, Markup(Loc.GetString("research-tree-info-cost",
                ("name", FormattedMessage.EscapeText(Loc.GetString(counter.Name))),
                ("have", counter.Value),
                ("need", need),
                ("color", counter.Color))));
        }

        _requirementsHeading.Visible = _requirements.ChildCount > 0;
    }

    private void BuildUnlocks(TechnologyPrototype technology)
    {
        foreach (var recipeId in technology.RecipeUnlocks)
        {
            if (!_prototype.TryIndex<LatheRecipePrototype>(recipeId, out var recipe))
                continue;

            var name = new RichTextLabel
            {
                HorizontalExpand = true,
                VerticalAlignment = VAlignment.Center,
            };
            name.SetMessage(PlainText(_lathe.GetRecipeName(recipe)));

            _unlocks.AddChild(new BoxContainer
            {
                Orientation = BoxContainer.LayoutOrientation.Horizontal,
                SeparationOverride = 6,
                Children = { CreateRecipeIcon(recipe), name },
            });
        }

        // A technology that unlocks nothing has no such section.
        _unlocksHeading.Visible = _unlocks.ChildCount > 0;
    }

    /// <summary>
    /// The icon of a recipe, chosen the same way as in the window of the lathe.
    /// </summary>
    private Control CreateRecipeIcon(LatheRecipePrototype recipe)
    {
        var size = new Vector2(IconSize, IconSize);

        if (recipe.Icon != null)
        {
            return new TextureRect
            {
                Texture = _sprite.Frame0(recipe.Icon),
                Stretch = TextureRect.StretchMode.KeepCentered,
                SetSize = size,
            };
        }

        if (recipe.Result is { } result)
            return new EntityPrototypeView(result, _entity) { SetSize = size };

        return new Control { SetSize = size };
    }

    private static BoxContainer NewColumn(int separation)
    {
        return new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = separation,
        };
    }

    private static RichTextLabel Heading(string locId)
    {
        var label = new RichTextLabel
        {
            Margin = new Thickness(0, 6, 0, 0),
            Visible = false,
        };
        label.SetMessage(Markup(Bold(Loc.GetString(locId))));
        return label;
    }

    private static void AddRow(BoxContainer parent, FormattedMessage message)
    {
        var label = new RichTextLabel();
        label.SetMessage(message);
        parent.AddChild(label);
    }

    private static string Bold(string text)
    {
        return $"[bold]{FormattedMessage.EscapeText(text)}[/bold]";
    }

    private static FormattedMessage Markup(string markup)
    {
        var message = new FormattedMessage();
        message.AddMarkupOrThrow(markup);
        return message;
    }

    /// <summary>
    /// Text that is shown as it is, so brackets in a name or a description are not taken for tags.
    /// </summary>
    private static FormattedMessage PlainText(string text)
    {
        var message = new FormattedMessage();
        message.AddText(text);
        return message;
    }
}
