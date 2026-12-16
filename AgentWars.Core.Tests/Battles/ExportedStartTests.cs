using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Compares the placement of a battle with the reference's exported starts.</summary>
/// <remarks>
/// <para>Purpose: Proves the placement draws, the sub-units, the frozen terrain and the failure texts equal the reference on every exported start.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes, and every case was compared.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedStartTests
{
    /// <summary>Starts every exported battle and compares the result.</summary>
    /// <remarks>
    /// <para>Purpose: For each case the opening state with its previous hexes is built, the battle placed with the case's id, and the sub-units in order, the placed counts, the draws and the failure compared.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: No differences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedStartEqualsThePortsPlacement()
    {
        int compared = 0;
        List<string> differences = [];
        foreach (GoldenCase start in ExportedBattles.Starts())
        {
            (GameMap map, MatchState opening) = CombatStates.Start(start.Args[0], (uint)start.Number(1));
            JsonElement before = start.Answer.GetProperty("before");
            MatchState state = CombatStates.With(map, opening, before) with
            {
                PreviousHexes = before.GetProperty("previousHexes").EnumerateArray().ToImmutableSortedDictionary(row => CombatStates.Id(row[0]), row => HexCell.Parse(row[1].GetString() ?? string.Empty)),
            };
            HexCell hex = HexCell.TryParse(start.Text(2)) ?? default;
            var random = new RememberingRandomSources(new SeededRandomSources());

            BattlePlacement placed = BattleStart.Place(map, state, hex, new BattleId(start.Text(3)), random);

            string? difference = Difference(start.Answer, placed, random, state);
            compared++;
            if (difference is not null)
            {
                differences.Add($"{start.Text(3)}: {difference}");
            }
        }

        Assert.True(compared >= 60, "Too few starts were compared: " + compared);
        Assert.True(differences.Count == 0, $"{differences.Count} of {compared} starts differ. First: {string.Join(" | ", differences.Take(3))}");
    }

    /// <summary>Tells how a placement differs from the exported one.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the failure, the skipped count, the draws and the snapshot.</para>
    /// <para>When to use: By the test only.</para>
    /// <para>Expected outcome: Null when equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="expected">The exported result.</param>
    /// <param name="placed">The port's placement.</param>
    /// <param name="random">The draws the port made.</param>
    /// <param name="opening">The opening state, which names the seats.</param>
    private static string? Difference(JsonElement expected, BattlePlacement placed, RememberingRandomSources random, MatchState opening)
    {
        string? failure = expected.GetProperty("failure").ValueKind == JsonValueKind.String ? expected.GetProperty("failure").GetString() : null;
        if (failure != placed.Failure)
        {
            return $"failure '{placed.Failure}' but expected '{failure}'";
        }

        JsonElement draws = expected.GetProperty("draws");
        if (draws.GetArrayLength() != random.Streams.Count)
        {
            return $"{random.Streams.Count} streams but expected {draws.GetArrayLength()}";
        }

        for (int index = 0; index < random.Streams.Count; index++)
        {
            JsonElement stream = draws[index];
            if (random.Streams[index].Stream.Seed != stream.GetProperty("seed").GetUInt32() || !random.Streams[index].Values.SequenceEqual(stream.GetProperty("draws").EnumerateArray().Select(value => value.GetDouble())))
            {
                return $"stream {index} differs";
            }
        }

        if (failure is not null || expected.GetProperty("snapshot").ValueKind != JsonValueKind.Object)
        {
            return placed.Battle is null ? null : "a battle was made";
        }

        Battle want = ExportedBattleSnapshots.WithOrigins(ExportedBattleSnapshots.Read(expected.GetProperty("snapshot"), opening), opening);
        return placed.Battle is { } got ? Compare(want, got, expected.GetProperty("skipped").GetInt32() == placed.Skipped) : "no battle";
    }

    /// <summary>Tells how a battle differs from the exported one.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the sub-units in order and every frozen member of the battle.</para>
    /// <para>When to use: By <see cref="Difference"/> only.</para>
    /// <para>Expected outcome: Null when equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="want">The exported battle.</param>
    /// <param name="got">The port's battle.</param>
    /// <param name="skippedEqual">Whether the skipped counts match.</param>
    private static string? Compare(Battle want, Battle got, bool skippedEqual)
    {
        if (!skippedEqual)
        {
            return "skipped count";
        }

        if (!want.SubUnits.SequenceEqual(got.SubUnits))
        {
            return "sub-units";
        }

        (string Name, bool Same)[] checks =
        [
            ("parties", want.Parties == got.Parties),
            ("fortification owners", want.FortificationOwners.SequenceEqual(got.FortificationOwners)),
            ("terrain kinds", want.TerrainKinds.SequenceEqual(got.TerrainKinds)),
            ("seaports", want.Seaports.SequenceEqual(got.Seaports)),
            ("airports", want.Airports.SequenceEqual(got.Airports)),
            ("urban", want.Urban.SequenceEqual(got.Urban)),
            ("rubble", want.Rubble.SequenceEqual(got.Rubble)),
            ("placed counts", want.InitialPlaced.SequenceEqual(got.InitialPlaced)),
            ("weather", want.Weather == got.Weather && want.WeatherLevel == got.WeatherLevel && want.TechLevel == got.TechLevel && want.TerrainBonus == got.TerrainBonus),
            ("turn", want.StrategicTurn == got.StrategicTurn && want.Beat == got.Beat && want.Hex == got.Hex),
        ];
        return checks.FirstOrDefault(check => !check.Same).Name;
    }
}
