using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared.Research.Prototypes;

/// <summary>
/// This is a prototype for a technology that can be unlocked.
/// </summary>
[Prototype]
public sealed partial class TechnologyPrototype : IPrototype
{
    /// <inheritdoc/>
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// The name of the technology.
    /// Supports locale strings
    /// </summary>
    [DataField(required: true)]
    public LocId Name = string.Empty;

    /// <summary>
    /// A player facing description of the technology.
    /// Supports locale strings.
    /// </summary>
    [DataField]
    public LocId? Description;

    /// <summary>
    /// An icon used to visually represent the technology in UI.
    /// </summary>
    [DataField(required: true)]
    public SpriteSpecifier Icon = default!;

    /// <summary>
    /// What research discipline this technology belongs to.
    /// </summary>
    [DataField(required: true)]
    public ProtoId<TechDisciplinePrototype> Discipline;

    /// <summary>
    /// What tier research is this?
    /// The tier governs how much lower-tier technology
    /// needs to be unlocked before this one.
    /// 0 (the default) means no tier: there is no tier requirement, the technology
    /// does not count towards tier progress, ignores the discipline lockout
    /// and is never put on technology disks.
    /// </summary>
    [DataField]
    public int Tier;

    /// <summary>
    /// Hidden tech is not ever available at the research console.
    /// </summary>
    [DataField]
    public bool Hidden;

    /// <summary>
    /// How much research is needed to unlock. These are the plain research points, the kind with
    /// <see cref="ResearchPointPrototype.DefaultId"/>. The other kinds are in <see cref="ExtraCosts"/>.
    /// </summary>
    [DataField]
    public int Cost = 10000;

    /// <summary>
    /// How much of each other kind of research points is needed to unlock, on top of <see cref="Cost"/>.
    /// A kind that is not listed costs nothing. An entry for the default kind is ignored, use <see cref="Cost"/>.
    /// </summary>
    [DataField]
    public Dictionary<ProtoId<ResearchPointPrototype>, int> ExtraCosts = new();

    /// <summary>
    /// How much of a kind of research points the technology costs.
    /// </summary>
    /// <param name="point">The id of a <see cref="ResearchPointPrototype"/>.</param>
    public int GetCost(string point)
    {
        if (point == ResearchPointPrototype.DefaultId)
            return Cost;

        return ExtraCosts.TryGetValue(point, out var amount) ? amount : 0;
    }

    /// <summary>
    /// Every kind of research points the technology has a price in: the default kind first, then the extra ones.
    /// </summary>
    public IEnumerable<(string Point, int Amount)> GetCosts()
    {
        yield return (ResearchPointPrototype.DefaultId, Cost);

        foreach (var (point, amount) in ExtraCosts)
        {
            string id = point;
            if (id == ResearchPointPrototype.DefaultId)
                continue;

            yield return (id, amount);
        }
    }

    /// <summary>
    /// A list of <see cref="TechnologyPrototype"/>s that need to be unlocked in order to unlock this technology.
    /// </summary>
    [DataField]
    public List<ProtoId<TechnologyPrototype>> TechnologyPrerequisites = new();

    /// <summary>
    /// The page of the research tree this technology is on.
    /// A technology is shown in the tree only if it has both a page and a <see cref="Position"/>.
    /// </summary>
    [DataField]
    public ProtoId<TechPagePrototype>? Page;

    /// <summary>
    /// Cell of this technology on the grid of its <see cref="Page"/>.
    /// (0, 0) is the top left corner, Y grows downwards.
    /// Technologies without a position are not shown in the tree.
    /// </summary>
    [DataField]
    public Vector2i? Position;

    /// <summary>
    /// A list of <see cref="LatheRecipePrototype"/>s that are unlocked by this technology
    /// </summary>
    [DataField]
    public List<ProtoId<LatheRecipePrototype>> RecipeUnlocks = new();

    /// <summary>
    /// A list of non-standard effects that are done when this technology is unlocked.
    /// </summary>
    [DataField]
    public IReadOnlyList<GenericUnlock> GenericUnlocks = new List<GenericUnlock>();
}

[DataDefinition]
public partial record struct GenericUnlock()
{
    /// <summary>
    /// What event is raised when this is unlocked?
    /// Used for doing non-standard logic.
    /// </summary>
    [DataField]
    public object? PurchaseEvent = null;

    /// <summary>
    /// A player facing tooltip for what the unlock does.
    /// Supports locale strings.
    /// </summary>
    [DataField]
    public string UnlockDescription = string.Empty;
}
