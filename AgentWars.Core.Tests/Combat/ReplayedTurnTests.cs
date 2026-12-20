using System.Globalization;
using System.Text.Json;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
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
    /// <summary>One reference turn and what the port's combat made of it.</summary>
    /// <remarks>
    /// <para>Purpose: Every case below compares another part of the same result.</para>
    /// <para>When to use: Through <see cref="Played"/>.</para>
    /// <para>Expected outcome: A plain value. The cases only read it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Replay">The case.</param>
    /// <param name="Ledger">The ledger after the last step of the combat.</param>
    /// <param name="Sources">The sources, with every stream and value that was drawn.</param>
    private sealed record PlayedCase(ReplayCase Replay, CombatLedger Ledger, RememberingRandomSources Sources);

    /// <summary>The 87 turns, each resolved once.</summary>
    /// <remarks>
    /// <para>Purpose: Resolving them takes long, and the result of a turn does not change between the cases.</para>
    /// <para>When to use: By every case below.</para>
    /// <para>Expected outcome: One entry for each recorded and exported turn.</para>
    /// <para>Exceptions: A failure to resolve a turn reaches every case.</para>
    /// </remarks>
    private static readonly Lazy<PlayedCase[]> Played = new(() => [.. ReplayCases.All().Select(Play)]);

    /// <summary>Resolves the combat of one case with the seeded sources behind a source that remembers.</summary>
    /// <remarks>
    /// <para>Purpose: The combat runs on the state and orders of the turn, up to melee and then on the stream opened again, as a turn that paused for a battle does.</para>
    /// <para>When to use: By <see cref="Played"/>.</para>
    /// <para>Expected outcome: The ledger and the sources.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The case.</param>
    private static PlayedCase Play(ReplayCase replay)
    {
        var sources = new RememberingRandomSources(new SeededRandomSources());
        CertainDropFire certain = CertainDropFire.For(sources, replay.Result); // The reference's shots at a drop always hit, and the remembered draws stay the seeded ones.
        CombatLedger ledger = TurnCombat.ResolveToMelee(ElectronOriginMaps.For(replay.Map), replay.State, replay.Orders, certain);
        TurnCombat.ResumeMelee(ledger, TurnCombat.CombatSeed(replay.State), ledger.Dice.Drawn, BattleHexes(replay), certain);
        return new PlayedCase(replay, ledger, sources);
    }

    /// <summary>Reads the hex that a recorded turn left to a tactical battle.</summary>
    /// <remarks>
    /// <para>Purpose: Melee and siege leave that hex out, as the reference does when the battle is chosen.</para>
    /// <para>When to use: By <see cref="Play"/>.</para>
    /// <para>Expected outcome: A set with the hex, or an empty set when the turn has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The case.</param>
    private static HashSet<HexCell> BattleHexes(ReplayCase replay) =>
        replay.Result.TryGetProperty("battleHex", out JsonElement hex) && hex.ValueKind == JsonValueKind.String ? [HexCell.Parse(hex.GetString() ?? string.Empty)] : [];

    /// <summary>The head-on contacts and ferries end as in the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Compares each contact's seed and value in the order of the draws, and each ferry's unit and path, on every recorded and exported turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference, with 32 contacts (11, 10 and 11) and 126 ferries (31, 25 and 70) in all.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HeadOnContactsAndFerriesEndAsInTheReference()
    {
        List<string> differences = [];
        int contacts = 0;
        int ferries = 0;
        foreach ((ReplayCase replay, CombatLedger ledger, RememberingRandomSources sources) in Played.Value)
        {
            List<double> drawn = sources.Drawn(RandomPurpose.Combat);
            if (FirstDifferentDraw(replay, drawn) is { } draw)
            {
                differences.Add($"{replay.Label}: {draw}");
            }

            string[] wantedDraws = [.. replay.Result.GetProperty("headOnDraws").EnumerateArray().Select(row => $"{row[0].GetUInt32()}|{row[1].GetDouble().ToString("R", CultureInfo.InvariantCulture)}")];
            string[] gotDraws = [.. sources.Streams.Where(row => row.Stream.Purpose == RandomPurpose.HeadOnContact).Select(row => $"{row.Stream.Seed}|{row.Values[0].ToString("R", CultureInfo.InvariantCulture)}")];
            contacts += wantedDraws.Length;
            Compare(differences, replay, "head-on draws", wantedDraws, gotDraws);
            string[] wantedFerries = [.. replay.Result.GetProperty("ferries").EnumerateArray().Select(row => $"{row[0].GetString()}|{string.Join(",", row[1].EnumerateArray().Select(cell => cell.GetString()))}")];
            string[] gotFerries = [.. ledger.Ferries.Select(move => $"{move.Unit}|{string.Join(",", move.Path)}")];
            ferries += wantedFerries.Length;
            Compare(differences, replay, "ferries", wantedFerries, gotFerries);
        }

        Assert.Equal(32, contacts);
        Assert.Equal(126, ferries);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(4)));
    }

    /// <summary>Finds the first draw that differs from the recorded ones.</summary>
    /// <remarks>
    /// <para>Purpose: The values drawn so far must be the start of the recorded list, and the result names the first one that is not.</para>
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
        foreach ((ReplayCase replay, CombatLedger ledger, RememberingRandomSources sources) in Played.Value)
        {
            List<double> drawn = sources.Drawn(RandomPurpose.Combat);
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

            int fromMissiles = ledger.Launches.Sum(launch => (launch.UrbanDestroyed > 0 ? 1 : 0) + (launch.AirportsDestroyed > 0 ? 1 : 0) + (launch.SeaportsDestroyed > 0 ? 1 : 0));
            string[] wantedDestroyed = [.. replay.Result.GetProperty("destroyed").EnumerateArray().Take(fromMissiles).Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetInt32()}|{row[3].GetInt32()}")];
            string[] gotDestroyed = [.. ledger.InfrastructureLosses.Take(fromMissiles).Select(loss => $"{loss.Cell}|{TargetName(loss.Type)}|{loss.Cells}|{loss.AirUnits}")];
            if (!wantedDestroyed.SequenceEqual(gotDestroyed, StringComparer.Ordinal))
            {
                differences.Add($"{replay.Label}: destroyed [{string.Join("; ", wantedDestroyed)}] and not [{string.Join("; ", gotDestroyed)}]");
            }
        }

        Assert.Equal([12, 25, 97], launches);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(4)));
    }

    /// <summary>Every air strike of the reference is carried out with the same dice and the same losses, except for the shots of a defender that a strike destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the whole list of air dice, the whole list of strike losses and every infrastructure row. Drops are in them too, because they share the phase. The reference gave a defender that the strike had just destroyed no acclimation tags, so five of its anti-air shots needed a number 3 lower than the port's, and one of them missed where the port's now hits. The list names those rows and is checked both ways.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 548 air dice in all, and no row missing, extra or different, apart from the five shots and the one loss that follows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirStrikesHitAsInTheReference()
    {
        List<string> differences = [];
        int dice = 0;
        foreach ((ReplayCase replay, CombatLedger ledger, RememberingRandomSources sources) in Played.Value)
        {
            List<double> drawn = sources.Drawn(RandomPurpose.Combat);
            if (FirstDifferentDraw(replay, drawn) is { } draw)
            {
                differences.Add($"{replay.Label}: {draw}");
            }

            dice += ledger.AirDice.Count;
            CompareEvery(differences, replay, "air dice", RecordedDice(replay, 0), [.. ledger.AirDice.Select(roll => DiceText(replay, roll))]);
            string[] losses = [.. ledger.Losses.Where(loss => loss.Cause is LossCause.AirStrike or LossCause.AntiAir or LossCause.AirBaseLost or LossCause.DropLost).Select(loss => $"{loss.Unit}|{NameOf(replay, loss.Owner)}|{loss.Cell}")];
            string[] wantedLosses = [.. replay.Result.GetProperty("strikeLosses").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}")];
            CompareEvery(differences, replay, "losses", wantedLosses, losses);
            string[] destroyed = [.. ledger.InfrastructureLosses.Select(loss => $"{loss.Cell}|{TargetName(loss.Type)}|{loss.Cells}|{loss.AirUnits}")];
            string[] wantedDestroyed = [.. replay.Result.GetProperty("destroyed").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetInt32()}|{row[3].GetInt32()}")];
            CompareEvery(differences, replay, "destroyed", wantedDestroyed, destroyed);
        }

        Assert.Equal(548, dice);
        const string Bug = "a defender that a strike just destroyed keeps its weather tags";
        NamedDifferences.Check(
            differences,
            new NamedDifference(Bug, "fog-off turn 3: air dice row 1: port antiAir|opponent3|armor|12|16|812d7ffffffffff, reference antiAir|opponent3|armor|9|16|812d7ffffffffff"),
            new NamedDifference(Bug, "fog-off turn 7: air dice row 6: port antiAir|opponent4|armor|10|6|81677ffffffffff, reference antiAir|opponent4|armor|7|6|81677ffffffffff"),
            new NamedDifference(Bug, "fog-on turn 3: air dice row 1: port antiAir|opponent2|armor|12|12|812d7ffffffffff, reference antiAir|opponent2|armor|9|12|812d7ffffffffff"),
            new NamedDifference(Bug, "fog-on turn 3: losses: port has a1-a1|opponent|812d7ffffffffff, reference has not"),
            new NamedDifference(Bug, "fog-on turn 4: air dice row 2: port antiAir|opponent2|armor|12|15|812d7ffffffffff, reference antiAir|opponent2|armor|9|15|812d7ffffffffff"),
            new NamedDifference(Bug, "exported 6 (seed 1006, global): air dice row 1: port antiAir|human|armor|12|16|81593ffffffffff, reference antiAir|human|armor|9|16|81593ffffffffff"));
    }

    /// <summary>Every air drop of the reference lands or is shot down in the same way.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the drop rows: the unit, the target, whether it was shot down, and the infantry aboard. The dice and losses are in <see cref="AirStrikesHitAsInTheReference"/>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 3 recorded and 158 exported drops, 74 of them shot down, all equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirDropsLandAsInTheReference()
    {
        List<string> differences = [];
        int[] counts = [0, 0];
        foreach ((ReplayCase replay, CombatLedger ledger, RememberingRandomSources sources) in Played.Value)
        {
            List<double> drawn = sources.Drawn(RandomPurpose.Combat);
            if (FirstDifferentDraw(replay, drawn) is { } draw)
            {
                differences.Add($"{replay.Label}: {draw}");
            }

            counts[0] += ledger.Drops.Count;
            counts[1] += ledger.Drops.Count(drop => !drop.ReturnsToBase);
            Compare(differences, replay, "drops", [.. replay.Result.GetProperty("drops").EnumerateArray().Select(row => $"{row[0].GetString()}>{row[1].GetString()} {row[2].GetInt32()} [{(row[3].ValueKind == JsonValueKind.Null ? string.Empty : string.Join(",", row[3].EnumerateArray().Select(unit => unit.GetString())))}]")],
                [.. ledger.Drops.Select(drop => $"{drop.Unit}>{drop.Target} {(drop.ReturnsToBase ? 1 : 0)} [{string.Join(",", drop.Infantry)}]")]);
        }

        Assert.Equal([161, 74], counts);
        Assert.Equal(74, ReplayCases.All().Sum(replay => CertainDropFire.IndicesOf(replay.Result).Count));
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(4)));
    }

    /// <summary>Every ranged attack and return fire of the reference ends with the same dice and losses.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the ranged dice and the ranged losses in order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal on all turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RangedFireEndsAsInTheReference()
    {
        List<string> differences = [];
        foreach ((ReplayCase replay, CombatLedger ledger, RememberingRandomSources sources) in Played.Value)
        {
            List<double> drawn = sources.Drawn(RandomPurpose.Combat);
            if (FirstDifferentDraw(replay, drawn) is { } draw)
            {
                differences.Add($"{replay.Label}: {draw}");
            }

            Compare(differences, replay, "ranged dice", RecordedDice(replay, 1),
                [.. ledger.RangedDice.Select(roll => DiceText(replay, roll))]);
            Compare(differences, replay, "ranged losses", [.. replay.Result.GetProperty("rangedLosses").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}")],
                [.. ledger.Losses.Where(loss => loss.Cause is LossCause.RangedAttack or LossCause.ReturnFire).Select(loss => $"{loss.Unit}|{NameOf(replay, loss.Owner)}|{loss.Cell}")]);
        }

        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(4)));
    }

    /// <summary>Melee and sieges end as in the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the melee dice, the losses of melee and the reports of lost fortifications on every recorded and exported turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference, with 56 attack and 60 defense dice in the first recording, 50 and 58 in the second, and 573 and 712 in the exported turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MeleeEndsAsInTheReference()
    {
        List<string> differences = [];
        int[] dice = [0, 0, 0];
        foreach ((ReplayCase replay, CombatLedger ledger, RememberingRandomSources sources) in Played.Value)
        {
            List<double> drawn = sources.Drawn(RandomPurpose.Combat);
            if (FirstDifferentDraw(replay, drawn) is { } draw)
            {
                differences.Add($"{replay.Label}: {draw}");
            }

            dice[replay.Label.StartsWith("fog-off", StringComparison.Ordinal) ? 0 : replay.Label.StartsWith("fog-on", StringComparison.Ordinal) ? 1 : 2] += ledger.MeleeDice.Count;
            Compare(differences, replay, "melee dice", RecordedDice(replay, 2),
                [.. ledger.MeleeDice.Select(roll => DiceText(replay, roll))]);
            Compare(differences, replay, "melee losses", [.. replay.Result.GetProperty("meleeLosses").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}")],
                [.. ledger.Losses.Where(loss => loss.Cause is LossCause.Melee).Select(loss => $"{loss.Unit}|{NameOf(replay, loss.Owner)}|{loss.Cell}")]);
            Compare(differences, replay, "fortification losses", [.. replay.Result.GetProperty("fortificationLosses").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetInt32()}|{row[3].GetInt32()}")],
                [.. FortificationCombat.Reports(ledger).Select(report => $"{report.Cell}|{(report.Owner is { } owner ? NameOf(replay, owner) : "-")}|{report.Lost}|{report.Remaining}")]);
        }

        Assert.Equal([56 + 60, 50 + 58, 573 + 712], dice);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(4)));
    }

    /// <summary>The combat stream gives exactly the recorded draws.</summary>
    /// <remarks>
    /// <para>Purpose: With every step ported, the stream must end where the recording ends, with none left and none extra.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal draws on every turn, and 1387, 1388 and 5994 in total.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryDrawIsTheRecordedOne()
    {
        List<string> differences = [];
        int[] totals = [0, 0, 0];
        foreach ((ReplayCase replay, _, RememberingRandomSources sources) in Played.Value)
        {
            List<double> drawn = sources.Drawn(RandomPurpose.Combat);
            if (FirstDifferentDraw(replay, drawn) is { } draw)
            {
                differences.Add($"{replay.Label}: {draw}");
            }

            int recorded = replay.Result.GetProperty("combatDraws").GetArrayLength();
            if (recorded != drawn.Count)
            {
                differences.Add($"{replay.Label}: {drawn.Count} draws and not {recorded}");
            }

            totals[replay.Label.StartsWith("fog-off", StringComparison.Ordinal) ? 0 : replay.Label.StartsWith("fog-on", StringComparison.Ordinal) ? 1 : 2] += drawn.Count;
        }

        Assert.Equal([1387, 1388, 5994], totals);
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(4)));
    }

    /// <summary>Adds a difference when two lists differ.</summary>
    /// <remarks>
    /// <para>Purpose: Names the first row that differs.</para>
    /// <para>When to use: By the cases above.</para>
    /// <para>Expected outcome: Nothing added when the lists are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">The list of differences.</param>
    /// <param name="replay">The case.</param>
    /// <param name="label">What is compared.</param>
    /// <param name="wanted">The recorded rows.</param>
    /// <param name="got">The rows of the port.</param>
    private static void Compare(List<string> differences, ReplayCase replay, string label, string[] wanted, string[] got)
    {
        for (int index = 0; index < Math.Max(wanted.Length, got.Length); index++)
        {
            string left = index < wanted.Length ? wanted[index] : "(none)";
            string right = index < got.Length ? got[index] : "(none)";
            if (!string.Equals(left, right, StringComparison.Ordinal))
            {
                differences.Add($"{replay.Label}: {label} row {index} is {right} and not {left}");
                return;
            }
        }
    }

    /// <summary>Adds every difference between two lists, whole.</summary>
    /// <remarks>
    /// <para>Purpose: Lists each row that differs with both values, so that a list of differences that a fix explains can name it. Lists of the same length are compared row by row, and others by the rows that only one of them holds.</para>
    /// <para>When to use: By the cases that name the differences that a corrected bug causes.</para>
    /// <para>Expected outcome: Nothing added when the lists are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">The list of differences.</param>
    /// <param name="replay">The case.</param>
    /// <param name="label">What is compared.</param>
    /// <param name="wanted">The recorded rows.</param>
    /// <param name="got">The rows of the port.</param>
    private static void CompareEvery(List<string> differences, ReplayCase replay, string label, string[] wanted, string[] got)
    {
        if (wanted.Length == got.Length)
        {
            for (int index = 0; index < wanted.Length; index++)
            {
                if (!string.Equals(wanted[index], got[index], StringComparison.Ordinal))
                {
                    differences.Add($"{replay.Label}: {label} row {index}: port {got[index]}, reference {wanted[index]}");
                }
            }

            return;
        }

        differences.AddRange(got.Except(wanted, StringComparer.Ordinal).Select(row => $"{replay.Label}: {label}: port has {row}, reference has not"));
        differences.AddRange(wanted.Except(got, StringComparer.Ordinal).Select(row => $"{replay.Label}: {label}: reference has {row}, port has not"));
    }

    /// <summary>Gives the name a file uses for an owner.</summary>
    /// <remarks>
    /// <para>Purpose: The files write human, opponent and neutral.</para>
    /// <para>When to use: By the cases that compare rows with owners.</para>
    /// <para>Expected outcome: The name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The case.</param>
    /// <param name="owner">The owner.</param>
    private static string NameOf(ReplayCase replay, Owner owner) =>
        owner == Owner.Neutral ? "neutral" : replay.Names[replay.State.Seats.ToList().FindIndex(seat => Owner.Of(seat.Id) == owner)];

    /// <summary>Writes the recorded dice of one phase as text, in the form of <see cref="DiceText"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Compares dice as strings.</para>
    /// <para>When to use: By the dice cases.</para>
    /// <para>Expected outcome: One row for each die, in the recorded order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The case.</param>
    /// <param name="phase">0 for the air phase, 1 for ranged fire and 2 for melee.</param>
    private static string[] RecordedDice(ReplayCase replay, int phase) =>
        [.. replay.Result.GetProperty("dice")[phase].EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString() ?? "-"}|{row[2].GetString()}|{row[3].GetInt32()}|{Math.Max(1.0, row[4].GetDouble()).ToString("R", CultureInfo.InvariantCulture)}|{row[5].GetString()}")];

    /// <summary>Writes a die as text, in the form the files use.</summary>
    /// <remarks>
    /// <para>Purpose: Compares dice as strings.</para>
    /// <para>When to use: By the dice cases.</para>
    /// <para>Expected outcome: Kind, owner, type, threshold, face and hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="replay">The case.</param>
    /// <param name="roll">The die.</param>
    private static string DiceText(ReplayCase replay, DieRoll roll)
    {
        string kind = roll.Kind switch
        {
            DieRollKind.AirStrike => "airStrike",
            DieRollKind.AntiAir => "antiAir",
            DieRollKind.CounterFire => "infrastructureCounterFire",
            DieRollKind.Ranged => "ranged",
            DieRollKind.ReturnFire => "returnFire",
            DieRollKind.Melee => "meleeAttack",
            DieRollKind.MeleeDefense => "meleeDefense",
            _ => "meleeDefense",
        };
        string type = roll.Defense is { } defense ? TargetName(defense) : roll.Unit?.ToString().ToLowerInvariant() ?? "-";
        return $"{kind}|{(roll.Owner is { } owner ? NameOf(replay, owner) : "-")}|{type}|{roll.Threshold}|{roll.Face.ToString("R", CultureInfo.InvariantCulture)}|{roll.Cell}";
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
