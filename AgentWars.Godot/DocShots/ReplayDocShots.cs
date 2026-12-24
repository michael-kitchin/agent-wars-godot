using AgentWars.Godot.Play;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shots of the playback panel of a running match, and of an opened recording.</summary>
/// <remarks>
/// <para>Purpose: Opens Playback as the P key does, steps back to an earlier turn, and expands the panel, so the pictures show the panel as a player meets it. A recording opens on its own and needs nothing staged.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for these shots.</para>
/// <para>Expected outcome: <see cref="TryStage"/> returns true once the panel stands in the state the shot names. Each press happens once, with the frames in between that the playback needs.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ReplayDocShots : IDocShotScene
{
    private const int FramesBetweenPresses = 40;

    private readonly DocShot _shot;
    private int _step;
    private int _wait;

    /// <summary>Makes the staging for one shot.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which shot to stage.</para>
    /// <para>When to use: Once, by <see cref="DocShotScenes"/>.</para>
    /// <para>Expected outcome: A scene that has staged nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public ReplayDocShots(DocShot shot)
    {
        _shot = shot;
    }

    /// <inheritdoc />
    public int FrameLimit => 1800;

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => _shot == DocShot.RecordingReplay
        ? DocShotParts.Shown<Control>(tree, "ReplayPanel") is not null
        : tree.Root.FindChildren("LiveReplay", string.Empty, true, false).OfType<LiveReplay>().Any() && DocShotParts.Shown<Control>(tree, "Console") is not null;

    /// <inheritdoc />
    public bool TryStage(SceneTree tree)
    {
        if (_shot == DocShot.RecordingReplay)
        {
            return true;
        }

        if (_step == 0)
        {
            _step = 1;
            tree.Root.FindChildren("LiveReplay", string.Empty, true, false).OfType<LiveReplay>().First().Toggle();
            return false;
        }

        if (DocShotParts.Shown<Control>(tree, "ReplayPanel") is not { } panel || _wait++ < FramesBetweenPresses)
        {
            return false;
        }

        _wait = 0;
        switch (_shot)
        {
            case DocShot.PlaybackExpanded:
                return PressOnce(tree, "ReplayExpand", 1) && _step >= 2;
            case DocShot.PlaybackWholeScreen:
                return PressOnce(tree, "ReplayStepBack", 1) && _step >= 2;
            default:
                _ = panel;
                return true;
        }
    }

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree) => _shot switch
    {
        DocShot.PlaybackExpanded or DocShot.PlaybackLastTurn => DocShotParts.RectOf(DocShotParts.Shown<Control>(tree, "ReplayPanel")),
        _ => null,
    };

    private bool PressOnce(SceneTree tree, string name, int expected)
    {
        if (_step == expected && DocShotParts.Shown<Button>(tree, name) is { } button)
        {
            _step = expected + 1;
            DocShotParts.Press(button);
        }

        return _step > expected;
    }
}
