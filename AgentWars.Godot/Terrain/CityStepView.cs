using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The merged city of a strategic map's scene: which merge step shows, and the layers that follow it.</summary>
/// <remarks>
/// <para>Purpose: As the view pulls back, neighboring blocks and heaps are drawn as one. The groups of every step are built with each board, and the camera only chooses which of them show, so that a change of step never stops the picture.</para>
/// <para>When to use: Made by <see cref="MapScene"/> for a scene with a merged city, which is a match or a recording and never a battle. Call <see cref="ShowBlocks"/> with each board and <see cref="Follow"/> each frame.</para>
/// <para>Expected outcome: The step of <see cref="CityMergeScale"/> for the view, with its blocks, rubble and street lines. A change of step blends over a moment (<see cref="CityMergeBlend"/>): models rise and sink, or, with reduced motion, fade in place.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="merged">The merged blocks and heaps of the map.</param>
/// <param name="hints">The layer that draws the blocks and rubble.</param>
/// <param name="scene">The scene, whose streets, lights and smoke follow the step.</param>
internal sealed class CityStepView(MergedCities merged, HintLayer hints, (StreetLayer? Streets, CityLightLayer? Lights, SmokeLayer? Smoke) scene)
{
    /// <summary>The change from one step to the next.</summary>
    private readonly CityMergeBlend _blend = new();

    /// <summary>The step that the view asks for, or null before the first frame that has a board.</summary>
    private int? _wanted;

    /// <summary>When the last frame was followed, or 0 before the first.</summary>
    private ulong _ticks;

    /// <summary>The reduced motion setting that the materials hold, or null before the first frame.</summary>
    private bool? _reduced;

    /// <summary>Whether a board has been shown, before which the camera may still be moving to its opening view.</summary>
    private bool _boardShown;

    /// <summary>The line strength that the streets hold.</summary>
    private double _lines = 1.0;

    /// <summary>Gives the hint layer the merged blocks of the hexes that changed.</summary>
    /// <remarks>
    /// <para>Purpose: Every step's blocks and heaps are built with the board, so a zoom never builds any.</para>
    /// <para>When to use: With each board, after the single blocks.</para>
    /// <para>Expected outcome: The hint layer holds each changed hex's merged blocks and heaps, none for a hex that shows nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Gives the light and smoke layers those of every merged step.</summary>
    /// <remarks>
    /// <para>Purpose: A merged block carries its own light, and smoke rises from merged heaps. The scene gives the layers those of single blocks itself.</para>
    /// <para>When to use: With each board.</para>
    /// <para>Expected outcome: Each layer holds a set for each step above 1, and makes again only the sets that changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="spots">The blocks of the map.</param>
    /// <param name="surface">The surface.</param>
    public void ShowLightsAndSmoke(MapBoard board, UrbanSpots spots, MapSurface surface)
    {
        HexMarks[] cities = [.. board.Marks.Where(marks => spots.Has(marks.Cell) && board.IsExplored(marks.Cell))];
        foreach (int step in CityMergeScale.Steps.Skip(1))
        {
            scene.Lights?.Show(
            [
                .. cities.SelectMany(marks => merged.Lights(step, marks.Cell, marks.Start.UrbanCells - marks.Now.UrbanCells)
                    .Select(light => (light, CityLightLook.ColorFor(board.ControllerOf(marks.Cell))))),
            ], step);
            scene.Smoke?.Show(SmokeSources.ForBoard(board, spots, surface, step, merged), step);
        }
    }

    /// <summary>Shows the step that belongs to the view.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the step from the view, moves the blend and sets the street lines.</para>
    /// <para>When to use: Each frame. It does nothing before the first board.</para>
    /// <para>Expected outcome: The layers show the step, and are touched only while something changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="viewportHeight">The height of the view in pixels.</param>
    public void Follow(CameraPose pose, double viewportHeight)
    {
        if (!_boardShown)
        {
            return;
        }

        double pixels = CityMergeScale.SquarePixels(merged.SquareSize, pose.Distance, viewportHeight);
        _wanted = CityMergeScale.StepFor(pixels, pose.Distance, _wanted);
        ulong ticks = Time.GetTicksMsec();
        double seconds = _ticks == 0 ? 0.0 : (ticks - _ticks) / 1000.0;
        _ticks = ticks;
        bool reduced = MotionSetting.Reduced;
        if (reduced != _reduced)
        {
            _reduced = reduced;
            hints.CrossFade(reduced);
        }

        bool changing = _blend.Leaving is not null;
        int before = _blend.Shown;
        _blend.Advance(_wanted.Value, seconds, reduced);

        // The frame that ends a change is set too, so that the shown step keeps nothing of the change.
        if (changing || _blend.Leaving is not null || _blend.Shown != before)
        {
            hints.ShowSteps(_blend);
            scene.Lights?.ShowSteps(_blend);
            scene.Smoke?.ShowSteps(_blend);
        }

        // The lines show with the single blocks only, also while the hold keeps merged blocks a little past their boundary.
        double lines = CityMergeScale.LineStrength(pixels, pose.Distance) * _blend.PresenceOf(1);
        if (lines != _lines)
        {
            _lines = lines;
            scene.Streets?.SetLineStrength(lines);
        }
    }
}
