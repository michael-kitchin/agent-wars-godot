using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Compares whole turns exported from the running reference with the port.</summary>
/// <remarks>
/// <para>Purpose: Plays each of the 60 exported turns through the public entry with each seat's orders as given, and compares the whole state after the turn: units with their origin, cargo, control, rubble and the infrastructure left in hexes with rubble, fortified cells, queues, progress, credits and knockouts.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: No difference. The turns include 136 mercenaries that desert, 38 of them carriers with cargo.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedTurnTests
{
    /// <summary>Plays every exported turn and compares the state after it.</summary>
    /// <remarks>
    /// <para>Purpose: The whole turn from the orders to the next turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference on any of the 60 turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedTurnEndsAsInTheReference()
    {
        List<string> differences = [];
        IReadOnlyList<ReplayCase> cases = ReplayCases.Exported();
        Assert.Equal(60, cases.Count);
        int forcedShots = 0;
        foreach (ReplayCase replay in cases)
        {
            Dictionary<SeatId, OrderSet> orders = replay.Orders.Where(row => row.Owner.Seat is not null).ToDictionary(row => row.Owner.Seat ?? default, row => row.Orders);
            MatchState after = StrategicTurn.Resolve(ExportedTurnTables.WithUnitCounters(replay), ElectronOriginMaps.For(replay.Map), orders, CertainDropFire.For(new SeededRandomSources(), replay.Result)).State; // The reference's shots at a drop always hit.
            forcedShots += CertainDropFire.IndicesOf(replay.Result).Count;
            JsonElement wanted = replay.Result.GetProperty("after");
            foreach ((string field, string[] got, string[] expected) in ExportedTurnTables.Tables(replay, after, wanted))
            {
                for (int index = 0; index < Math.Max(got.Length, expected.Length); index++)
                {
                    string left = index < got.Length ? got[index] : "(none)";
                    string right = index < expected.Length ? expected[index] : "(none)";
                    if (!string.Equals(left, right, StringComparison.Ordinal))
                    {
                        differences.Add($"{replay.Label}: {field} row {index} of {got.Length} (expected {expected.Length}): got {left} but the reference has {right}. Only the port: {string.Join("; ", got.Except(expected, StringComparer.Ordinal))}. Only the reference: {string.Join("; ", expected.Except(got, StringComparer.Ordinal))}");
                        break;
                    }
                }
            }

            if (after.TurnNumber != wanted.GetProperty("turn").GetInt32())
            {
                differences.Add($"{replay.Label}: turn {after.TurnNumber}");
            }
        }

        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(6)));
        Assert.Equal(74, forcedShots);
    }
}
