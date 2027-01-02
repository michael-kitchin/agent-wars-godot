using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Tests.Recordings.Support;

/// <summary>A short recording with a battle picked after Ready and a battle started from a map marker.</summary>
/// <remarks>
/// <para>Purpose: One recording with both kinds, for tests and for a trial of the client.</para>
/// <para>When to use: In tests of the battle reader and to write the sample files.</para>
/// <para>Expected outcome: Turn 2 begins with the first battle, which is fought out, and then has the second, which is left after two beats.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="map">The map, which has at least two homes.</param>
public sealed class BattleSample(GameMap map)
{
    /// <summary>The hex of the first battle, where the extra units stand too.</summary>
    /// <remarks>
    /// <para>Purpose: The snapshots of a turn must differ, so that a test can tell which one a step shows.</para>
    /// <para>When to use: By <see cref="WithUnits"/>.</para>
    /// <para>Expected outcome: A home hex of the first home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HexCell _first = map.Homes[0].Hexes[0];

    /// <summary>Gets the battle picked after Ready.</summary>
    /// <remarks>
    /// <para>Purpose: Names its steps.</para>
    /// <para>When to use: In assertions.</para>
    /// <para>Expected outcome: A battle of two beats and a last frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleFactory Ready { get; } = new(map, map.Homes[0].Hexes[0], 2, "tb-ready-1");

    /// <summary>Gets the battle started from a marker.</summary>
    /// <remarks>
    /// <para>Purpose: Names its steps.</para>
    /// <para>When to use: In assertions.</para>
    /// <para>Expected outcome: A battle of two beats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleFactory Marker { get; } = new(map, map.Homes[1].Hexes[0], 2, "tb-marker-2");

    /// <summary>Makes the recording's rows.</summary>
    /// <remarks>
    /// <para>Purpose: Three turns and two battles.</para>
    /// <para>When to use: Then write the builder to a folder.</para>
    /// <para>Expected outcome: Each later snapshot of turn 2 has one more unit than the one before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RecordingBuilder Build()
    {
        var builder = new RecordingBuilder()
            .AddSnapshot(1, SnapshotFactory.Create(map, 1))
            .AddResult(1, new { success = true, tacticalAutoStartH3Index = _first.ToString() })
            .AddSnapshot(2, WithUnits(0));
        Ready.Result(Ready.Frame(builder, 1), 1);
        Ready.Result(Ready.Frame(builder, 2), 2);
        Ready.Frame(builder, 3, Ready.Snapshot(3, opposingAlive: false));
        builder.AddSnapshot(2, WithUnits(1));
        Marker.Result(Marker.Frame(builder, 1), 1);
        Marker.Frame(builder, 2);
        builder.AddSnapshot(2, WithUnits(2));
        return builder.AddResult(2, new { success = true }).AddSnapshot(3, SnapshotFactory.Create(map, 3));
    }

    /// <summary>Makes a snapshot of turn 2 with some extra units.</summary>
    /// <remarks>
    /// <para>Purpose: The number of units tells the snapshots of the turn apart.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The snapshot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Dictionary<string, object?> WithUnits(int extra)
    {
        Dictionary<string, object?> snapshot = SnapshotFactory.Create(map, 2);
        var units = (List<object>)snapshot["units"]!;
        for (int index = 0; index < extra; index++)
        {
            units.Add(new Dictionary<string, object?> { ["id"] = "h1-i" + (index + 10), ["player"] = "human", ["unitType"] = "infantry", ["h3Index"] = _first.ToString() });
        }

        return snapshot;
    }
}
