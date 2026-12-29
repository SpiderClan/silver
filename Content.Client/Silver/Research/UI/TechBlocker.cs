namespace Content.Client.Silver.Research.UI;

/// <summary>
/// Why a technology can't be researched right now. Only the info panel uses it, for its one line of reason.
/// The order is the order the checks are made in, the same as in <c>SharedResearchSystem.IsTechnologyAvailable</c>.
/// </summary>
public enum TechBlocker : byte
{
    /// <summary>
    /// Nothing is in the way.
    /// </summary>
    None,

    /// <summary>
    /// Hidden technologies are never available at a research console.
    /// </summary>
    Hidden,

    PageLocked,

    /// <summary>
    /// The research server doesn't support the discipline of the technology.
    /// </summary>
    DisciplineNotSupported,

    /// <summary>
    /// Not enough technologies of the discipline are researched yet. It is the tier check of the server,
    /// but the info panel does not name tiers.
    /// </summary>
    DisciplineProgress,

    MissingPrerequisites,

    NotEnoughPoints,

    /// <summary>
    /// The server check says no, but none of the checks above explains it.
    /// </summary>
    Other,
}
