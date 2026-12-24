using Robust.Shared.Prototypes;

namespace Content.Shared.Research.Prototypes;

/// <summary>
/// A kind of research points. A research server keeps an amount of every kind, a technology costs some of them,
/// and the research console shows every kind that its server has not locked, each with its own name and color.
/// The kind with <see cref="DefaultId"/> is the plain research points: the amount is kept in
/// <c>ResearchServerComponent.Points</c> and the price is <see cref="TechnologyPrototype.Cost"/>.
/// Every other kind is kept in <c>ResearchServerComponent.ExtraPoints</c> and priced in
/// <see cref="TechnologyPrototype.ExtraCosts"/>.
/// A server locks a kind with <c>TechnologyDatabaseComponent.LockedPointTypes</c>, the same way it locks pages.
/// </summary>
[Prototype]
public sealed partial class ResearchPointPrototype : IPrototype
{
    /// <summary>
    /// The id of the plain research points. A prototype with this id has to exist.
    /// </summary>
    public const string DefaultId = "ResearchPoints";

    /// <inheritdoc/>
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Player-facing name, shown next to the amount and in the cost of a technology.
    /// Supports locale strings.
    /// </summary>
    [DataField(required: true)]
    public LocId Name = string.Empty;

    /// <summary>
    /// The color of the amounts of this kind, in the top bar and in the cost of a technology.
    /// </summary>
    [DataField]
    public Color Color = Color.White;

    /// <summary>
    /// The kinds are shown in this order, after the default one. Lower goes first, then by ID.
    /// </summary>
    [DataField]
    public int Order;
}
