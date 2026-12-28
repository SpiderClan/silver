using Content.Shared.Research.Prototypes;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared.Research.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ResearchServerComponent : Component
{
    /// <summary>
    /// The name of the server
    /// </summary>
    [AutoNetworkedField]
    [DataField("serverName"), ViewVariables(VVAccess.ReadWrite)]
    public string ServerName = "RDSERVER";

    /// <summary>
    /// The amount of points on the server.
    /// </summary>
    [AutoNetworkedField]
    [DataField("points"), ViewVariables(VVAccess.ReadWrite)]
    public int Points;

    /// <summary>
    /// The amount of points of every kind other than the default one, which is <see cref="Points"/>.
    /// A kind that is not listed has none.
    /// </summary>
    [AutoNetworkedField]
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public Dictionary<ProtoId<ResearchPointPrototype>, int> ExtraPoints = new();

    /// <summary>
    /// A unique numeric id representing the server
    /// </summary>
    [AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public int Id;

    /// <summary>
    /// Entities connected to the server
    /// </summary>
    /// <remarks>
    /// This is not safe to read clientside
    /// </remarks>
    [ViewVariables(VVAccess.ReadOnly)]
    public List<EntityUid> Clients = new();

    [DataField("nextUpdateTime", customTypeSerializer: typeof(TimeOffsetSerializer))]
    public TimeSpan NextUpdateTime = TimeSpan.Zero;

    [DataField("researchConsoleUpdateTime"), ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan ResearchConsoleUpdateTime = TimeSpan.FromSeconds(1);
}

/// <summary>
/// Event raised on a server's clients when the point value of the server is changed.
/// </summary>
/// <param name="Server"></param>
/// <param name="Total"></param>
/// <param name="Delta"></param>
[ByRefEvent]
public readonly record struct ResearchServerPointsChangedEvent(EntityUid Server, int Total, int Delta);

/// <summary>
/// Event raised on a server's clients when the amount of a kind of points other than the default one is changed.
/// The default kind has <see cref="ResearchServerPointsChangedEvent"/>.
/// </summary>
/// <param name="Server"></param>
/// <param name="Point">The kind of points.</param>
/// <param name="Total">The amount of that kind on the server now.</param>
/// <param name="Delta"></param>
[ByRefEvent]
public readonly record struct ResearchServerExtraPointsChangedEvent(
    EntityUid Server,
    ProtoId<ResearchPointPrototype> Point,
    int Total,
    int Delta);

/// <summary>
/// Event raised every second to calculate the amount of points added to the server.
/// </summary>
/// <param name="Server"></param>
/// <param name="Points">The points per second of the default kind. Sources add their share with <see cref="Add"/>.</param>
[ByRefEvent]
public record struct ResearchServerGetPointsPerSecondEvent(EntityUid Server, int Points)
{
    /// <summary>
    /// The points per second of the kinds other than the default one. Null until a source adds some.
    /// </summary>
    public Dictionary<ProtoId<ResearchPointPrototype>, int>? ExtraPoints;

    /// <summary>
    /// Adds points per second of a kind. A source calls this with the kind of points it makes.
    /// </summary>
    /// <param name="point">The id of a <see cref="ResearchPointPrototype"/>.</param>
    /// <param name="amount">The points per second.</param>
    public void Add(string point, int amount)
    {
        if (amount == 0)
            return;

        if (point == ResearchPointPrototype.DefaultId)
        {
            Points += amount;
            return;
        }

        ExtraPoints ??= new Dictionary<ProtoId<ResearchPointPrototype>, int>();
        ExtraPoints.TryGetValue(point, out var current);
        ExtraPoints[point] = current + amount;
    }
}

