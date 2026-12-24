using Content.Client.Silver.Research.UI;
using Content.Shared.Research.Components;
using Content.Shared.Research.Prototypes;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Shared.Prototypes;

namespace Content.Client.Research.UI;

[UsedImplicitly]
public sealed class ResearchConsoleBoundUserInterface : BoundUserInterface
{
    /// <summary>
    /// Which window the console opens: the technology tree, or the old window with cards.
    /// To go back to the old window, set this to false.
    /// </summary>
    private static readonly bool UseTreeWindow = true;

    [ViewVariables]
    private ResearchConsoleMenu? _consoleMenu;

    [ViewVariables]
    private ResearchTreeMenu? _treeMenu;

    public ResearchConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        var owner = Owner;

        if (UseTreeWindow)
        {
            _treeMenu = this.CreateWindow<ResearchTreeMenu>();
            _treeMenu.SetEntity(owner);

            // The same message the old window sends. The server checks it as before.
            _treeMenu.OnTechnologyUnlockRequested += id =>
            {
                SendMessage(new ConsoleUnlockTechnologyMessage(id));
            };

            _treeMenu.OnServerButtonPressed += () =>
            {
                SendMessage(new ConsoleServerSelectionMessage());
            };

            return;
        }

        _consoleMenu = this.CreateWindow<ResearchConsoleMenu>();
        _consoleMenu.SetEntity(owner);

        _consoleMenu.OnTechnologyCardPressed += id =>
        {
            SendMessage(new ConsoleUnlockTechnologyMessage(id));
        };

        _consoleMenu.OnServerButtonPressed += () =>
        {
            SendMessage(new ConsoleServerSelectionMessage());
        };
    }

    public override void OnProtoReload(PrototypesReloadedEventArgs args)
    {
        base.OnProtoReload(args);

        // The pages of the tree are built from the page prototypes and the technologies on them.
        if (args.WasModified<TechPagePrototype>() || args.WasModified<TechnologyPrototype>())
            _treeMenu?.BuildPages();

        if (!args.WasModified<TechnologyPrototype>())
            return;

        if (State is not ResearchConsoleBoundInterfaceState rState)
            return;

        _consoleMenu?.UpdatePanels(rState);
        _consoleMenu?.UpdateInformationPanel(rState);
        _treeMenu?.UpdatePanels(rState);
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is not ResearchConsoleBoundInterfaceState castState)
            return;
        _consoleMenu?.UpdatePanels(castState);
        _consoleMenu?.UpdateInformationPanel(castState);
        _treeMenu?.UpdatePanels(castState);
    }
}
