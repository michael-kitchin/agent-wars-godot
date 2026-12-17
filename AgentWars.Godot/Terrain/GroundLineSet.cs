using System.Diagnostics;
using AgentWars.Core.Logging;
using AgentWars.Presentation.Lines;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>The lines of one map, cut into tiles, with the ribbons of the kinds that are drawn at once.</summary>
/// <remarks>
/// <para>Purpose: Reading the packs, cutting the lines and making the ribbons of the national borders is slow, and none of it needs the engine. A worker makes this set, and <see cref="GroundLineLayer"/> turns the ribbons into meshes on the main thread.</para>
/// <para>When to use: Made by <see cref="Read"/> on a worker, once for a map.</para>
/// <para>Expected outcome: Every tile of every kind, and the arrays of each tile of the national borders and disputed national borders that holds a line.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for a damaged pack, and <see cref="OperationCanceledException"/> when the match is left.</para>
/// </remarks>
internal sealed class GroundLineSet
{
    /// <summary>The kinds whose ribbons are made at once.</summary>
    /// <remarks>
    /// <para>Purpose: National borders are few and show from the middle views, so all of them are made up front.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The national and disputed national borders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GroundLineKind[] UpFront = [GroundLineKind.NationalBorder, GroundLineKind.DisputedNationalBorder];

    /// <summary>Makes the set.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tiles and the ribbons that <see cref="Read"/> made.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The values held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tiles">The tiles.</param>
    /// <param name="arrays">The ribbons made so far, by kind, column and row.</param>
    private GroundLineSet(LineTiles tiles, IReadOnlyDictionary<(GroundLineKind Kind, int Column, int Row), GroundLineArrays> arrays)
    {
        Tiles = tiles;
        Arrays = arrays;
    }

    /// <summary>The tiles of every kind.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the layer ask which tiles the camera sees.</para>
    /// <para>When to use: By <see cref="GroundLineLayer"/>.</para>
    /// <para>Expected outcome: The tiles that hold a piece.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LineTiles Tiles { get; }

    /// <summary>The ribbons that are made, by kind, column and row.</summary>
    /// <remarks>
    /// <para>Purpose: A tile with no entry has no ribbon yet, or none at all.</para>
    /// <para>When to use: By <see cref="GroundLineLayer"/>.</para>
    /// <para>Expected outcome: One entry for each tile of the kinds made up front that holds a triangle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<(GroundLineKind Kind, int Column, int Row), GroundLineArrays> Arrays { get; }

    /// <summary>Reads the packs of a map and makes its tiles and the first ribbons.</summary>
    /// <remarks>
    /// <para>Purpose: Runs everything that is slow and needs no engine.</para>
    /// <para>When to use: On a worker, once for a map.</para>
    /// <para>Expected outcome: The set. The time of each step goes to the log.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for a damaged pack, and <see cref="OperationCanceledException"/> when the token is cancelled.</para>
    /// </remarks>
    /// <param name="source">The pack folder and the map.</param>
    /// <param name="ground">The ground that the ribbons are placed on at first. The shader sets the height itself.</param>
    /// <param name="cancellation">Stops the work when the match is left.</param>
    public static GroundLineSet Read(MapDetailSource source, DrawnGround ground, CancellationToken cancellation)
    {
        var clock = Stopwatch.StartNew();
        GroundLineData data = source.SharedLines is { } shared ? shared.GetAwaiter().GetResult() : GroundLineData.Load(source.PackFolder, source.Map.Profile.Id);
        IEnumerable<GroundLine> lines = source.Battle is { } battle ? LinesNear.Within(data.Lines, battle.Center, battle.RadiusKilometers) : data.Lines;
        long readMilliseconds = clock.ElapsedMilliseconds;
        cancellation.ThrowIfCancellationRequested();
        LineTiles tiles = LineTiles.Build(ground.Surface.Frame, lines);
        long tileMilliseconds = clock.ElapsedMilliseconds;
        Dictionary<(GroundLineKind Kind, int Column, int Row), GroundLineArrays> arrays = [];
        foreach (LineTile tile in tiles.All.Where(tile => UpFront.Contains(tile.Kind)))
        {
            cancellation.ThrowIfCancellationRequested();
            GroundLineArrays made = GroundLineArrays.From(LineMesh.Build(ground, tile));
            if (made.Indices.Length > 0)
            {
                arrays[(tile.Kind, tile.Column, tile.Row)] = made;
            }
        }

        GameLog.Info("Lines of {0}: read {1} ms, tiles {2} ms, ribbons of {3} tiles {4} ms", source.Map.Profile.Id, readMilliseconds, tileMilliseconds - readMilliseconds, arrays.Count, clock.ElapsedMilliseconds - tileMilliseconds);
        return new GroundLineSet(tiles, arrays);
    }
}
