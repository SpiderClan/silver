using Robust.Shared.Prototypes;

namespace Content.Shared.Research.Prototypes;

/// <summary>
/// A page of the research tree: a separate tree with its own button at the top of the research console.
/// A <see cref="TechnologyPrototype"/> chooses its page with <see cref="TechnologyPrototype.Page"/>.
/// Pages do not depend on disciplines: one page can hold technologies of any discipline.
/// </summary>
[Prototype]
public sealed partial class TechPagePrototype : IPrototype
{
    /// <inheritdoc/>
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Player-facing name, shown on the button of the page.
    /// Supports locale strings.
    /// </summary>
    [DataField(required: true)]
    public LocId Name = string.Empty;

    /// <summary>
    /// The buttons of the pages are sorted by this value, then by ID. Lower goes first.
    /// </summary>
    [DataField]
    public int Order;
}
