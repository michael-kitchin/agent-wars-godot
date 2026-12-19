using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Movement;

/// <summary>Checks that every recorded move is one that the port allows.</summary>
/// <remarks>
/// <para>Purpose: Takes each move of the 27 recorded turns that is not by a carried unit, and checks that it ends on a one-turn destination of its unit or on the unit's own hex.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: No illegal move. The test plans without weather, so it lets a slowed unit go farther than the recording did, and the recorded move is still legal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedMoveTests
{
    /// <summary>The names of the two recordings.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the theory with one case for each recording.</para>
    /// <para>When to use: By the theory.</para>
    /// <para>Expected outcome: <c>fog-off</c> and <c>fog-on</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> Recordings => ["fog-off", "fog-on"];

    /// <summary>Checks the moves of one recording.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the board of each turn with the recorded infrastructure damage, and lists the moves that the port would refuse.</para>
    /// <para>When to use: One case for each recording.</para>
    /// <para>Expected outcome: No refused move, and at least one move checked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The recording name.</param>
    [Theory]
    [MemberData(nameof(Recordings))]
    public void EveryRecordedMoveIsLegal(string name)
    {
        IReadOnlyList<RecordedTurn> turns = name == "fog-off" ? RecordedMatches.FogOff() : RecordedMatches.FogOn();
        GameMap map = GameMapLoader.Load(PackFolder.Root(), turns[0].Match.GetProperty("mapId").GetString() ?? "");
        List<string> refused = [];
        int checkedMoves = 0;
        foreach (RecordedTurn turn in turns)
        {
            ImmutableDictionary<HexCell, HexInfrastructure> damage = turn.Result.GetProperty("damaged").EnumerateArray().ToImmutableDictionary(
                row => HexCell.Parse(row[0].GetString() ?? ""),
                row => new HexInfrastructure(row[1].GetInt32(), row[2].GetInt32(), row[3].GetInt32()));
            var ground = new MovementGround(map, damage);
            HashSet<string> carried = [.. turn.Result.GetProperty("units").EnumerateArray().Where(unit => unit[7].ValueKind != JsonValueKind.Null).Select(unit => unit[0].GetString() ?? "")];
            foreach (JsonElement move in turn.Result.GetProperty("moves").EnumerateArray())
            {
                UnitId unit = UnitId.TryParse(move[0].GetString()) ?? throw new InvalidDataException($"Unit ID {move[0]} does not parse.");
                // A carried unit moves with its carrier, so its recorded move is the carrier's, which can be longer than its own range: two moves of fog-off.
                if (carried.Contains(unit.ToString()))
                {
                    continue;
                }

                HexCell from = HexCell.Parse(move[2].GetString() ?? "");
                HexCell to = HexCell.Parse(move[3].GetString() ?? "");
                checkedMoves++;
                if (to != from && !OneTurnMoves.Destinations(ground, unit.Type, from, OneTurnMoves.RangeOf(unit.Type)).Contains(to))
                {
                    refused.Add($"turn {turn.Turn} {unit} {from} to {to}");
                }
            }
        }

        Assert.Equal(name == "fog-off" ? 818 : 809, checkedMoves);
        Assert.True(refused.Count == 0, $"{name}: {refused.Count} of {checkedMoves} moves refused. First: " + string.Join("; ", refused.Take(5)));
    }
}
