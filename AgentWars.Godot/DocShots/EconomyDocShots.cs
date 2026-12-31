using System.Text.RegularExpressions;
using AgentWars.Core.Logging;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shots of the economy: the build popup, the Hire tab, the Credits readout and a fortified hex.</summary>
/// <remarks>
/// <para>Purpose: Opens the build popup of the seat's richest visible hex through its marker, as a click does, and edits the queue or the hire orders with the popup's own controls, so each edit goes to the host the way a player's does. A queue of Credits and a turn that passes with Ready give the seat the credits that a raise needs.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for these shots, in a match that was just started.</para>
/// <para>Expected outcome: <see cref="TryStage"/> returns true once every step has run and the state stands. A control that never shows leaves the shot unstaged, and the director names it, so no picture is drawn from nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class EconomyDocShots : IDocShotScene
{
    private const int SettleFrames = 90;
    private const int EditFrames = 40;
    private const int TurnFrames = 240;
    private const int BoxHalfWidth = 200;
    private const int BoxHalfHeight = 215;

    private readonly DocShot _shot;
    private readonly List<(Action Enter, Func<SceneTree, bool> Done)> _steps = [];
    private int _step = -1;
    private int _wait;
    private int _frames;
    private bool _marked;
    private Vector2? _anchor;
    private BuildPopup? _before;
    private Vector2 _lastMark;
    private int _still;

    /// <summary>Makes the staging for one shot.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which shot to stage.</para>
    /// <para>When to use: Once, by <see cref="DocShotScenes"/>.</para>
    /// <para>Expected outcome: A scene that has staged nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public EconomyDocShots(DocShot shot)
    {
        _shot = shot;
    }

    /// <inheritdoc />
    public int FrameLimit => 4000;

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => MapOf(tree) is { Board: not null };

    /// <inheritdoc />
    public bool TryStage(SceneTree tree)
    {
        if (_steps.Count == 0)
        {
            Plan(tree);
            _wait = SettleFrames;
        }

        // The director asks again on every frame until the picture is saved, so a finished shot keeps saying so.
        if (_step >= _steps.Count)
        {
            return true;
        }

        if (_wait > 0)
        {
            _wait--;
            return false;
        }

        if (_step >= 0 && !_steps[_step].Done(tree))
        {
            return false;
        }

        if (++_step >= _steps.Count)
        {
            return true;
        }

        _frames = 0;
        _steps[_step].Enter();
        _wait = EditFrames;
        return false;
    }

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree) => _shot switch
    {
        DocShot.CreditsTopbar => DocShotParts.RectOf(CreditsCell(tree)),
        DocShot.FortificationMap => HexBox(tree),
        _ => DocShotParts.RectOf(Popup(tree)),
    };

    private static MatchMap? MapOf(SceneTree tree) => tree.Root.FindChildren("Match", string.Empty, true, false).OfType<MatchMap>().FirstOrDefault();

    // A redrawn popup is named by the engine after the one that it replaces, so it is found by its type.
    private static BuildPopup? Popup(SceneTree tree) =>
        tree.Root.FindChildren("*", string.Empty, true, false).OfType<BuildPopup>().FirstOrDefault(popup => popup.IsVisibleInTree() && !popup.IsQueuedForDeletion());

    private static ReadyButton? TurnReady(SceneTree tree) =>
        tree.Root.FindChildren("Ready", string.Empty, true, false).OfType<ReadyButton>().Where(button => button.IsVisibleInTree() && !button.Disabled).OrderByDescending(button => button.Size.X).FirstOrDefault();

    private static HirePanel? HirePanelOf(SceneTree tree) => Popup(tree)?.FindChildren("*", string.Empty, true, false).OfType<HirePanel>().FirstOrDefault();

    // The readout cell of Credits is the panel around the label that names it.
    private static PanelContainer? CreditsCell(SceneTree tree)
    {
        Node? node = tree.Root.FindChildren("*", "Label", true, false).OfType<Label>().FirstOrDefault(label => label.Text == "CREDITS" && label.IsVisibleInTree());
        while (node is not null and not PanelContainer)
        {
            node = node.GetParent();
        }

        return node as PanelContainer;
    }

    // The box around the hex, kept inside the window when the hex lies near its edge.
    private Rect2I? HexBox(SceneTree tree)
    {
        if (_anchor is not { } at)
        {
            return null;
        }

        Vector2 window = tree.Root.GetVisibleRect().Size;
        int x = Math.Clamp((int)at.X - BoxHalfWidth, 0, (int)window.X - (BoxHalfWidth * 2));
        int y = Math.Clamp((int)at.Y - BoxHalfHeight, 0, (int)window.Y - (BoxHalfHeight * 2));
        return new Rect2I(x, y, BoxHalfWidth * 2, BoxHalfHeight * 2);
    }

    // The steps of each shot. A step enters once and is then polled until it is done.
    private void Plan(SceneTree tree)
    {
        void Step(Action enter, Func<SceneTree, bool> done) => _steps.Add((enter, done));
        // The camera glides to the close view first, and the markers stand still when it has arrived.
        Step(() => { }, MarkersStill);
        void OpenRichest() => Step(() => _marked = PressMarker(tree), _ => OpenDone(tree));
        void Close() => Step(() => PressEscape(tree), _ => Popup(tree) is null);
        void AddRow(int row) => Step(() => PressAdd(tree), _ => RowOf(tree, row) is not null);
        void ChooseItem(int row, string name) => Step(() => { _before = Popup(tree); Choose(tree, row, name); }, _ => Redrawn(tree) && RowOf(tree, row)?.GetChild<OptionButton>(0) is { } list && list.GetItemText(list.Selected) == name);
        void SetCount(int row, string count) => Step(() => { _before = Popup(tree); Count(tree, row, count); }, _ => Redrawn(tree) && RowOf(tree, row)?.FindChild("Count", true, false) is LineEdit { } field && field.Text == count);
        void SendTurn() => Step(() => PressReady(tree), _ => ++_frames > TurnFrames && TurnReady(tree) is not null);
        void RaiseCredits()
        {
            OpenRichest();
            AddRow(0);
            ChooseItem(0, "Credits");
            SetCount(0, "5");
            Close();
            SendTurn();
        }

        void Hire()
        {
            OpenRichest();
            Step(() => PressTab(tree), _ => HirePanelOf(tree) is not null);
            Step(() => PressHire(tree), _ => HirePanelOf(tree)?.FindChildren("*", "Label", true, false).OfType<Label>().Any(label => label.Text.StartsWith("Hire Queue", StringComparison.Ordinal)) == true);
        }

        switch (_shot)
        {
            case DocShot.UnitBuilding:
                OpenRichest();
                AddRow(0);
                AddRow(1);
                ChooseItem(0, "Missile");
                ChooseItem(1, "Credits");
                break;
            case DocShot.FortificationMap:
                OpenRichest();
                AddRow(0);
                ChooseItem(0, "Fortification");
                SetCount(0, "3");
                Close();
                SendTurn();
                SendTurn();
                break;
            case DocShot.HirePanel:
                RaiseCredits();
                Hire();
                break;
            default:
                RaiseCredits();
                Hire();
                Close();
                SendTurn();
                Step(() => { }, _ => CreditsCell(tree)?.FindChildren("*", "Label", true, false).OfType<Label>().Any(label => label.Text.Contains("/turn", StringComparison.Ordinal)) == true);
                break;
        }
    }

    // The pooled buttons of the marker layer are renamed by the engine, so they are found as the layer's children.
    private static IEnumerable<Button> VisibleMarkers(SceneTree tree) =>
        tree.Root.FindChildren("BuildMarkers", string.Empty, true, false).FirstOrDefault()?.GetChildren().OfType<Button>().Where(button => button.IsVisibleInTree()) ?? [];

    private bool MarkersStill(SceneTree tree)
    {
        Button[] markers = [.. VisibleMarkers(tree)];
        Button? richest = markers.OrderByDescending(button => Production(button.Text)).FirstOrDefault();
        Vector2 at = richest?.GetGlobalRect().GetCenter() ?? Vector2.Zero;
        _still = richest is not null && markers.Length >= 5 && at.DistanceTo(_lastMark) < 0.5f ? _still + 1 : 0;
        if (++_frames % 60 == 0)
        {
            GameLog.Info("Doc shot: {0} markers, the richest at {1} moved {2}", markers.Length, at, at.DistanceTo(_lastMark));
        }

        _lastMark = at;
        return _still > 60;
    }

    // A marker that was not on the screen yet is pressed when it shows, once.
    private bool OpenDone(SceneTree tree)
    {
        if (Popup(tree) is not null)
        {
            return true;
        }

        _marked = _marked || PressMarker(tree);
        return false;
    }

    private static void PressReady(SceneTree tree)
    {
        if (TurnReady(tree) is { } ready)
        {
            DocShotParts.Press(ready);
        }
    }

    private static void PressTab(SceneTree tree)
    {
        if (Popup(tree)?.FindChild("Hire", true, false) is Button tab)
        {
            DocShotParts.Press(tab);
        }
    }

    // Presses the visible marker of the hex with the most production, the first time, and the marker nearest to it afterwards.
    private bool PressMarker(SceneTree tree)
    {
        Button[] markers = [.. VisibleMarkers(tree)];
        Button? chosen = _anchor is { } known
            ? markers.OrderBy(button => (button.GetGlobalRect().GetCenter() - known).Length()).FirstOrDefault()
            : markers.OrderByDescending(button => Production(button.Text)).FirstOrDefault();
        if (chosen is null)
        {
            return false;
        }

        _anchor ??= chosen.GetGlobalRect().GetCenter() - new Vector2(0f, 30f);
        GameLog.Info("Doc shot: the marker {0} is pressed", chosen.Text);
        DocShotParts.Press(chosen);
        return true;
    }

    private static int Production(string text) => int.TryParse(DigitsRun().Match(text).Value, out int points) ? points : 0;

    [GeneratedRegex("\\d+")]
    private static partial Regex DigitsRun();

    private static void PressEscape(SceneTree tree)
    {
        var escape = new InputEventKey { Keycode = Key.Escape, Pressed = true };
        tree.Root.PushInput(escape);
        GC.KeepAlive(escape);
    }

    private static void PressAdd(SceneTree tree)
    {
        if (Popup(tree)?.FindChild("Add", true, false) is Button add)
        {
            DocShotParts.Press(add);
        }
    }

    private static Node? RowOf(SceneTree tree, int row) => Popup(tree)?.FindChild($"Row{row}", true, false);

    // The edit of a row redraws the popup as a new control, which tells that the host has answered.
    private bool Redrawn(SceneTree tree) => Popup(tree) is { } now && !ReferenceEquals(now, _before);

    // Picks the listed type of a row that has the wanted name, as a click on the list does.
    private static void Choose(SceneTree tree, int row, string name)
    {
        if (RowOf(tree, row)?.GetChild<OptionButton>(0) is not { } list)
        {
            return;
        }

        var names = Enumerable.Range(0, list.ItemCount).Select(index => list.GetItemText(index)).ToList();
        GameLog.Info("Doc shot: row {0} offers {1}", row, string.Join(", ", names));
        int index = names.FindIndex(text => text == name);
        if (index >= 0)
        {
            list.Select(index);
            list.EmitSignal(OptionButton.SignalName.ItemSelected, index);
        }
    }

    // Sends the count of a row as Enter does.
    private static void Count(SceneTree tree, int row, string count)
    {
        if (RowOf(tree, row)?.FindChild("Count", true, false) is LineEdit field)
        {
            field.Text = count;
            field.EmitSignal(LineEdit.SignalName.TextSubmitted, count);
        }
    }

    // Presses the Hire button of the raise row, which orders a mercenary of the type that is chosen.
    private static void PressHire(SceneTree tree)
    {
        Button? hire = HirePanelOf(tree)?.FindChild("Raise", true, false)?.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault(button => button.Text == "Hire");
        if (hire is not null)
        {
            DocShotParts.Press(hire);
        }
    }
}
