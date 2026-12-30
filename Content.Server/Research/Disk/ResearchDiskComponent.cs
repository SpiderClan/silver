using Content.Shared.Research.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Server.Research.Disk
{
    [RegisterComponent]
    public sealed partial class ResearchDiskComponent : Component
    {
        [DataField("points"), ViewVariables(VVAccess.ReadWrite)]
        public int Points = 1000;

        /// <summary>
        /// The kind of research points the disk holds. The default kind is the plain research points.
        /// </summary>
        [DataField, ViewVariables(VVAccess.ReadWrite)]
        public ProtoId<ResearchPointPrototype> PointType = ResearchPointPrototype.DefaultId;

        /// <summary>
        /// If true, the value of this disk will be set to the sum
        /// of what all the technologies in the game cost in <see cref="PointType"/>.
        /// </summary>
        /// <remarks>
        /// This is for debug purposes only.
        /// </remarks>
        [DataField("unlockAllTech")]
        public bool UnlockAllTech = false;
    }
}
