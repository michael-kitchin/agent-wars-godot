using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Fire;

/// <summary>The sweep of ranged fire against the beats the reference exported.</summary>
/// <remarks>
/// <para>Purpose: Compares the attacks that the sweep adds for each side of every exported beat with the port's, for the battle as it stood before the beat, the side's draft of orders, its hold fire orders and its spared sides.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every exported sweep equals the port's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedSweepTests
{
    /// <summary>Checks the sweep of every exported beat.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the closest-enemy pick, the exclusions and the order of the rows on real battles.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Passes, and at least one sweep row was compared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSweepOfEveryExportedBeatEqualsThePorts()
    {
        int sides = 0;
        int rows = 0;
        List<string> differences = [];
        foreach (GoldenCase beat in ExportedBattles.Beats())
        {
            JsonElement answer = beat.Answer;
            (GameMap map, MatchState opening) = CombatStates.Start(beat.Args[0], (uint)beat.Number(1));
            JsonElement before = answer.GetProperty("before");
            string[] names = [.. before.GetProperty("seats").EnumerateArray().Select(row => row[0].GetString() ?? string.Empty)];
            MatchState state = CombatStates.With(map, opening, before, names, before.GetProperty("control"), before.GetProperty("turn").GetInt32());
            Battle battle = ExportedBattleSnapshots.Read(answer.GetProperty("battle"), opening, names);
            BattleContext context = BattleContext.Of(map, state, battle);
            JsonElement orders = answer.GetProperty("orders");
            bool twoParty = answer.GetProperty("sweep").TryGetProperty("lead", out _);
            string opposing = answer.GetProperty("battle").GetProperty("opposingPartyId").GetString() ?? string.Empty;
            (string Key, string Party)[] swept = twoParty
                ? [("lead", answer.GetProperty("battle").GetProperty("leadPartyId").GetString() ?? string.Empty), ("opposing", opposing)]
                : [("opposing", opposing)];

            foreach ((string key, string party) in swept)
            {
                BeatOrders? draft = orders.TryGetProperty(key, out JsonElement rowsOfSide) && rowsOfSide.ValueKind == JsonValueKind.Object ? DraftOf(rowsOfSide) : null;
                Owner owner = CombatStates.OwnerOf(opening, names, party);
                IReadOnlySet<UnitId> holdFire = HoldFireOf(before);
                IReadOnlySet<SeatId> spared = SparedOf(before, opening, names, party);

                BeatOrders? result = RangedTargets.WithTempo(context, draft, holdFire, owner, spared);

                string[] expected = [.. answer.GetProperty("sweep").GetProperty(key).EnumerateArray().Select(row => $"{row.GetProperty("unitId").GetString()}>{row.GetProperty("targetH3Index").GetString()}")];
                string[] actual = [.. (result?.Ranged ?? []).Skip(draft?.Ranged.Length ?? 0).Select(row => $"{row.Unit}>{row.Target}")];
                if (!expected.SequenceEqual(actual))
                {
                    differences.Add($"{battle.Id} {key}: expected {expected.Length}, got {actual.Length}");
                }

                sides++;
                rows += expected.Length;
            }
        }

        Assert.True(differences.Count == 0, $"{differences.Count} of {sides}: " + string.Join(" | ", differences.Take(6)));
        Assert.True(rows > 0);
    }

    /// <summary>Reads a side's draft of orders from the export.</summary>
    /// <remarks>
    /// <para>Purpose: Only the ranged attacks and strikes matter to the sweep, but the draft keeps all it can. It reads no drops and no ferries, so it already gives the reference's input and needs no correction for the drops and ferries that the port now respects.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: The orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="draft">The draft's rows.</param>
    private static BeatOrders DraftOf(JsonElement draft)
    {
        SubUnitId Id(JsonElement row) => SubUnitId.TryParse(row.GetProperty("unitId").GetString()) ?? throw new InvalidDataException("Bad sub-unit");
        HexCell Target(JsonElement row) => HexCell.Parse(row.GetProperty("targetH3Index").GetString() ?? string.Empty);
        return BeatOrders.None with
        {
            Ranged = [.. draft.GetProperty("rangedAttacks").EnumerateArray().Select(row => new BeatFire(Id(row), Target(row)))],
            Strikes = [.. draft.GetProperty("airStrikes").EnumerateArray().Select(row => new BeatStrike(Id(row), Target(row), StrikeTarget.Units))],
        };
    }

    /// <summary>Lists the parent units that hold fire.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>holdFireUnitIdsForPlayer</c>, read from the exported standing orders. The export names no player and the parents of a battle's units are no longer in its unit table, but unit ids are unique and the sweep only asks about its own side's sub-units, so every hold fire order is listed.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: The ids of the units under a hold fire order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The exported state.</param>
    internal static HashSet<UnitId> HoldFireOf(JsonElement before) =>
        [.. before.GetProperty("standing").EnumerateArray().Where(row => row[1].GetString() == "hold_fire").Select(row => CombatStates.Id(row[0]))];

    /// <summary>Lists the sides that a side's automatic fire spares.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>readHoldAutomaticFireAgainstSeatIds</c>, read from the exported state.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: The seats on the side's list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The exported state.</param>
    /// <param name="opening">The starting state, whose seats the names map to.</param>
    /// <param name="names">The seat names in seat order.</param>
    /// <param name="party">The side's name.</param>
    internal static HashSet<SeatId> SparedOf(JsonElement before, MatchState opening, string[] names, string party) =>
        [.. before.GetProperty("spared").EnumerateArray()
            .Where(row => row[0].GetString() == party)
            .SelectMany(row => row[1].EnumerateArray())
            .Select(name => CombatStates.OwnerOf(opening, names, name.GetString()).Seat ?? throw new InvalidDataException("No seat"))];
}
