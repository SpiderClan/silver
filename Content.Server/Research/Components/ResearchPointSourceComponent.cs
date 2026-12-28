using Content.Shared.Research.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Server.Research.Components;

[RegisterComponent]
public sealed partial class ResearchPointSourceComponent : Component
{
    [DataField("pointspersecond"), ViewVariables(VVAccess.ReadWrite)]
    public int PointsPerSecond;

    /// <summary>
    /// The kind of research points the source makes. The default kind is the plain research points.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public ProtoId<ResearchPointPrototype> PointType = ResearchPointPrototype.DefaultId;

    [DataField("active"), ViewVariables(VVAccess.ReadWrite)]
    public bool Active;
}
