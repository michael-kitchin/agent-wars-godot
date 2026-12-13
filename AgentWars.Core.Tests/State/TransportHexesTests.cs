using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.State;

/// <summary>Tests the boarding and landing hexes of ships, ported from the reference's embark eligibility rules and compared with its exported hexes.</summary>
/// <remarks>
/// <para>Purpose: Proves where each owner may board and unload, with controlled and lost seaports.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes and every exported hex agrees.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TransportHexesTests
{
    /// <summary>Every exported hex answers as in the reference for every owner.</summary>
    /// <remarks>
    /// <para>Purpose: Compares 1,419 hexes on three maps, each for every seat and for Neutral.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: An assertion failure that lists the first differences.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedHexAnswersAsInTheReference()
    {
        List<string> differences = [];
        int rows = 0;
        foreach (GoldenCase entry in ExportedSealift.Hexes())
        {
            (GameMap map, MatchState start) = CombatStates.Start(entry.Args[0], entry.Args[1].GetUInt32());
            string[] names = CombatStates.NamesOf(start.Seats.Length);
            MatchState state = start with
            {
                Control = entry.Answer.GetProperty("control").EnumerateArray().ToImmutableSortedDictionary(row => HexCell.Parse(row[0].GetString() ?? string.Empty), row => CombatStates.OwnerOf(start, names, row[1].GetString())),
            };
            Owner[] owners = [.. start.Seats.Select(seat => Owner.Of(seat.Id)), Owner.Neutral];
            foreach (JsonElement row in entry.Answer.GetProperty("hexes").EnumerateArray())
            {
                HexCell cell = HexCell.Parse(row[0].GetString() ?? string.Empty);
                MatchState seen = state with { Infrastructure = state.Infrastructure.SetItem(cell, new HexInfrastructure(0, 0, row[1].GetInt32())) };
                string board = string.Concat(owners.Select(owner => TransportHexes.CanBoard(map, seen, owner, cell) ? '1' : '0'));
                string unload = string.Concat(owners.Select(owner => TransportHexes.CanUnload(map, seen, owner, cell) ? '1' : '0'));
                rows++;
                if (board != row[2].GetString() || unload != row[3].GetString())
                {
                    differences.Add($"{cell}: board {board} unload {unload}, the reference has {row[2].GetString()} and {row[3].GetString()}");
                }
            }
        }

        Assert.Equal(1419, rows);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(6)));
    }

    /// <summary>A hex that is not on the map allows nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the guard for an unknown hex.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both answers are false.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AHexOffTheMapAllowsNothing()
    {
        (GameMap map, MatchState state) = CombatStates.Start(JsonDocument.Parse("""{"mapId":"western_europe","homes":["southern_france","northern_france_belgium"],"kinds":["human","ai"],"levels":["off","off","off","off"],"startMonth":1}""").RootElement, 1);
        HexCell off = HexCell.Parse("8001fffffffffff");

        Assert.False(TransportHexes.CanBoard(map, state, Owner.Neutral, off));
        Assert.False(TransportHexes.CanUnload(map, state, Owner.Neutral, off));
    }
}
