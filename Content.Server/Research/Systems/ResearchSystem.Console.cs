using System.Linq;
using Content.Server.Power.EntitySystems;
using Content.Server.Research.Components;
using Content.Shared.UserInterface;
using Content.Shared.Access.Components;
using Content.Shared.Emag.Systems;
using Content.Shared.IdentityManagement;
using Content.Shared.Research.Components;
using Content.Shared.Research.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Server.Research.Systems;

public sealed partial class ResearchSystem
{
    [Dependency] private EmagSystem _emag = default!;
    [Dependency] private IdentitySystem _identity = default!;

    private void InitializeConsole()
    {
        SubscribeLocalEvent<ResearchConsoleComponent, ConsoleUnlockTechnologyMessage>(OnConsoleUnlock);
        SubscribeLocalEvent<ResearchConsoleComponent, BeforeActivatableUIOpenEvent>(OnConsoleBeforeUiOpened);
        SubscribeLocalEvent<ResearchConsoleComponent, ResearchServerPointsChangedEvent>(OnPointsChanged);
        SubscribeLocalEvent<ResearchConsoleComponent, ResearchServerExtraPointsChangedEvent>(OnExtraPointsChanged);
        SubscribeLocalEvent<ResearchConsoleComponent, ResearchRegistrationChangedEvent>(OnConsoleRegistrationChanged);
        SubscribeLocalEvent<ResearchConsoleComponent, TechnologyDatabaseModifiedEvent>(OnConsoleDatabaseModified);
        SubscribeLocalEvent<ResearchConsoleComponent, TechnologyDatabaseSynchronizedEvent>(OnConsoleDatabaseSynchronized);
        SubscribeLocalEvent<ResearchConsoleComponent, GotEmaggedEvent>(OnEmagged);
    }

    private void OnConsoleUnlock(EntityUid uid, ResearchConsoleComponent component, ConsoleUnlockTechnologyMessage args)
    {
        var act = args.Actor;

        if (!this.IsPowered(uid, EntityManager))
        {
            Log.Info($"Research of {args.Id} refused: {ToPrettyString(uid)} is not powered.");
            return;
        }

        if (!ProtoMan.TryIndex<TechnologyPrototype>(args.Id, out var technologyPrototype))
            return;

        if (TryComp<AccessReaderComponent>(uid, out var access) && !_accessReader.IsAllowed(act, uid, access))
        {
            _popup.PopupEntity(Loc.GetString("research-console-no-access-popup"), act);
            Log.Info($"Research of {args.Id} refused: {ToPrettyString(act)} has no access to {ToPrettyString(uid)}.");
            return;
        }

        if (!UnlockTechnology(uid, args.Id, act))
        {
            Log.Info($"Research of {args.Id} refused at {ToPrettyString(uid)}: no server, requirements or points.");
            return;
        }

        if (!_emag.CheckFlag(uid, EmagType.Interaction))
        {

            var message = Loc.GetString(
                "research-console-unlock-technology-radio-broadcast",
                ("technology", Loc.GetString(technologyPrototype.Name)),
                ("amount", technologyPrototype.Cost),
                ("approver", _identity.GetIdentityShortInfo(act, uid) ?? string.Empty)
            );
            _radio.SendRadioMessage(uid, message, component.AnnouncementChannel, uid, escapeMarkup: false);
        }

        SyncClientWithServer(uid);
        UpdateConsoleInterface(uid, component);
    }

    private void OnConsoleBeforeUiOpened(EntityUid uid, ResearchConsoleComponent component, BeforeActivatableUIOpenEvent args)
    {
        SyncClientWithServer(uid);
    }

    private void UpdateConsoleInterface(EntityUid uid, ResearchConsoleComponent? component = null, ResearchClientComponent? clientComponent = null)
    {
        if (!Resolve(uid, ref component, ref clientComponent, false))
            return;

        var lockedPages = new List<ProtoId<TechPagePrototype>>();
        ResearchServerComponent? server = null;
        TechnologyDatabaseComponent? serverDatabase = null;
        if (TryGetClientServer(uid, out var serverUid, out var serverComponent, clientComponent) && clientComponent.ConnectedToServer)
        {
            server = serverComponent;

            // A copy, so that later changes of the server don't alter a state that was already set.
            if (TryComp<TechnologyDatabaseComponent>(serverUid, out serverDatabase))
                lockedPages.AddRange(serverDatabase.LockedPages);
        }

        // Counters in the top bar of the research tree window: one for every kind of points the server has not
        // locked, the default kind first. The name and the color come from the prototype of the kind.
        var counters = new List<ResearchConsoleCounter>();
        foreach (var point in GetPointPrototypes())
        {
            if (serverDatabase != null && IsPointTypeLocked(serverDatabase, point.ID))
                continue;

            var value = server != null ? GetPoints(server, point.ID) : 0;
            counters.Add(new ResearchConsoleCounter(point.ID, point.Name, value, point.Color));
        }

        _uiSystem.SetUiState(
            uid,
            ResearchConsoleUiKey.Key,
            new ResearchConsoleBoundInterfaceState(server?.Points ?? 0, counters, lockedPages));
    }

    /// <summary>
    /// The kinds of research points in the order the console shows them: the default one first,
    /// then by <see cref="ResearchPointPrototype.Order"/> and by id.
    /// </summary>
    private IEnumerable<ResearchPointPrototype> GetPointPrototypes()
    {
        return ProtoMan.EnumeratePrototypes<ResearchPointPrototype>()
            .OrderBy(point => point.ID != ResearchPointPrototype.DefaultId)
            .ThenBy(point => point.Order)
            .ThenBy(point => point.ID, StringComparer.Ordinal);
    }

    private void OnPointsChanged(EntityUid uid, ResearchConsoleComponent component, ref ResearchServerPointsChangedEvent args)
    {
        if (!_uiSystem.IsUiOpen(uid, ResearchConsoleUiKey.Key))
            return;
        UpdateConsoleInterface(uid, component);
    }

    private void OnExtraPointsChanged(EntityUid uid, ResearchConsoleComponent component, ref ResearchServerExtraPointsChangedEvent args)
    {
        if (!_uiSystem.IsUiOpen(uid, ResearchConsoleUiKey.Key))
            return;
        UpdateConsoleInterface(uid, component);
    }

    private void OnConsoleRegistrationChanged(EntityUid uid, ResearchConsoleComponent component, ref ResearchRegistrationChangedEvent args)
    {
        SyncClientWithServer(uid);
        UpdateConsoleInterface(uid, component);
    }

    private void OnConsoleDatabaseModified(EntityUid uid, ResearchConsoleComponent component, ref TechnologyDatabaseModifiedEvent args)
    {
        SyncClientWithServer(uid);
        UpdateConsoleInterface(uid, component);
    }

    private void OnConsoleDatabaseSynchronized(EntityUid uid, ResearchConsoleComponent component, ref TechnologyDatabaseSynchronizedEvent args)
    {
        UpdateConsoleInterface(uid, component);
    }

    private void OnEmagged(Entity<ResearchConsoleComponent> ent, ref GotEmaggedEvent args)
    {
        if (!_emag.CompareFlag(args.Type, EmagType.Interaction))
            return;

        if (_emag.CheckFlag(ent, EmagType.Interaction))
            return;

        args.Handled = true;
    }
}
