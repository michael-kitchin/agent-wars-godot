using System.Text.RegularExpressions;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Chrome.Forms;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot;

/// <summary>Opens the dialog that the <c>panel=</c> launch option names, so that a screenshot can show it.</summary>
/// <remarks>
/// <para>Purpose: A picture tool. It finds the screen the panel opens from, presses what a player would press, and says when the panel is open. It finds nodes by name in the scene tree, because the client keeps no handle to them.</para>
/// <para>When to use: <see cref="MapScreenshot"/> makes one when <see cref="MapScreenshot.Panel"/> is not none and asks it each frame.</para>
/// <para>Expected outcome: <see cref="CanTry"/> turns true once the screen is shown, and <see cref="TryOpen"/> returns true once the panel is open. A button is pressed once only, so a second call never closes the panel again.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "The dialog belongs to the scene tree, which frees it with the screen.")]
internal sealed class LaunchPanelOpener
{
    /// <summary>The frames in a row that a button must keep its place before it is pressed.</summary>
    private const int SettledFrames = 3;

    private static readonly Regex CommanderButton = new("^Commander[0-9]+$", RegexOptions.CultureInvariant);
    private readonly LaunchPanel _panel;
    private LoadSavedDialog? _seats;
    private bool _pressed;

    /// <summary>The button's rectangle on the last frame.</summary>
    private Rect2 _lastRect;

    /// <summary>The frames in a row that the button has kept its place.</summary>
    private int _stableFrames;

    /// <summary>Makes an opener for one panel.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which panel to open.</para>
    /// <para>When to use: Once, by the screenshot.</para>
    /// <para>Expected outcome: An opener that has pressed nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="panel">The panel.</param>
    public LaunchPanelOpener(LaunchPanel panel)
    {
        _panel = panel;
    }

    /// <summary>Tells whether the screen that the panel opens from is shown.</summary>
    /// <remarks>
    /// <para>Purpose: The panel can only be opened once its screen has been built.</para>
    /// <para>When to use: Each frame, until it is true.</para>
    /// <para>Expected outcome: For the Match tab, whether the match's Settings dialog exists, and the screenshot also waits until the match is drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tree">The scene tree.</param>
    public bool CanTry(SceneTree tree) => _panel switch
    {
        LaunchPanel.SettingsMatch => SettingsDialogOf(tree, inMatch: true) is not null,
        LaunchPanel.LobbyOptions => SetupForm(tree) is not null && NetworkOptionsButton(tree) is not null,
        _ => NewGameButton(tree, LobbyForces.OptionsButtonName) is not null,
    };

    /// <summary>Tries to open the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Opens what <see cref="LaunchPanels"/> names, once.</para>
    /// <para>When to use: Each frame after <see cref="CanTry"/> is true, until it returns true.</para>
    /// <para>Expected outcome: True once the panel is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tree">The scene tree.</param>
    public bool TryOpen(SceneTree tree)
    {
        switch (_panel)
        {
            case LaunchPanel.SettingsComputer:
            case LaunchPanel.SettingsAbout:
            case LaunchPanel.SettingsMatch:
                SettingsDialog? dialog = SettingsDialogOf(tree, _panel == LaunchPanel.SettingsMatch);
                if (dialog is null)
                {
                    return false;
                }

                dialog.OpenAt(_panel switch { LaunchPanel.SettingsAbout => SettingsDialog.SettingsPage.About, LaunchPanel.SettingsMatch => SettingsDialog.SettingsPage.Match, _ => SettingsDialog.SettingsPage.ThisComputer });
                return dialog.Visible;
            case LaunchPanel.GameOptions:
                return PressOnce(NewGameScreen(tree), NewGameButton(tree, LobbyForces.OptionsButtonName), GameOptionsPopover.NodeName);
            case LaunchPanel.Commander:
                return PressOnce(tree.Root, FirstCommanderButton(tree), "CommanderPopover");
            case LaunchPanel.LobbyOptions:
                return OpenLobbyOptions(tree);
            case LaunchPanel.LoadSeats:
                return OpenSeats(tree);
            default:
                return true;
        }
    }

    // The search starts at the screen that owns the popover, because the new-game screen and the network lobby each have a popover of one name.
    private bool PressOnce(Node? screen, Button? button, string popoverName)
    {
        if (screen?.FindChild(popoverName, true, false) is Control { Visible: true })
        {
            return true;
        }

        if (button is not null && !_pressed && HasSettled(button))
        {
            _pressed = true;
            button.EmitSignal(BaseButton.SignalName.Pressed);
        }

        return false;
    }

    // A popover places itself from its button's rectangle, which is not final on the first frames that the screen is shown.
    private bool HasSettled(Button button)
    {
        Rect2 rect = button.GetGlobalRect();
        _stableFrames = rect == _lastRect && rect.Size.X > 0f ? _stableFrames + 1 : 0;
        _lastRect = rect;
        return _stableFrames >= SettledFrames;
    }

    private bool OpenSeats(SceneTree tree)
    {
        if (_seats is null)
        {
            if (tree.Root.FindChild("InterfaceRoot", true, false) is not Control root)
            {
                return false;
            }

            _seats = new LoadSavedDialog();
            root.AddChild(_seats);
            _seats.ShowSolo(LaunchPanels.SampleSubtitle, LaunchPanels.SampleSeats, LaunchPanels.SampleWasHuman);
        }

        return _seats.Visible;
    }

    private static SettingsDialog? SettingsDialogOf(SceneTree tree, bool inMatch) =>
        tree.Root.FindChildren("Settings", string.Empty, true, false).OfType<SettingsDialog>().FirstOrDefault(dialog => (dialog.GetParent() is MatchChrome) == inMatch);

    private static Button? NewGameButton(SceneTree tree, string name) =>
        tree.Root.FindChild("Lobby", true, false) is Control { Visible: true } lobby && lobby.FindChild(name, true, false) is Button { Visible: true } button && button.IsVisibleInTree() ? button : null;

    private static Button? FirstCommanderButton(SceneTree tree) =>
        tree.Root.FindChild("Lobby", true, false) is Control { Visible: true } lobby
            ? lobby.FindChildren("Commander*", string.Empty, true, false).OfType<Button>().FirstOrDefault(button => CommanderButton.IsMatch(button.Name.ToString()) && button.IsVisibleInTree())
            : null;

    /// <summary>Scrolls the network lobby's setup column to its end and presses its options button.</summary>
    /// <remarks>
    /// <para>Purpose: The options button stands at the end of the column, which may or may not scroll.</para>
    /// <para>When to use: By <see cref="TryOpen"/>.</para>
    /// <para>Expected outcome: True once the lobby's Game Options popover shows. A narrow window folds the column into a panel, which is opened first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tree">The scene tree.</param>
    /// <returns>Whether the popover is open.</returns>
    private bool OpenLobbyOptions(SceneTree tree)
    {
        if (SetupForm(tree) is not { } form)
        {
            return false;
        }

        if (!form.IsVisibleInTree())
        {
            if (tree.Root.FindChild(NetworkLobbyFold.SetupButtonName, true, false) is Button { ButtonPressed: false } open && open.IsVisibleInTree())
            {
                open.ButtonPressed = true;
            }

            return false;
        }

        ScrollToEnd(form);
        return PressOnce(NetworkScreen(tree), NetworkOptionsButton(tree), GameOptionsPopover.NodeName);
    }

    // Nothing to scroll is not a failure: the whole column then shows.
    private static void ScrollToEnd(Control content)
    {
        ScrollContainer? scroll = null;
        for (Node? node = content.GetParent(); node is not null && scroll is null; node = node.GetParent())
        {
            scroll = node as ScrollContainer;
        }

        double most = scroll is null ? 0d : scroll.GetVScrollBar().MaxValue - scroll.GetVScrollBar().Page;
        if (most > 0d)
        {
            scroll!.ScrollVertical = (int)most;
        }
    }

    private static Control? NetworkScreen(SceneTree tree) =>
        tree.Root.FindChild(NetworkLobbyScreen.NodeName, true, false) is Control { Visible: true } screen ? screen : null;

    private static Button? NetworkOptionsButton(SceneTree tree) =>
        NetworkScreen(tree)?.FindChild(LobbyForces.OptionsButtonName, true, false) as Button;

    private static Control? NewGameScreen(SceneTree tree) => tree.Root.FindChild("Lobby", true, false) is Control { Visible: true } lobby ? lobby : null;

    private static FormColumns? SetupForm(SceneTree tree) =>
        tree.Root.FindChild("SetupCard", true, false) is Control { Visible: true } card
            ? card.FindChildren("*", string.Empty, true, false).OfType<FormColumns>().FirstOrDefault(form => form.GetChildCount() > 0)
            : null;
}
