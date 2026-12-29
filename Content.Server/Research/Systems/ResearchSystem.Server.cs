using System.Linq;
using Content.Server.Power.EntitySystems;
using Content.Shared.Research.Components;
using Content.Shared.Research.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Server.Research.Systems;

public sealed partial class ResearchSystem
{
    private void InitializeServer()
    {
        SubscribeLocalEvent<ResearchServerComponent, ComponentStartup>(OnServerStartup);
        SubscribeLocalEvent<ResearchServerComponent, ComponentShutdown>(OnServerShutdown);
        SubscribeLocalEvent<ResearchServerComponent, TechnologyDatabaseModifiedEvent>(OnServerDatabaseModified);
    }

    private void OnServerStartup(EntityUid uid, ResearchServerComponent component, ComponentStartup args)
    {
        var unusedId = EntityQuery<ResearchServerComponent>(true)
            .Max(s => s.Id) + 1;
        component.Id = unusedId;
        Dirty(uid, component);
    }

    private void OnServerShutdown(EntityUid uid, ResearchServerComponent component, ref ComponentShutdown args)
    {
        foreach (var client in new List<EntityUid>(component.Clients))
        {
            UnregisterClient(client, uid, serverComponent: component, dirtyServer: false);
        }
    }

    private void OnServerDatabaseModified(EntityUid uid, ResearchServerComponent component, ref TechnologyDatabaseModifiedEvent args)
    {
        foreach (var client in component.Clients)
        {
            RaiseLocalEvent(client, ref args);
        }
    }

    private bool CanRun(EntityUid uid)
    {
        return this.IsPowered(uid, EntityManager);
    }

    private void UpdateServer(EntityUid uid, int time, ResearchServerComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return;

        if (!CanRun(uid))
            return;

        var perSecond = GetPointsPerSecondEvent(uid, component);
        ModifyServerPoints(uid, perSecond.Points * time, component);

        if (perSecond.ExtraPoints == null)
            return;

        foreach (var (point, amount) in perSecond.ExtraPoints)
        {
            ModifyServerPoints(uid, amount * time, point, component);
        }
    }

    /// <summary>
    /// Registers a client to the specified server.
    /// </summary>
    /// <param name="client">The client being registered</param>
    /// <param name="server">The server the client is being registered to</param>
    /// <param name="clientComponent"></param>
    /// <param name="serverComponent"></param>
    /// <param name="dirtyServer">Whether or not to dirty the server component after registration</param>
    public void RegisterClient(EntityUid client, EntityUid server, ResearchClientComponent? clientComponent = null,
        ResearchServerComponent? serverComponent = null,  bool dirtyServer = true)
    {
        if (!Resolve(client, ref clientComponent, false) || !Resolve(server, ref serverComponent, false))
            return;

        if (serverComponent.Clients.Contains(client))
            return;

        // A client belongs to one server. Without this, map init can leave an anchored client on two:
        // it would make points for both and stay in the old list for good.
        if (clientComponent.Server is { } previous && previous != server)
            UnregisterClient(client, previous, clientComponent);

        serverComponent.Clients.Add(client);
        clientComponent.Server = server;
        SyncClientWithServer(client, clientComponent: clientComponent);

        if (dirtyServer && !TerminatingOrDeleted(server))
            Dirty(server, serverComponent);

        var ev = new ResearchRegistrationChangedEvent(server);
        RaiseLocalEvent(client, ref ev);
    }

    /// <summary>
    /// Unregisterse a client from its server
    /// </summary>
    /// <param name="client"></param>
    /// <param name="clientComponent"></param>
    /// <param name="dirtyServer"></param>
    public void UnregisterClient(EntityUid client, ResearchClientComponent? clientComponent = null, bool dirtyServer = true)
    {
        if (!Resolve(client, ref clientComponent))
            return;

        if (clientComponent.Server is not { } server)
            return;

        UnregisterClient(client, server, clientComponent, dirtyServer: dirtyServer);
    }

    /// <summary>
    /// Unregisters a client from its server
    /// </summary>
    /// <param name="client"></param>
    /// <param name="server"></param>
    /// <param name="clientComponent"></param>
    /// <param name="serverComponent"></param>
    /// <param name="dirtyServer"></param>
    public void UnregisterClient(EntityUid client, EntityUid server, ResearchClientComponent? clientComponent = null,
        ResearchServerComponent? serverComponent = null, bool dirtyServer = true)
    {
        if (!Resolve(client, ref clientComponent, false) || !Resolve(server, ref serverComponent, false))
            return;

        serverComponent.Clients.Remove(client);
        clientComponent.Server = null;
        SyncClientWithServer(client, clientComponent: clientComponent);

        if (dirtyServer && !TerminatingOrDeleted(server))
        {
            Dirty(server, serverComponent);
        }

        var ev = new ResearchRegistrationChangedEvent(null);
        RaiseLocalEvent(client, ref ev);
    }

    /// <summary>
    /// Gets the amount of points generated by all the server's sources in a second.
    /// </summary>
    /// <param name="uid"></param>
    /// <param name="component"></param>
    /// <returns></returns>
    public int GetPointsPerSecond(EntityUid uid, ResearchServerComponent? component = null)
    {
        return GetPointsPerSecondEvent(uid, component).Points;
    }

    /// <summary>
    /// Gets the points generated by all the server's sources in a second, of every kind.
    /// <see cref="ResearchServerGetPointsPerSecondEvent.Points"/> is the default kind,
    /// <see cref="ResearchServerGetPointsPerSecondEvent.ExtraPoints"/> has the others.
    /// </summary>
    public ResearchServerGetPointsPerSecondEvent GetPointsPerSecondEvent(EntityUid uid, ResearchServerComponent? component = null)
    {
        var ev = new ResearchServerGetPointsPerSecondEvent(uid, 0);

        if (!Resolve(uid, ref component))
            return ev;

        if (!CanRun(uid))
            return ev;

        foreach (var client in component.Clients)
        {
            RaiseLocalEvent(client, ref ev);
        }
        return ev;
    }

    /// <summary>
    /// Adds a specified number of points to a server.
    /// </summary>
    /// <param name="uid">The server</param>
    /// <param name="points">The amount of points being added</param>
    /// <param name="component"></param>
    public void ModifyServerPoints(EntityUid uid, int points, ResearchServerComponent? component = null)
    {
        if (points == 0)
            return;

        if (!Resolve(uid, ref component))
            return;
        component.Points += points;
        var ev = new ResearchServerPointsChangedEvent(uid, component.Points, points);
        foreach (var client in component.Clients)
        {
            RaiseLocalEvent(client, ref ev);
        }
        Dirty(uid, component);
    }

    /// <summary>
    /// Gets the amount of a kind of points on a server.
    /// </summary>
    /// <param name="component">The server.</param>
    /// <param name="point">The id of a <see cref="ResearchPointPrototype"/>.</param>
    public int GetPoints(ResearchServerComponent component, string point)
    {
        if (point == ResearchPointPrototype.DefaultId)
            return component.Points;

        return component.ExtraPoints.TryGetValue(point, out var amount) ? amount : 0;
    }

    /// <summary>
    /// Adds a specified number of points of a kind to a server. The default kind is the same as
    /// <see cref="ModifyServerPoints(EntityUid, int, ResearchServerComponent?)"/>.
    /// </summary>
    /// <param name="uid">The server</param>
    /// <param name="points">The amount of points being added</param>
    /// <param name="point">The kind of points</param>
    /// <param name="component"></param>
    public void ModifyServerPoints(
        EntityUid uid,
        int points,
        ProtoId<ResearchPointPrototype> point,
        ResearchServerComponent? component = null)
    {
        string id = point;
        if (id == ResearchPointPrototype.DefaultId)
        {
            ModifyServerPoints(uid, points, component);
            return;
        }

        if (points == 0)
            return;

        if (!Resolve(uid, ref component))
            return;

        component.ExtraPoints.TryGetValue(point, out var current);
        var total = current + points;
        component.ExtraPoints[point] = total;

        var ev = new ResearchServerExtraPointsChangedEvent(uid, point, total, points);
        foreach (var client in component.Clients)
        {
            RaiseLocalEvent(client, ref ev);
        }
        Dirty(uid, component);
    }
}
