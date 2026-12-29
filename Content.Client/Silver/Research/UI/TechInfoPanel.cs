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
/// <see cref="SetTechnology"/> builds what stays while a technology is selected,
/// <see cref="SetRequirements"/> fills in what changes with the points and the database.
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

    // Null while nothing is selected.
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
    /// <param name="counters">The counters of the console, one for every kind of points that is not locked.</param>
    public void SetRequirements(
        Func<string, bool> isUnlocked,
        IReadOnlyList<ResearchConsoleCounter> counters)
    {
        if (Technology is not { } technology)
            return;

        // This runs every time the points change, so the labels are reused.
        var rows = 0;

        foreach (var prerequisite in technology.TechnologyPrerequisites)
        {
            string id = prerequisite;
            var name = _prototype.TryIndex<TechnologyPrototype>(prerequisite, out var prerequisiteProto)
                ? Loc.GetString(prerequisiteProto.Name)
                : id;
            var done = isUnlocked(id);

            SetRow(rows++, Loc.GetString("research-tree-info-prerequisite",
                ("name", FormattedMessage.EscapeText(name)),
                ("status", Loc.GetString(done
                    ? "research-tree-info-prerequisite-done"
                    : "research-tree-info-prerequisite-missing")),
                ("color", done ? TechTreeStyle.DoneTextColor : TechTreeStyle.MissingTextColor)));
        }

        // One line for every kind of points the technology costs, in the color the top bar uses for it.
        foreach (var counter in counters)
        {
            var need = technology.GetCost(counter.Id);
            if (need <= 0)
                continue;

            SetRow(rows++, Loc.GetString("research-tree-info-cost",
                ("name", FormattedMessage.EscapeText(Loc.GetString(counter.Name))),
                ("have", counter.Value),
                ("need", need),
                ("color", counter.Color)));
        }

        while (_requirements.ChildCount > rows)
        {
            _requirements.RemoveChild(_requirements.GetChild(rows));
        }

        _requirementsHeading.Visible = rows > 0;
    }

    private void SetRow(int index, string markup)
    {
        if (index == _requirements.ChildCount)
            _requirements.AddChild(new RichTextLabel());

        ((RichTextLabel) _requirements.GetChild(index)).SetMessage(Markup(markup));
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

    // The icon of a recipe, chosen the same way as in the window of the lathe.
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

    // Shown as it is, so brackets in a name or a description are not taken for tags.
    private static FormattedMessage PlainText(string text)
    {
        var message = new FormattedMessage();
        message.AddText(text);
        return message;
    }
}
