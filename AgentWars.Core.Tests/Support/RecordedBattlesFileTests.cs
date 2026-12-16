using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AgentWars.Core.Tests.Support;

/// <summary>Checks that the recorded battle extracts read and hold the totals that the port's battle tests rely on.</summary>
/// <remarks>
/// <para>Purpose: Catches a damaged or regenerated extract before a battle test misreports, and keeps text that a person or a commander wrote out of it.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The totals that were checked when the extract was written, for both matches.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class RecordedBattlesFileTests
{
    /// <summary>Matches an H3 cell.</summary>
    /// <remarks>
    /// <para>Purpose: Names one of the kinds of string that an extract may hold.</para>
    /// <para>When to use: By <see cref="EveryStringIsAGameFact"/>.</para>
    /// <para>Expected outcome: A match for 15 lowercase hex digits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("^[0-9a-f]{15}$", RegexOptions.None, matchTimeoutMilliseconds: 60000)]
    private static partial Regex Cell();

    /// <summary>Matches a parent unit id, a sub-unit id or a battle id.</summary>
    /// <remarks>
    /// <para>Purpose: Names the id kinds that an extract may hold.</para>
    /// <para>When to use: By <see cref="EveryStringIsAGameFact"/>.</para>
    /// <para>Expected outcome: A match for <c>a3-i2</c>, <c>a3-i2-s1</c> and <c>tb-&lt;cell&gt;-&lt;number&gt;</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("^([ha][1-6]-[itnam][1-9][0-9]*(-s[1-9][0-9]*)?|tb-[0-9a-f]{15}-[0-9]+)$", RegexOptions.None, matchTimeoutMilliseconds: 60000)]
    private static partial Regex UnitOrBattleId();

    /// <summary>Matches a road or railway side string.</summary>
    /// <remarks>
    /// <para>Purpose: Names the side strings that an extract may hold.</para>
    /// <para>When to use: By <see cref="EveryStringIsAGameFact"/>.</para>
    /// <para>Expected outcome: A match for six of <c>0</c> and <c>1</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("^[01]{6}$", RegexOptions.None, matchTimeoutMilliseconds: 60000)]
    private static partial Regex Sides();

    /// <summary>The words that an extract may hold, apart from the patterns above.</summary>
    /// <remarks>
    /// <para>Purpose: Closes the list of seats, unit types, target types, terrain kinds, weather states, bonus levels, dice kinds, line styles, draw purposes, end reasons, AI-only modes and maps.</para>
    /// <para>When to use: By <see cref="EveryStringIsAGameFact"/>.</para>
    /// <para>Expected outcome: A set that holds no country name, nickname or free text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HashSet<string> Words = new(StringComparer.Ordinal)
    {
        "human", "opponent", "opponent2", "opponent3", "opponent4", "opponent5", "neutral",
        "infantry", "armor", "naval", "air", "missile", "units", "urban", "airport", "seaport",
        "water", "coastal", "wetlands", "plains", "forest", "mountain", "desert", "arctic", "land",
        "mild", "heat", "snow", "rain", "off", "low", "high",
        "ranged", "meleeAttack", "meleeDefense", "returnFire", "airStrike", "antiAir", "combat", "headOnContact", "battlePlacement",
        "elimination", "beat_limit", "quiet", "exit", "unknown", "balanced", "unbalanced", "random", "none", "global",
    };

    /// <summary>The totals of battles, beats, orders, dice and losses.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the counts that the battle tests replay against.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every total equals the one that was checked when the extract was written.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void HoldsTheRecordedBattles()
    {
        AssertTotals(RecordedBattles.FogOff(), [10, 111, 1081, 312, 5, 0, 17, 363, 110, 7, 104, 34, 521, 16150, 23, 219, 17]);
        AssertTotals(RecordedBattles.FogOn(), [10, 62, 549, 293, 6, 7, 9, 322, 8, 3, 94, 4, 341, 15460, 19, 211, 16]);
    }

    /// <summary>Counts every total of one extract and compares it with the expected list.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the counting in one place for both matches.</para>
    /// <para>When to use: By <see cref="HoldsTheRecordedBattles"/>.</para>
    /// <para>Expected outcome: The assertion passes when all totals match. The order is battles, beats, moves, ranged orders, air strikes, exit orders, the three kinds of dice (air strikes, ranged, melee), the three kinds of losses, the beat draws, the placement draws, destroyed infrastructure events, placed sub-units and destroyed parents.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    /// <param name="battles">The battles of one match.</param>
    /// <param name="expected">The expected totals.</param>
    private static void AssertTotals(IReadOnlyList<RecordedBattle> battles, int[] expected)
    {
        List<JsonElement> beats = [.. battles.SelectMany(battle => battle.Result.GetProperty("beats").EnumerateArray())];
        int Drafts(string list) => beats.Sum(beat => beat.GetProperty("drafts").EnumerateArray().Sum(draft => draft.GetProperty(list).GetArrayLength()));
        int Group(string name, int index) => beats.Sum(beat => beat.GetProperty(name)[index].GetArrayLength());
        int Values(IEnumerable<JsonElement> streams) => streams.Sum(stream => stream.GetProperty("values").GetArrayLength());
        int[] actual =
        [
            battles.Count, beats.Count,
            Drafts("moves"), Drafts("ranged"), Drafts("strikes"),
            beats.Sum(beat => beat.GetProperty("drafts").EnumerateArray().Count(draft => draft.GetProperty("exit").GetBoolean())),
            Group("dice", 0), Group("dice", 1), Group("dice", 2),
            Group("losses", 0), Group("losses", 1), Group("losses", 2),
            Values(beats.SelectMany(beat => beat.GetProperty("draws").EnumerateArray())),
            Values(battles.SelectMany(battle => battle.Result.GetProperty("start").GetProperty("draws").EnumerateArray())),
            beats.Sum(beat => beat.GetProperty("destroyed").GetArrayLength()),
            battles.Sum(battle => battle.Result.GetProperty("start").GetProperty("snapshot").GetProperty("subUnits").GetArrayLength()),
            battles.Sum(battle => battle.Result.GetProperty("end").GetProperty("destroyedParents").GetArrayLength()),
        ];
        Assert.Equal(expected, actual);
    }

    /// <summary>The end of each battle.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the end reasons, and that a battle which was still running when the match was saved is marked unknown.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Fog off has 8 eliminations, one beat limit and one battle with no beat. Fog on has 6 eliminations, 3 quiet battles and one battle with no beat.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EachBattleHoldsItsEndReason()
    {
        static Dictionary<string, int> Reasons(IReadOnlyList<RecordedBattle> battles) => battles
            .GroupBy(battle => battle.Result.GetProperty("end").GetProperty("reason").GetString()!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        Assert.Equal(new Dictionary<string, int>(StringComparer.Ordinal) { ["elimination"] = 8, ["beat_limit"] = 1, ["unknown"] = 1 }.OrderBy(pair => pair.Key, StringComparer.Ordinal), Reasons(RecordedBattles.FogOff()).OrderBy(pair => pair.Key, StringComparer.Ordinal));
        Assert.Equal(new Dictionary<string, int>(StringComparer.Ordinal) { ["elimination"] = 6, ["quiet"] = 3, ["unknown"] = 1 }.OrderBy(pair => pair.Key, StringComparer.Ordinal), Reasons(RecordedBattles.FogOn()).OrderBy(pair => pair.Key, StringComparer.Ordinal));
        Assert.All(RecordedBattles.FogOff().Concat(RecordedBattles.FogOn()), battle =>
            Assert.Equal(battle.Result.GetProperty("end").GetProperty("reason").GetString() == "unknown", battle.Result.GetProperty("beats").GetArrayLength() == 0));
    }

    /// <summary>The battles agree with the battle hexes of the recorded combat extract.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the two extracts describe the same matches. A battle begins at the start of the turn after the melee choice that picked its hex.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each battle's hex is the <c>battleHex</c> of the combat turn before its own. The only choice with no battle is the last one of the fog-off match, which the match ended before starting.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheBattlesAgreeWithTheCombatExtract()
    {
        Check(RecordedBattles.FogOff(), RecordedCombat.FogOff(), 1);
        Check(RecordedBattles.FogOn(), RecordedCombat.FogOn(), 0);

        static void Check(IReadOnlyList<RecordedBattle> battles, IReadOnlyList<RecordedCombatTurn> turns, int choicesWithNoBattle)
        {
            Dictionary<int, string> hexByTurn = turns.Where(turn => turn.Result.GetProperty("battleHex").ValueKind != JsonValueKind.Null)
                .ToDictionary(turn => turn.Turn, turn => turn.Result.GetProperty("battleHex").GetString()!);
            foreach (RecordedBattle battle in battles)
            {
                Assert.Equal(hexByTurn[battle.Turn - 1], battle.Result.GetProperty("start").GetProperty("snapshot").GetProperty("enclosingStrategicH3Index").GetString());
                Assert.Equal(battle.Turn, battle.Result.GetProperty("start").GetProperty("snapshot").GetProperty("strategicTurnNumber").GetInt32());
            }

            Assert.Equal(choicesWithNoBattle, hexByTurn.Count - battles.Count);
        }
    }

    /// <summary>The beats of a battle follow each other.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the beat numbers count up from 1, that each beat's snapshot says which beat it is, and that the next beat starts with the sub-units that the last one ended with.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every beat's <c>before</c> has the tactical turn of its number, and its <c>after</c> the next number. When a beat's <c>after</c> changes the sub-units, the next <c>before</c> holds the same ones.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheBeatsFollowEachOther()
    {
        foreach (RecordedBattle battle in RecordedBattles.FogOff().Concat(RecordedBattles.FogOn()))
        {
            JsonElement[] beats = [.. battle.Result.GetProperty("beats").EnumerateArray()];
            Assert.Equal(Enumerable.Range(1, beats.Length), beats.Select(beat => beat.GetProperty("beat").GetInt32()));
            foreach ((JsonElement beat, int index) in beats.Select((beat, index) => (beat, index)))
            {
                int number = beat.GetProperty("beat").GetInt32();
                Assert.Equal(number, beat.GetProperty("before").TryGetProperty("tacticalTurnNumber", out JsonElement turn) ? turn.GetInt32() : 1);
                Assert.Equal(number + 1, beat.GetProperty("after").GetProperty("tacticalTurnNumber").GetInt32());
                if (index + 1 < beats.Length)
                {
                    Assert.Equal(beat.GetProperty("after").GetProperty("subUnits").GetRawText(), beats[index + 1].GetProperty("before").GetProperty("subUnits").GetRawText());
                }
            }
        }
    }

    /// <summary>The extracts hold no text that names a person, a path or a model exchange.</summary>
    /// <remarks>
    /// <para>Purpose: The source matches hold prompts, replies, messages and nicknames, and none may reach the repository.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No backslash, at sign, link, or one of the forbidden words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheExtractsHoldNoForbiddenText()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "RecordedBattles");
        string[] forbidden = ["\\", "@", "http", "prompt", "message", "nickname", "apiKey", "Users", "strategy", "propaganda"];
        foreach (string file in Directory.GetFiles(folder, "*.gz"))
        {
            using var gzip = new System.IO.Compression.GZipStream(File.OpenRead(file), System.IO.Compression.CompressionMode.Decompress);
            using var buffer = new MemoryStream();
            gzip.CopyTo(buffer);
            string text = Encoding.UTF8.GetString(buffer.ToArray());
            foreach (string word in forbidden)
            {
                Assert.DoesNotContain(word, text, StringComparison.Ordinal);
            }
        }
    }

    /// <summary>Every string in the extracts is one of the allowed kinds.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that no country name, display name or other text reached the files, by checking each string against a closed list or a pattern, and never by its field name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each string is a cell, a unit, sub-unit or battle id, a word of the closed list, or a side string.</para>
    /// <para>Exceptions: An assertion failure that names the offending string's length and never its text.</para>
    /// </remarks>
    [Fact]
    public void EveryStringIsAGameFact()
    {
        foreach (RecordedBattle battle in RecordedBattles.FogOff().Concat(RecordedBattles.FogOn()))
        {
            Walk(battle.Match, battle.BattleId);
            Walk(battle.Result, battle.BattleId);
        }

        static void Walk(JsonElement value, string where)
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.Array:
                    foreach (JsonElement item in value.EnumerateArray())
                    {
                        Walk(item, where);
                    }

                    break;
                case JsonValueKind.Object:
                    foreach (JsonProperty property in value.EnumerateObject())
                    {
                        Walk(property.Value, where);
                    }

                    break;
                case JsonValueKind.String:
                    string text = value.GetString()!;
                    Assert.True(Cell().IsMatch(text) || UnitOrBattleId().IsMatch(text) || Sides().IsMatch(text) || Words.Contains(text),
                        $"{where}: a text of {text.Length} characters is not a game fact");
                    break;
            }
        }
    }
}
