using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Checks that the checks accept every order that the reference accepted.</summary>
/// <remarks>
/// <para>Purpose: The reference stored each order of the exported turns, so each seat's whole set must have no problem.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: No problem for any seat in any of the 60 cases.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AcceptedOrdersTests
{
    /// <summary>The first problem of any seat's set is null in all 60 exported turns.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that no legal order is refused.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every set passes <see cref="OrderRules.FindProblem"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedSetIsAccepted()
    {
        IReadOnlyList<GoldenCase> cases = ExportedCombat.Turns();
        Assert.Equal(60, cases.Count);
        List<string> failures = [];
        foreach (GoldenCase recorded in cases)
        {
            (GameMap map, MatchState start) = CombatStates.Start(recorded.Args[0], (uint)recorded.Number(1));
            MatchState before = CombatStates.With(map, start, recorded.Answer.GetProperty("before"));
            string[] names = CombatStates.NamesOf(before.Seats.Length);
            foreach (JsonElement row in recorded.Answer.GetProperty("orders").EnumerateArray())
            {
                int index = Array.IndexOf(names, row[0].GetString());
                string? problem = OrderRules.FindProblem(map, before, before.Seats[index].Id, SetOf(row[1]));
                if (problem is not null)
                {
                    failures.Add($"{recorded.Number(1)} {recorded.Args[0].GetProperty("mapId")} {names[index]}: {problem}");
                }
            }
        }

        Assert.Empty(failures);
    }

    /// <summary>Reads the lists of one seat's orders.</summary>
    /// <remarks>
    /// <para>Purpose: The export lists moves, ranged, strikes, ferries, launches and drops.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: The order set.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown strike target.</para>
    /// </remarks>
    /// <param name="orders">The seat's order object.</param>
    private static OrderSet SetOf(JsonElement orders)
    {
        static IEnumerable<JsonElement> Rows(JsonElement orders, string name) => orders.GetProperty(name).EnumerateArray();
        static HexCell Cell(JsonElement row) => HexCell.Parse(row[1].GetString() ?? string.Empty);
        return new OrderSet
        {
            Moves = [.. Rows(orders, "moves").Select(row => new UnitMove(CombatStates.Id(row[0]), Cell(row)))],
            RangedAttacks = [.. Rows(orders, "ranged").Select(row => new RangedAttack(CombatStates.Id(row[0]), Cell(row)))],
            AirStrikes = [.. Rows(orders, "strikes").Select(row => new AirStrike(CombatStates.Id(row[0]), Cell(row), row[2].GetString() switch
            {
                "units" => StrikeTarget.Units,
                "urban" => StrikeTarget.Urban,
                "airport" => StrikeTarget.Airport,
                "seaport" => StrikeTarget.Seaport,
                var other => throw new InvalidDataException("Bad strike target " + other),
            }))],
            Ferries = [.. Rows(orders, "ferries").Select(row => new FerryOrder(CombatStates.Id(row[0]), Cell(row)))],
            AirDrops = [.. Rows(orders, "drops").Select(row => new AirDropOrder(CombatStates.Id(row[0]), Cell(row)))],
            MissileLaunches = [.. Rows(orders, "launches").Select(row => new MissileLaunch(CombatStates.Id(row[0]), Cell(row)))],
        };
    }
}
