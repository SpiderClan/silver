using System.Linq;
using Content.Shared.Interaction;
using Content.Server.Popups;
using Content.Shared.Research.Prototypes;
using Content.Server.Research.Systems;
using Content.Shared.Research.Components;

namespace Content.Server.Research.Disk
{
    public sealed partial class ResearchDiskSystem : EntitySystem
    {
        [Dependency] private PopupSystem _popupSystem = default!;
        [Dependency] private ResearchSystem _research = default!;
        public override void Initialize()
        {
            base.Initialize();
            SubscribeLocalEvent<ResearchDiskComponent, AfterInteractEvent>(OnAfterInteract);
            SubscribeLocalEvent<ResearchDiskComponent, MapInitEvent>(OnMapInit);
        }

        private void OnAfterInteract(EntityUid uid, ResearchDiskComponent component, AfterInteractEvent args)
        {
            // A disk queued for deletion is already spent: a second click in the same tick must not add its points again.
            if (args.Handled || !args.CanReach || EntityManager.IsQueuedForDeletion(uid))
                return;

            if (!TryComp<ResearchServerComponent>(args.Target, out var server))
                return;

            _research.ModifyServerPoints(args.Target.Value, component.Points, component.PointType, server);
            _popupSystem.PopupEntity(
                Loc.GetString("research-disk-inserted",
                    ("points", component.Points),
                    ("name", Loc.GetString(ProtoMan.Index(component.PointType).Name))),
                args.Target.Value,
                args.User);
            QueueDel(uid);
            args.Handled = true;
        }

        private void OnMapInit(EntityUid uid, ResearchDiskComponent component, MapInitEvent args)
        {
            if (!component.UnlockAllTech)
                return;

            component.Points = ProtoMan.EnumeratePrototypes<TechnologyPrototype>()
                .Sum(tech => tech.GetCost(component.PointType));
        }
    }
}
