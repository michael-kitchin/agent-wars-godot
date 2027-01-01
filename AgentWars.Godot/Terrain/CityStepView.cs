using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>The merged city of a strategic map's scene: which merge step shows, and the layers that follow it.</summary>
/// <remarks>
/// <para>Purpose: As the view pulls back, neighboring blocks and heaps are drawn as one. The groups of every step are built with each board, and the camera only chooses which of them show, so that a change of step never stops the picture.</para>
/// <para>When to use: Made by <see cref="MapScene"/> for a scene with a merged city, which is a match or a recording and never a battle. Call <see cref="ShowBlocks"/> with each board and <see cref="Follow"/> each frame.</para>
/// <para>Expected outcome: The step of <see cref="CityMergeScale"/> for the view, with its blocks, rubble and street lines.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="merged">The merged blocks and heaps of the map.</param>
/// <param name="hints">The layer that draws the blocks and rubble.</param>
/// <param name="streets">The streets, or null for a map with none.</param>
internal sealed class CityStepView(MergedCities merged, HintLayer hints, StreetLayer? streets)
{
    /// <summary>The step that shows, or null before the first frame that has a board.</summary>
    private int? _step;

    /// <summary>Whether a board has been shown, before which the camera may still be moving to its opening view.</summary>
    private bool _boardShown;

    /// <summary>The line strength that the streets hold.</summary>
    private double _lines = 1.0;

    /// <summary>Gives the hint layer the merged blocks of the hexes that changed.</summary>
    /// <param name="hexes">The hexes whose blocks changed.</param>
    /// <param name="changes">The bookkeeping that found them, which says what each hex has lost.</param>
    public void ShowBlocks(IEnumerable<HexCell> hexes, UrbanBlockChanges changes)
    {
        ImmutableArray<HexCell> changed = [.. hexes];
        foreach (int step in CityMergeScale.Steps.Skip(1))
        {
            hints.ShowBlocks(changed.ToDictionary(hex => hex, hex => changes.LostIn(hex) is { } lost ? merged.Blocks(step, hex, lost) : UrbanBlocks.None), step: step);
        }

        _boardShown = true;
    }

    /// <summary>Shows the step that belongs to the view.</summary>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="viewportHeight">The height of the view in pixels.</param>
    public void Follow(CameraPose pose, double viewportHeight)
    {
        if (!_boardShown)
        {
            return;
        }

        double pixels = CityMergeScale.SquarePixels(merged.SquareSize, pose.Distance, viewportHeight);
        int step = CityMergeScale.StepFor(pixels, pose.Distance, _step);
        if (step != _step)
        {
            _step = step;
            hints.ShowStep(step);
        }

        // The lines show with the single blocks only, also while the hold keeps merged blocks a little past their boundary.
        double lines = step == 1 ? CityMergeScale.LineStrength(pixels, pose.Distance) : 0.0;
        if (lines != _lines)
        {
            _lines = lines;
            streets?.SetLineStrength(lines);
        }
    }
}
