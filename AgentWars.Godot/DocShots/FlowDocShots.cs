using AgentWars.Core.Logging;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shots that follow a flow of several steps: an observed match to its end, and the question of Load game.</summary>
/// <remarks>
/// <para>Purpose: <c>first-end-game</c> ticks Observe only, picks Most city hexes at a limit of 20 in Game Options, presses Start game, lets the turns pass by themselves, and waits for the result on the new-game screen. <c>load-confirm</c> opens the game menu of a loaded match and chooses Load game…, which asks before it replaces a live match.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for these shots.</para>
/// <para>Expected outcome: <see cref="TryStage"/> takes one step each frame and returns true once the last state stands. A step that was taken is never taken twice.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class FlowDocShots : IDocShotScene
{
    private const int TurnLimit = 20;
    private readonly DocShot _shot;
    private readonly LaunchPanelOpener _options = new(LaunchPanel.GameOptions);
    private readonly RegionPick _region = new();
    private bool _regionSet;
    private bool _observeSet;
    private bool _ruleSet;
    private bool _limitSet;
    private bool _started;
    private bool _pressed;

    /// <summary>Makes the staging for one shot.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which shot to stage.</para>
    /// <para>When to use: Once, by <see cref="DocShotScenes"/>.</para>
    /// <para>Expected outcome: A scene that has staged nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public FlowDocShots(DocShot shot)
    {
        _shot = shot;
    }

    /// <inheritdoc />
    public int FrameLimit => _shot == DocShot.FirstEndGame ? 60 * 60 * 20 : 1800;

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => _shot == DocShot.LoadConfirm
        ? DocShotParts.Shown<Button>(tree, "GameMenuButton") is not null
        : _started || DocShotParts.ButtonWithText(tree, "Lobby", "Start game") is not null;

    /// <inheritdoc />
    public bool TryStage(SceneTree tree) => _shot == DocShot.LoadConfirm ? AskLoadQuestion(tree) : PlayToTheEnd(tree);

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree) => _shot switch
    {
        DocShot.FirstEndGame => DocShotParts.RectOf(DocShotParts.Shown<Control>(tree, "Result")),
        _ => DocShotParts.RectOf(Question(tree)?.FindChildren("*", "PanelContainer", true, false).OfType<PanelContainer>().FirstOrDefault()),
    };

    private bool AskLoadQuestion(SceneTree tree)
    {
        if (Question(tree) is not null)
        {
            return true;
        }

        if (DocShotParts.Shown<Control>(tree, "GameMenu") is null)
        {
            if (!_pressed)
            {
                _pressed = true;
                DocShotParts.Press(DocShotParts.Shown<Button>(tree, "GameMenuButton")!);
            }

            return false;
        }

        Button? load = DocShotParts.Shown<Control>(tree, "GameMenu")!.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault(button => button.Text.StartsWith("Load game", StringComparison.Ordinal) && !button.Disabled);
        if (load is not null && _pressed)
        {
            _pressed = false;
            DocShotParts.Press(load);
        }

        return false;
    }

    private static Control? Question(SceneTree tree) =>
        tree.Root.FindChildren("ConfirmDialog", string.Empty, true, false).OfType<Control>().FirstOrDefault(dialog => dialog.IsVisibleInTree());

    private bool PlayToTheEnd(SceneTree tree)
    {
        if (_started)
        {
            // A start without models asks whether scripted commanders may play, and a player answers it.
            if (Question(tree)?.FindChild("Confirm", true, false) is Button confirm)
            {
                DocShotParts.Press(confirm);
            }

            // The turns pass by themselves once the box is ticked, and the new-game screen shows its result when the match ends.
            if (tree.Root.FindChildren("AutoAdvance", string.Empty, true, false).OfType<CheckBox>().FirstOrDefault() is { ButtonPressed: false } auto)
            {
                auto.ButtonPressed = true;
            }

            return DocShotParts.Shown<Control>(tree, "Result") is not null;
        }

        if (!_regionSet)
        {
            _regionSet = _region.Step(tree);
            return false;
        }

        if (!_observeSet)
        {
            CheckBox? observe = DocShotParts.Shown<Control>(tree, "Lobby")?.FindChildren("*", "CheckBox", true, false).OfType<CheckBox>().FirstOrDefault(box => box.Text.StartsWith("Observe only", StringComparison.Ordinal));
            if (observe is null)
            {
                return false;
            }

            _observeSet = true;
            observe.ButtonPressed = true;
            GameLog.Info("Doc shot: Observe only is ticked");
            return false;
        }

        if (!_options.TryOpen(tree))
        {
            return false;
        }

        if (!_ruleSet)
        {
            _ruleSet = PickItem(tree, "Rule", (button, item) => button.GetItemText(item).StartsWith("Most", StringComparison.Ordinal));
            return false;
        }

        if (!_limitSet)
        {
            _limitSet = PickItem(tree, "TurnLimit", (button, item) => button.GetItemId(item) == TurnLimit);
            return false;
        }

        Button? start = DocShotParts.ButtonWithText(tree, "Lobby", "Start game");
        if (start is null)
        {
            return false;
        }

        _started = true;
        GameLog.Info("Doc shot: the match is started");
        DocShotParts.Press(start);
        return false;
    }

    // Picks a list item as a player's choice would, and tells whether the list shows it afterwards.
    private static bool PickItem(SceneTree tree, string listName, Func<OptionButton, int, bool> wanted)
    {
        if (DocShotParts.Shown<OptionButton>(tree, listName) is not { } list)
        {
            return false;
        }

        int index = Enumerable.Range(0, list.ItemCount).FirstOrDefault(item => wanted(list, item), -1);
        if (index < 0)
        {
            return false;
        }

        if (list.Selected != index)
        {
            list.Select(index);
            list.EmitSignal(OptionButton.SignalName.ItemSelected, index);
        }

        return true;
    }
}
