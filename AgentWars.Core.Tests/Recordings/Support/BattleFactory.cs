using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Core.Tests.Recordings.Support;

/// <summary>Makes the rows of a recorded tactical battle in the Electron game's shape.</summary>
/// <remarks>
/// <para>Purpose: Lets a test write a battle with a few units on a real hex of a map.</para>
/// <para>When to use: With <see cref="RecordingBuilder"/>.</para>
/// <para>Expected outcome: A battle between two seats of <see cref="SnapshotFactory"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="map">The map.</param>
/// <param name="hex">The battle's hex.</param>
/// <param name="turn">The strategic turn.</param>
/// <param name="id">The battle's id.</param>
public sealed class BattleFactory(GameMap map, HexCell hex, int turn, string id)
{
    /// <summary>The cells on which the battle's units stand.</summary>
    /// <remarks>
    /// <para>Purpose: A unit must stand on the board.</para>
    /// <para>When to use: By <see cref="Cell"/>.</para>
    /// <para>Expected outcome: Twelve cells inside the battle's hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HexCell[] _cells = [.. BattleArea.For(map, hex).Core.Take(12)];

    /// <summary>Gets the lead seat.</summary>
    /// <remarks>
    /// <para>Purpose: A battle without a person is led by an AI seat.</para>
    /// <para>When to use: Set it before the rows are made.</para>
    /// <para>Expected outcome: The person by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Lead { get; init; } = "human";

    /// <summary>Gets the opposing seat.</summary>
    /// <remarks>
    /// <para>Purpose: The other party.</para>
    /// <para>When to use: Set it before the rows are made.</para>
    /// <para>Expected outcome: The first AI seat by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Opposing { get; init; } = "opponent";

    /// <summary>Gets the battle's id.</summary>
    /// <remarks>
    /// <para>Purpose: Names the battle in the expected steps.</para>
    /// <para>When to use: In assertions.</para>
    /// <para>Expected outcome: The id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Id => id;

    /// <summary>Gets a cell of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Places units and moves.</para>
    /// <para>When to use: In payloads.</para>
    /// <para>Expected outcome: A core cell of the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The place in the list.</param>
    public string Cell(int index) => _cells[index].ToString();

    /// <summary>Makes the whole snapshot of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: The match and its battle, as the Electron game stores them.</para>
    /// <para>When to use: For each beat.</para>
    /// <para>Expected outcome: The snapshot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beat">The beat.</param>
    /// <param name="change">Changes the battle.</param>
    /// <param name="opposingAlive">Whether the opposing side still has a unit.</param>
    public Dictionary<string, object?> Snapshot(int beat, Action<Dictionary<string, object?>>? change = null, bool opposingAlive = true)
    {
        var units = new List<object> { Unit("h1-i1-s1", Lead, 0) };
        if (opposingAlive)
        {
            units.Add(Unit("a1-i1-s1", Opposing, 5));
        }

        var session = new Dictionary<string, object?>
        {
            ["battleId"] = id,
            ["leadPartyId"] = Lead,
            ["opposingPartyId"] = Opposing,
            ["enclosingStrategicH3Index"] = hex.ToString(),
            ["strategicTurnNumber"] = turn,
            ["tacticalTurnNumber"] = beat,
            ["tacticalChildH3Indexes"] = _cells.Select(cell => cell.ToString()).ToList(),
            ["tacticalTerrainKindByH3"] = _cells.ToDictionary(cell => cell.ToString(), _ => "plains"),
            ["subUnits"] = units,
        };
        change?.Invoke(session);
        Dictionary<string, object?> snapshot = SnapshotFactory.Create(map, turn);
        snapshot["tacticalBattleSession"] = session;
        return snapshot;
    }

    /// <summary>Adds the snapshot of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: One frame of the battle.</para>
    /// <para>When to use: For each beat.</para>
    /// <para>Expected outcome: The builder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="builder">The recording.</param>
    /// <param name="beat">The beat.</param>
    /// <param name="snapshot">The snapshot, or null for the usual one.</param>
    public RecordingBuilder Frame(RecordingBuilder builder, int beat, Dictionary<string, object?>? snapshot = null) =>
        builder.AddBeatRow("view_snapshot", turn, (id, beat), RecordingBuilder.Pack(new { view = "all", seatId = "engine", snapshot = snapshot ?? Snapshot(beat) }));

    /// <summary>Adds the result of a beat, in which the lead unit marches.</summary>
    /// <remarks>
    /// <para>Purpose: The playback that leads to the next beat.</para>
    /// <para>When to use: After a beat's snapshot.</para>
    /// <para>Expected outcome: The builder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="builder">The recording.</param>
    /// <param name="beat">The beat.</param>
    public RecordingBuilder Result(RecordingBuilder builder, int beat)
    {
        var march = new { unitId = "h1-i1-s1", fromH3Index = Cell(0), toH3Index = Cell(1), pathH3Indexes = new[] { Cell(0), Cell(1) } };
        var other = new { unitId = "a1-i1-s1", fromH3Index = Cell(5), toH3Index = Cell(4) };
        // The Electron game names the battle's strategic hex for a strike on infrastructure.
        var struck = new object[] { new { h3Index = hex.ToString(), targetType = "urban", changedRubbleCount = 1, destroyedAirUnitsCount = 0 } };
        var playback = string.Equals(Lead, "human", StringComparison.Ordinal)
            ? new { humanMoves = new object[] { march }, opponentMoves = new object[] { other }, infrastructureDestroyedEvents = struck }
            : new { humanMoves = Array.Empty<object>(), opponentMoves = new object[] { other, march }, infrastructureDestroyedEvents = struck };
        return builder.AddBeatRow("resolution_view", turn, (id, beat), RecordingBuilder.Pack(new { kind = "tactical", result = new { tacticalResolutionPlayback = playback } }));
    }

    /// <summary>Makes one sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the fields that the Electron game writes.</para>
    /// <para>When to use: For the units of a snapshot.</para>
    /// <para>Expected outcome: An infantry sub-unit on the cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Dictionary<string, object?> Unit(string unit, string player, int cell) => new()
    {
        ["id"] = unit,
        ["parentUnitId"] = unit[..^3],
        ["player"] = player,
        ["unitType"] = "infantry",
        ["h3Index"] = Cell(cell),
    };
}
