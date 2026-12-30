using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared.Research;

[Serializable, NetSerializable]
public enum DiskConsoleUiKey : byte
{
    Key
}

[Serializable, NetSerializable]
public sealed class DiskConsoleBoundUserInterfaceState : BoundUserInterfaceState
{
    public bool CanPrint;
    public int PointCost;
    public int ServerPoints;

    /// <summary>
    /// Localization key of the name of the kind of research points the disks are paid with.
    /// </summary>
    public LocId PointName;

    public DiskConsoleBoundUserInterfaceState(int serverPoints, int pointCost, bool canPrint, LocId pointName)
    {
        PointName = pointName;
        CanPrint = canPrint;
        PointCost = pointCost;
        ServerPoints = serverPoints;
    }
}

[Serializable, NetSerializable]
public sealed class DiskConsolePrintDiskMessage : BoundUserInterfaceMessage
{

}
