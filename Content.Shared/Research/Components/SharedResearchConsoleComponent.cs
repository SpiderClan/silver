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
    /// <param name="Id">Identifies the counter.</param>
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

        public ResearchConsoleBoundInterfaceState(int points, List<ResearchConsoleCounter> counters)
        {
            Points = points;
            Counters = counters;
        }
    }
}
