using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Compares the automatic fire of standing orders with the reference.</summary>
/// <remarks>
/// <para>Purpose: Assigns the given orders of the 15 exported fire cases and compares the moves, ranged attacks and strikes they generate, in order.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: 253 given orders, 73 moves, 45 ranged attacks and 30 strikes, all equal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedFireTests
{
    /// <summary>Generated orders equal the reference's in all 15 cases.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the automatic fire of every order type.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal lists and the totals above.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GeneratedOrdersEqualTheReference()
    {
        int given = 0;
        int moves = 0;
        int ranged = 0;
        int strikes = 0;
        foreach (GoldenCase recorded in ExportedCombat.Fire())
        {
            (GameMap map, MatchState start) = CombatStates.Start(recorded.Args[0], (uint)recorded.Number(1));
            MatchState state = CombatStates.With(map, start, recorded.Answer.GetProperty("before"));
            string[] names = CombatStates.NamesOf(state.Seats.Length);
            Owner owner = CombatStates.OwnerOf(state, names, recorded.Answer.GetProperty("owner").GetString());
            foreach (JsonElement row in recorded.Answer.GetProperty("given").EnumerateArray())
            {
                UnitId unit = CombatStates.Id(row[0]);
                MatchUnit placed = state.Units.First(candidate => candidate.Id == unit);
                var request = row[1].GetString() switch
                {
                    "hold_fire" => new StandingOrderRequest(unit, StandingOrderType.HoldFire),
                    "defend" => new StandingOrderRequest(unit, StandingOrderType.Defend),
                    "march" => new StandingOrderRequest(unit, StandingOrderType.March) { Target = Cell(row[2]), AvoidsEnemies = false, EngagesEnRoute = row[3].GetBoolean() },
                    "pursue" => new StandingOrderRequest(unit, StandingOrderType.Pursue) { TargetUnit = CombatStates.Id(row[2]) },
                    _ => new StandingOrderRequest(unit, StandingOrderType.Patrol) { Waypoints = [Cell(row[2]), placed.Cell] },
                };
                StateChange assigned = StandingOrderAssignment.Assign(map, state, owner, request);
                Assert.True(assigned.Refusal is null, $"{recorded.Number(1)} {unit}: {assigned.Refusal}");
                state = assigned.State!;
                given++;
            }

            GeneratedOrders generated = StandingOrderActions.Generate(map, state, owner);
            Assert.Equal(Rows(recorded.Answer, "moves"), (string[])[.. generated.Orders.Moves.Select(move => $"{move.Unit}|{move.To}")]);
            Assert.Equal(Rows(recorded.Answer, "ranged"), (string[])[.. generated.Orders.RangedAttacks.Select(attack => $"{attack.Unit}|{attack.Target}")]);
            Assert.Equal(
                [.. recorded.Answer.GetProperty("strikes").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}")],
                [.. generated.Orders.AirStrikes.Select(strike => $"{strike.Unit}|{strike.Target}|{strike.TargetType.ToString().ToLowerInvariant()}")]);
            moves += generated.Orders.Moves.Length;
            ranged += generated.Orders.RangedAttacks.Length;
            strikes += generated.Orders.AirStrikes.Length;
        }

        Assert.Equal((253, 73, 45, 30), (given, moves, ranged, strikes));
    }

    /// <summary>Reads a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the reader.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: The hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The JSON string.</param>
    private static HexCell Cell(JsonElement value) => HexCell.Parse(value.GetString() ?? string.Empty);

    /// <summary>Reads a list of unit and hex rows as text.</summary>
    /// <remarks>
    /// <para>Purpose: Compares rows as strings.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: One text for each row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The case's result.</param>
    /// <param name="name">The list's name.</param>
    private static string[] Rows(JsonElement result, string name) =>
        [.. result.GetProperty(name).EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}")];
}
