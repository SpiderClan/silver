using Content.Server.Power.EntitySystems;
using Content.Server.Research.Systems;
using Content.Server.Research.TechnologyDisk.Components;
using Content.Shared.UserInterface;
using Content.Shared.Research;
using Content.Shared.Research.Components;
using Content.Shared.Research.Prototypes;
using Content.Shared.Verbs;
using Robust.Server.Audio;
using Robust.Server.GameObjects;
using Robust.Shared.Timing;

namespace Content.Server.Research.TechnologyDisk.Systems;

public sealed partial class DiskConsoleSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private ResearchSystem _research = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;

    /// <inheritdoc/>
    public override void Initialize()
    {
        SubscribeLocalEvent<DiskConsoleComponent, DiskConsolePrintDiskMessage>(OnPrintDisk);
        SubscribeLocalEvent<DiskConsoleComponent, ResearchServerPointsChangedEvent>(OnPointsChanged);
        SubscribeLocalEvent<DiskConsoleComponent, ResearchServerExtraPointsChangedEvent>(OnExtraPointsChanged);
        SubscribeLocalEvent<DiskConsoleComponent, ResearchRegistrationChangedEvent>(OnRegistrationChanged);
        SubscribeLocalEvent<DiskConsoleComponent, BeforeActivatableUIOpenEvent>(OnBeforeUiOpen);
        SubscribeLocalEvent<DiskConsoleComponent, GetVerbsEvent<AlternativeVerb>>(GetAlternativeVerb);

        SubscribeLocalEvent<DiskConsolePrintingComponent, ComponentShutdown>(OnShutdown);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<DiskConsolePrintingComponent, DiskConsoleComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var printing, out var console, out var xform))
        {
            if (printing.FinishTime > _timing.CurTime)
                continue;

            RemComp(uid, printing);
            Spawn(console.DiskPrototype, xform.Coordinates);
        }
    }

    private void GetAlternativeVerb(EntityUid uid, DiskConsoleComponent component, GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanInteract || !args.CanComplexInteract)
            return;

        AlternativeVerb verb = new()
        {
            Act = () =>
            {
                DoPrintDisk(uid, component);
            },
            Text = Loc.GetString("tech-disk-verb-print-disk"),
        };
        args.Verbs.Add(verb);
    }

    private void OnPrintDisk(EntityUid uid, DiskConsoleComponent component, DiskConsolePrintDiskMessage args)
    {
        DoPrintDisk(uid, component);
    }

    private void DoPrintDisk(EntityUid uid, DiskConsoleComponent component)
    {
        // The power check is for the verb, which does not go through the window.
        if (HasComp<DiskConsolePrintingComponent>(uid) || !this.IsPowered(uid, EntityManager))
            return;

        if (!_research.TryGetClientServer(uid, out var server, out var serverComp))
            return;

        if (_research.GetPoints(serverComp, component.PointType) < component.PricePerDisk)
            return;

        _research.ModifyServerPoints(server.Value, -component.PricePerDisk, component.PointType, serverComp);
        _audio.PlayPvs(component.PrintSound, uid);

        var printing = EnsureComp<DiskConsolePrintingComponent>(uid);
        printing.FinishTime = _timing.CurTime + component.PrintDuration;
        UpdateUserInterface(uid, component);
    }

    private void OnPointsChanged(EntityUid uid, DiskConsoleComponent component, ref ResearchServerPointsChangedEvent args)
    {
        if (component.PointType == ResearchPointPrototype.DefaultId)
            UpdateIfOpen(uid, component);
    }

    private void OnRegistrationChanged(EntityUid uid, DiskConsoleComponent component, ref ResearchRegistrationChangedEvent args)
    {
        UpdateIfOpen(uid, component);
    }

    private void OnBeforeUiOpen(EntityUid uid, DiskConsoleComponent component, BeforeActivatableUIOpenEvent args)
    {
        UpdateUserInterface(uid, component);
    }

    private void OnExtraPointsChanged(EntityUid uid, DiskConsoleComponent component, ref ResearchServerExtraPointsChangedEvent args)
    {
        if (args.Point == component.PointType)
            UpdateIfOpen(uid, component);
    }

    // For changes that happen on their own: a closed window gets a fresh state when it is opened.
    private void UpdateIfOpen(EntityUid uid, DiskConsoleComponent? component = null)
    {
        if (_ui.IsUiOpen(uid, DiskConsoleUiKey.Key))
            UpdateUserInterface(uid, component);
    }

    public void UpdateUserInterface(EntityUid uid, DiskConsoleComponent? component = null)
    {
        if (!Resolve(uid, ref component, false))
            return;

        var totalPoints = 0;
        if (_research.TryGetClientServer(uid, out _, out var server))
        {
            totalPoints = _research.GetPoints(server, component.PointType);
        }

        var canPrint = !(TryComp<DiskConsolePrintingComponent>(uid, out var printing) && printing.FinishTime > _timing.CurTime) &&
                       totalPoints >= component.PricePerDisk;

        var pointName = ProtoMan.Index(component.PointType).Name;
        var state = new DiskConsoleBoundUserInterfaceState(totalPoints, component.PricePerDisk, canPrint, pointName);
        _ui.SetUiState(uid, DiskConsoleUiKey.Key, state);
    }

    private void OnShutdown(EntityUid uid, DiskConsolePrintingComponent component, ref ComponentShutdown args)
    {
        UpdateIfOpen(uid);
    }
}
