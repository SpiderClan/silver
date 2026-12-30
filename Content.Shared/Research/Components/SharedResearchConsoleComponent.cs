using Content.Shared.Research.Prototypes;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared.Research.Components
{
    [NetSerializable, Serializable]
    public enum ResearchConsoleUiKey : byte
    {
        Key,
    }

    [Serializable, NetSerializable]
    public sealed class ConsoleUnlockTechnologyMessage : BoundUserInterfaceMessage
    {
        public string Id;

        public ConsoleUnlockTechnologyMessage(string id)
        {
            Id = id;
        }
    }

    [Serializable, NetSerializable]
    public sealed class ConsoleServerSelectionMessage : BoundUserInterfaceMessage
    {

    }

    /// <summary>
    /// A value shown in the top bar of the research tree window, for example a point balance.
    /// </summary>
    /// <param name="Id">Identifies the counter. For points it is the id of the <c>ResearchPointPrototype</c>.</param>
    /// <param name="Name">Localization key of the counter name.</param>
    /// <param name="Value">Current value.</param>
    /// <param name="Color">Color of the value.</param>
    [Serializable, NetSerializable]
    public readonly record struct ResearchConsoleCounter(string Id, LocId Name, int Value, Color Color);

    [Serializable, NetSerializable]
    public sealed class ResearchConsoleBoundInterfaceState : BoundUserInterfaceState
    {
        public int Points;

        /// <summary>
        /// Values shown in the top bar of the research tree window, in display order.
        /// </summary>
        public List<ResearchConsoleCounter> Counters;

        /// <summary>
        /// Pages of the research tree that the connected research server has locked.
        /// </summary>
        public List<ProtoId<TechPagePrototype>> LockedPages;

        public ResearchConsoleBoundInterfaceState(
            int points,
            List<ResearchConsoleCounter> counters,
            List<ProtoId<TechPagePrototype>> lockedPages)
        {
            Points = points;
            Counters = counters;
            LockedPages = lockedPages;
        }
    }
}
