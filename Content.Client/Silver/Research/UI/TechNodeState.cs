namespace Content.Client.Silver.Research.UI;

/// <summary>
/// What a node of the technology tree is like. Each state has its own frame and mark, not only a color.
/// </summary>
public enum TechNodeState : byte
{
    /// <summary>
    /// Can't be researched now: a prerequisite, a tier or a locked page is in the way.
    /// </summary>
    Unavailable,

    /// <summary>
    /// Can be researched right now.
    /// </summary>
    Available,

    /// <summary>
    /// Could be researched, but the server has fewer points than the technology costs.
    /// </summary>
    NotEnoughPoints,

    Researched,
}
