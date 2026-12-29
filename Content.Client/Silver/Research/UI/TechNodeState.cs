namespace Content.Client.Silver.Research.UI;

/// <summary>
/// What a node of the technology tree is like. Each state has its own frame and mark, not only a color.
/// </summary>
public enum TechNodeState : byte
{
    Unavailable, // a prerequisite, a tier or a locked page is in the way
    Available,
    NotEnoughPoints, // could be researched, but the server has too few points
    Researched,
}
