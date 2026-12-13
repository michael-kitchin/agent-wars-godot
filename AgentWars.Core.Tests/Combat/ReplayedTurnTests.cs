using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Combat;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Replays the combat of the reference's recorded and exported turns.</summary>
/// <remarks>
/// <para>Purpose: Each step of the combat is compared with the reference on the same 87 turns: 27 recorded and 60 exported. A wrong die shows up in the step that caused it.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every draw, record and loss equals the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayedTurnTests
{
    /// <summary>Resolves the combat of one case with the seeded sources behind a source that remembers.</summary>
    /// <remarks>
    /// <para>Purpose: The steps ported so far run on the state and orders of the turn.</para>
    /// <para>When to use: By every case below.</para>
    /// <para>Expected outcome: The ledger and the values drawn from the combat stream.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The case.</param>
    private static (CombatLedger Ledger, List<double> Drawn) Run(ReplayCase replay)
    {
        var sources = new RememberingRandomSources(new SeededRandomSources());
        CombatLedger ledger = TurnCombat.Resolve(replay.Map, replay.State, replay.Orders, sources);
        return (ledger, sources.Drawn(RandomPurpose.Combat));
    }

    /// <summary>Finds the first draw that differs from the recorded ones.</summary>
    /// <remarks>
    /// <para>Purpose: The values drawn so far must be the start of the recorded list, and the report names the first one that is not.</para>
    /// <para>When to use: By every case below.</para>
    /// <para>Expected outcome: Null when they agree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The case.</param>
    /// <param name="drawn">The values drawn.</param>
    private static string? FirstDifferentDraw(ReplayCase replay, List<double> drawn)
    {
        double[] recorded = [.. replay.Result.GetProperty("combatDraws").EnumerateArray().Select(value => value.GetDouble())];
        if (replay.CombatSeed is { } seed && seed != TurnCombat.CombatSeed(replay.State))
        {
            return $"the combat seed is {TurnCombat.CombatSeed(replay.State)} and not {seed}";
        }

        for (int index = 0; index < drawn.Count; index++)
        {
            if (index >= recorded.Length || drawn[index] != recorded[index])
            {
                return string.Create(CultureInfo.InvariantCulture, $"draw {index} is {drawn[index]:R} and not {(index < recorded.Length ? recorded[index].ToString("R", CultureInfo.InvariantCulture) : "missing")}");
            }
        }

        return null;
    }

    /// <summary>Every launch of the reference is carried out with the same dice and the same result.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the launch rows and the infrastructure rows of missiles, and the draws they use.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 12, 25 and 97 launches in the three groups, all equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MissilesHitAsInTheReference()
    {
        List<string> differences = [];
        int[] launches = [0, 0, 0];
        foreach (ReplayCase replay in ReplayCases.All())
        {
            (CombatLedger ledger, List<double> drawn) = Run(replay);
            launches[replay.Label.StartsWith("fog-off", StringComparison.Ordinal) ? 0 : replay.Label.StartsWith("fog-on", StringComparison.Ordinal) ? 1 : 2] += ledger.Launches.Count;
            if (FirstDifferentDraw(replay, drawn) is { } draw)
            {
                differences.Add($"{replay.Label}: {draw}");
            }

            string[] wanted = [.. replay.Result.GetProperty("launches").EnumerateArray().Select(LaunchText)];
            string[] got = [.. ledger.Launches.Select(LaunchText)];
            if (!wanted.SequenceEqual(got, StringComparer.Ordinal))
            {
                differences.Add($"{replay.Label}: launches [{string.Join("; ", wanted)}] and not [{string.Join("; ", got)}]");
            }

            string[] wantedDestroyed = [.. replay.Result.GetProperty("destroyed").EnumerateArray().Take(ledger.InfrastructureLosses.Count).Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetInt32()}|{row[3].GetInt32()}")];
            string[] gotDestroyed = [.. ledger.InfrastructureLosses.Select(loss => $"{loss.Cell}|{TargetName(loss.Type)}|{loss.Cells}|{loss.AirUnits}")];
            if (!wantedDestroyed.SequenceEqual(gotDestroyed, StringComparer.Ordinal))
            {
                differences.Add($"{replay.Label}: destroyed [{string.Join("; ", wantedDestroyed)}] and not [{string.Join("; ", gotDestroyed)}]");
            }
        }

        Assert.Equal([12, 25, 97], launches);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(4)));
    }

    /// <summary>Writes a recorded launch row as text.</summary>
    /// <remarks>
    /// <para>Purpose: Compares rows as strings.</para>
    /// <para>When to use: By the launch case.</para>
    /// <para>Expected outcome: Unit, target, four counts and the lost air units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The recorded row.</param>
    private static string LaunchText(JsonElement row) =>
        $"{row[0].GetString()}>{row[1].GetString()} {row[2].GetInt32()},{row[3].GetInt32()},{row[4].GetInt32()},{row[5].GetInt32()} [{string.Join(",", row[6].EnumerateArray().Select(unit => unit.GetString()))}]";

    /// <summary>Writes a launch of the ledger as text, in the form of <see cref="LaunchText(JsonElement)"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Compares rows as strings.</para>
    /// <para>When to use: By the launch case.</para>
    /// <para>Expected outcome: Unit, target, four counts and the lost air units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The launch.</param>
    private static string LaunchText(MissileLaunchRecord record) =>
        $"{record.Unit}>{record.Target} {record.UrbanDestroyed},{record.AirportsDestroyed},{record.SeaportsDestroyed},{record.FortificationsDestroyed} [{string.Join(",", record.DestroyedAirUnits)}]";

    /// <summary>Gives the name a file uses for a strike target.</summary>
    /// <remarks>
    /// <para>Purpose: The files write urban, airport and seaport.</para>
    /// <para>When to use: By the cases that compare infrastructure rows.</para>
    /// <para>Expected outcome: The lower-case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The target type.</param>
    private static string TargetName(StrikeTarget type) => type.ToString().ToLowerInvariant();
}
