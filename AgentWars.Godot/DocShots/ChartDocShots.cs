using AgentWars.Godot.Charts;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>The documentation shots of the charts dialog: the whole screen, a relationship card and the line charts.</summary>
/// <remarks>
/// <para>Purpose: Opens the charts dialog as the C key does and waits until it holds data. The stance and agreement strips have no shot, because scripted commanders record no stance and no agreement, and a strip with no cells would show nothing.</para>
/// <para>When to use: <see cref="DocShotScenes"/> makes one for these shots, in a loaded match of at least a few turns.</para>
/// <para>Expected outcome: <see cref="TryStage"/> returns true once the dialog shows what the shot needs. A dialog with no data leaves the shot unstaged, and the director then names it, so no picture is drawn from nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ChartDocShots : IDocShotScene
{
    private readonly DocShot _shot;
    private int _step;
    private int _settled;

    /// <summary>Makes the staging for one shot.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which shot to stage.</para>
    /// <para>When to use: Once, by <see cref="DocShotScenes"/>.</para>
    /// <para>Expected outcome: A scene that has staged nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public ChartDocShots(DocShot shot)
    {
        _shot = shot;
    }

    /// <inheritdoc />
    public int FrameLimit => 900;

    /// <inheritdoc />
    public bool CanTry(SceneTree tree) => tree.Root.FindChildren("ChartsHost", string.Empty, true, false).OfType<ChartsHost>().Any() && DocShotParts.Shown<Control>(tree, "Console") is not null;

    /// <inheritdoc />
    public bool TryStage(SceneTree tree)
    {
        ChartsHost host = tree.Root.FindChildren("ChartsHost", string.Empty, true, false).OfType<ChartsHost>().First();
        if (!host.IsOpen)
        {
            if (_step == 0)
            {
                _step = 1;
                host.Toggle();
            }

            return false;
        }

        if (DocShotParts.Shown<Control>(tree, "Empty") is not null || DocShotParts.Shown<Control>(tree, "Stacks") is not { } stacks || stacks.GetChildCount() == 0)
        {
            return false;
        }

        // The dialog draws its charts over a few frames, so the pointer moves only once they stand.
        if (++_settled < 10)
        {
            return false;
        }

        return _shot switch
        {
            DocShot.ChartsLineGraphs => ScrollToLines(tree),
            _ => true,
        };
    }

    /// <inheritdoc />
    public Rect2I? CropRect(SceneTree tree) => _shot switch
    {
        DocShot.ChartsRelationship => DocShotParts.RectOf(tree.Root.FindChildren("*", string.Empty, true, false).OfType<RelationshipStackView>().FirstOrDefault(card => card.IsVisibleInTree())),
        DocShot.ChartsLineGraphs => DocShotParts.RectOf(DocShotParts.Shown<Control>(tree, "Dialog")),
        _ => null,
    };

    // Scrolls the dialog down to the first line chart.
    private static bool ScrollToLines(SceneTree tree)
    {
        if (DocShotParts.Shown<ScrollContainer>(tree, "Scroll") is not { } scroll || DocShotParts.Shown<Control>(tree, "BuiltUnitsBlock") is not { } block)
        {
            return false;
        }

        scroll.ScrollVertical = (int)(block.GetGlobalRect().Position.Y - scroll.GetGlobalRect().Position.Y + scroll.ScrollVertical);
        return true;
    }
}
