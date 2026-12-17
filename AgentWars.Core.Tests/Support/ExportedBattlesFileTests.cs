using System.Text.Json;
using System.Text.RegularExpressions;

namespace AgentWars.Core.Tests.Support;

/// <summary>Checks that the exported battle files read and hold what the port's battle tests rely on.</summary>
/// <remarks>
/// <para>Purpose: Catches a damaged or regenerated export before a battle test misreports, and keeps secrets and paths out of the files.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The minimum sizes and the coverage that the export was written to give.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class ExportedBattlesFileTests
{
    /// <summary>Matches a drive path or a user folder in text.</summary>
    /// <remarks>
    /// <para>Purpose: Finds a machine path that must not be committed.</para>
    /// <para>When to use: By <see cref="NoFileHoldsASecretOrAPath"/>.</para>
    /// <para>Expected outcome: A match for <c>C:\</c>, <c>f:/</c> at a word start, or <c>/Users/</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"(?<![A-Za-z0-9])[A-Za-z]:[\\/]|/Users/", RegexOptions.None, matchTimeoutMilliseconds: 60000)]
    private static partial Regex MachinePath();

    /// <summary>Lists the file names that the manifest knows, in sorted order.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the five files the plan names are all there.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: beats, exits, moves, offers and starts.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheManifestNamesTheFiveFiles()
    {
        Assert.Equal(["beats", "exits", "moves", "offers", "starts"], new GoldenFile("ExportedBattles").ManifestNames().Order(StringComparer.Ordinal));
    }

    /// <summary>The starts cover the three maps, every level, the failures and each kind of side.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the size and the spread of the start cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: At least 60 starts on three maps, at least three failures, and snapshots for lead and opposing parties and for Neutral.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheStartsCoverMapsLevelsAndFailures()
    {
        IReadOnlyList<GoldenCase> starts = ExportedBattles.Starts();
        Assert.True(starts.Count >= 60);
        Assert.Equal(["global", "northern_america", "western_europe"], MapIds(starts));
        AssertEveryLevel(starts);
        Assert.True(starts.Count(entry => entry.Answer.GetProperty("failure").ValueKind == JsonValueKind.String) >= 3);
        IEnumerable<JsonElement> snapshots = starts.Select(entry => entry.Answer.GetProperty("snapshot")).Where(snapshot => snapshot.ValueKind == JsonValueKind.Object);
        Assert.Contains(snapshots, snapshot => snapshot.GetProperty("leadPartyId").ValueKind == JsonValueKind.String);
        Assert.Contains(snapshots, snapshot => snapshot.GetProperty("opposingPartyId").GetString() == "neutral");
        Assert.Contains(starts, entry => entry.Answer.GetProperty("draws").GetArrayLength() > 1);
        Assert.Contains(starts, entry => entry.Answer.GetProperty("skipped").GetInt32() > 0);
        string[] types = ["infantry", "armor", "naval", "air", "missile"];
        foreach (string type in types)
        {
            Assert.Contains(snapshots, snapshot => snapshot.GetProperty("subUnits").EnumerateArray().Any(row => row[3].GetString() == type));
        }

        Assert.True(ExportedBattles.Moves().Count >= 300);
    }

    /// <summary>The beats reach every end reason and use every order kind on every map.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the size and the coverage of the beat cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: At least 120 beats, AI-only endings by elimination, quiet, exit and beat limit, rows of every order list, a refused beat, a landed drop and a drop that was shot down.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheBeatsReachEveryEndAndEveryOrder()
    {
        IReadOnlyList<GoldenCase> beats = ExportedBattles.Beats();
        Assert.True(beats.Count >= 120);
        Assert.Equal(["global", "northern_america", "western_europe"], MapIds(beats));
        AssertEveryLevel(beats);
        string[] ends = [.. beats.Select(entry => entry.Answer.GetProperty("endReason")).Where(reason => reason.ValueKind == JsonValueKind.String)
            .Select(reason => reason.GetString() ?? string.Empty).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
        Assert.Equal(["beat_limit", "elimination", "exit", "quiet"], ends);
        string[] lists = ["movementOrders", "rangedAttacks", "airStrikes", "airDropOrders", "ferryOrders", "embarkOrders"];
        foreach (string list in lists)
        {
            Assert.Contains(beats, entry => OrderRows(entry).Any(draft => draft.GetProperty(list).GetArrayLength() > 0));
        }

        Assert.Contains(beats, entry => OrderRows(entry).Any(draft => draft.GetProperty("exitBattle").GetBoolean()));
        Assert.Contains(beats, entry => entry.Answer.GetProperty("failure").ValueKind == JsonValueKind.String);
        Assert.Contains(beats, entry => entry.Answer.GetProperty("drops").GetArrayLength() > 0);
        Assert.Contains(beats, entry => entry.Answer.GetProperty("drops").GetArrayLength() == 0 && OrderRows(entry).Any(draft => draft.GetProperty("airDropOrders").GetArrayLength() > 0));
        Assert.Contains(beats, entry => entry.Answer.GetProperty("draws").EnumerateArray().Any(stream => stream.GetProperty("purpose").GetString() == "headOnContact"));
        Assert.Contains(beats, entry => entry.Answer.GetProperty("fortificationLosses").GetArrayLength() > 0);
        Assert.Contains(beats, entry => entry.Answer.GetProperty("destroyedParents").GetArrayLength() > 0);
        Assert.Contains(beats, entry => entry.Answer.GetProperty("destroyedInfrastructure").GetArrayLength() > 0);
        Assert.Contains(beats, entry => entry.Args.GetArrayLength() > 0 && entry.Result is { } result && result.GetProperty("sweep").EnumerateObject().Any(side => side.Value.GetArrayLength() > 0));
        Assert.Contains(beats, entry => entry.Answer.GetProperty("edits").GetArrayLength() > 0);
        string[] kinds = ["airStrike", "antiAir", "ranged", "returnFire", "meleeAttack", "meleeDefense", "infrastructureCounterFire"];
        foreach (string kind in kinds)
        {
            Assert.Contains(beats, entry => entry.Answer.GetProperty("dice").EnumerateArray().Any(group => group.EnumerateArray().Any(roll => roll[0].GetString() == kind)));
        }
    }

    /// <summary>The exits cover each mode and the cases that remove parents.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the size and the spread of the exit cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: At least 12 exits in all three modes, with parents destroyed, parents kept at exactly half, and loss notes written.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheExitsCoverEveryModeAndScenario()
    {
        IReadOnlyList<GoldenCase> exits = ExportedBattles.Exits();
        Assert.True(exits.Count >= 12);
        Assert.Equal(["human", "plain", "twoParty"], exits.Select(entry => entry.Text(3)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
        Assert.Equal(["annihilated", "cut", "half", "overHalf", "plain", "played"], exits.Select(entry => entry.Text(4)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
        Assert.Contains(exits, entry => entry.Answer.GetProperty("destroyed").GetArrayLength() > 0);
        Assert.Contains(exits, entry => entry.Answer.GetProperty("notes").GetArrayLength() > 0);
        Assert.Contains(exits, entry => entry.Text(4) == "half" && entry.Answer.GetProperty("destroyed").GetArrayLength() == 0);
    }

    /// <summary>The offers pause, probe, resume with a skip and cover each AI-only choice.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the size and the spread of the offer cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: At least 40 turns, with pauses, fights and ignores, a resume that skips draws, a started battle and all four AI-only values.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheOffersPauseProbeAndResume()
    {
        IReadOnlyList<GoldenCase> offers = ExportedBattles.Offers();
        Assert.True(offers.Count >= 40);
        Assert.Equal(["global", "northern_america", "western_europe"], MapIds(offers));
        Assert.Contains(offers, entry => entry.Answer.GetProperty("awaiting").GetBoolean());
        Assert.Contains(offers, entry => !entry.Answer.GetProperty("awaiting").GetBoolean());
        Assert.Equal(["fight", "ignore", "none"], offers.Select(entry => entry.Text(2)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
        Assert.Equal(["balanced", "none", "random", "unbalanced"], offers.Select(entry => entry.Args[0].GetProperty("aiOnly").GetString() ?? string.Empty).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
        Assert.Contains(offers, entry => entry.Answer.GetProperty("resumeDraws").EnumerateArray().Any(stream => stream.GetProperty("skippedDraws").GetInt32() > 0));
        Assert.Contains(offers, entry => entry.Answer.GetProperty("firstDraws").EnumerateArray().Any(stream => stream.GetProperty("purpose").GetString() == "battlePlacement"));
        Assert.Contains(offers, entry => entry.Answer.GetProperty("start").ValueKind == JsonValueKind.Object);
        Assert.Contains(offers, entry => entry.Answer.GetProperty("chosen").ValueKind == JsonValueKind.String);
        Assert.Contains(offers, entry => entry.Args[0].GetProperty("fog").GetBoolean());
    }

    /// <summary>Searches every case for a key or a machine path.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps secrets and personal paths out of the committed export.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No case holds <c>sk-or-</c>, <c>openrouter_api_key</c>, a drive path or <c>/Users/</c>.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void NoFileHoldsASecretOrAPath()
    {
        IReadOnlyList<GoldenCase>[] files = [ExportedBattles.Starts(), ExportedBattles.Beats(), ExportedBattles.Exits(), ExportedBattles.Offers(), ExportedBattles.Moves()];
        foreach (GoldenCase entry in files.SelectMany(file => file))
        {
            string text = entry.Args.GetRawText() + entry.Answer.GetRawText();
            Assert.DoesNotContain("sk-or-", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("openrouter_api_key", text, StringComparison.OrdinalIgnoreCase);
            Assert.False(MachinePath().IsMatch(text), $"a machine path in {text[..Math.Min(80, text.Length)]}");
        }
    }

    /// <summary>Lists the map IDs of a file's cases, sorted.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the map check between the files.</para>
    /// <para>When to use: By the tests above.</para>
    /// <para>Expected outcome: The distinct map IDs in ordinal order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cases">The cases of one file.</param>
    private static string[] MapIds(IReadOnlyList<GoldenCase> cases) =>
        [.. cases.Select(entry => entry.Args[0].GetProperty("mapId").GetString() ?? string.Empty).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

    /// <summary>Asserts that each of the four bonus levels takes the values off, low and high somewhere in a file.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the level check between the files.</para>
    /// <para>When to use: By the tests above.</para>
    /// <para>Expected outcome: The origin, terrain, weather and tech levels each take all three values.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    /// <param name="cases">The cases of one file.</param>
    private static void AssertEveryLevel(IReadOnlyList<GoldenCase> cases)
    {
        for (int position = 0; position < 4; position++)
        {
            string[] seen = [.. cases.Select(entry => entry.Args[0].GetProperty("levels")[position].GetString() ?? string.Empty).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
            Assert.Equal(["high", "low", "off"], seen);
        }
    }

    /// <summary>Lists the drafts that a beat case gave its parties.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the walk over the orders between the checks.</para>
    /// <para>When to use: By <see cref="TheBeatsReachEveryEndAndEveryOrder"/>.</para>
    /// <para>Expected outcome: Every draft that is not null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">One beat case.</param>
    private static IEnumerable<JsonElement> OrderRows(GoldenCase entry) =>
        entry.Answer.GetProperty("orders").EnumerateObject().Select(side => side.Value).Where(value => value.ValueKind == JsonValueKind.Object);
}
