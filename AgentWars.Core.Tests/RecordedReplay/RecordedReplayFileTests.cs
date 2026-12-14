using System.Text.Json;
using System.Text.RegularExpressions;
using AgentWars.Core.Tests.RecordedReplay.Support;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.RecordedReplay;

/// <summary>Tests of the committed extract of the two recorded matches.</summary>
/// <remarks>
/// <para>Purpose: Checks the manifest, the number of turns, and that the files hold only game facts. It applies the rule of the exporter again, written in C#.</para>
/// <para>When to use: Part of the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class RecordedReplayFileTests
{
    /// <summary>The property names that the extract may hold.</summary>
    /// <remarks>
    /// <para>Purpose: The same list as the exporter's.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: A fixed set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HashSet<string> Names =
    [
        "args", "result", "turnNumber", "gameSize", "victory", "rule", "turnLimit", "fogOfWarEnabled", "gameOver", "winner", "gameEndReason", "gameMap", "id",
        "startMonth", "originBonusEnabled", "originBonusLevel", "terrainBonusEnabled", "terrainBonusLevel", "weatherBonusEnabled", "weatherBonusLevel",
        "techBonusEnabled", "techBonusLevel", "seats", "seatId", "seatOrder", "kind", "homeRegion", "outTurn", "outBy", "outReasons", "place", "units", "player",
        "h3Index", "displayOrder", "embarkedOnCarrierUnitId", "isMercenary", "origin", "birthSubdivisionCode", "birthCountryCode", "strategicControl", "controllerPlayerId",
        "strategicInfrastructure", "urbanHexCount", "airportCount", "seaportCount", "fortifiedCount", "missileLaunches", "unitId", "fromH3Index", "targetH3Index",
        "sightCues", "isNewContact", "airStrikeMoves", "returnsToBase", "airDropMoves", "infantryUnitIds", "rangedResolutionShotLines", "toH3Index", "lineStyle",
        "removedUnits", "missileStrikeRemovedUnits", "airStrikeRemovedUnits", "rangedRemovedUnits", "meleeRemovedUnits", "humanMoves", "aiMoves", "pathH3Indexes",
        "airStrikeDiceRolls", "rangedDiceRolls", "meleeDiceRolls", "unitType", "anchorH3Index", "face", "threshold", "infrastructureType",
        "controlLossLightningHexes", "airStrikeHexes", "airStrikeCasualtyHexes", "rangedCombatHexes", "rangedCasualtyHexes", "meleeCombatHexes",
        "meleeCasualtyHexes", "combatHexes", "casualtyHexes", "control", "infrastructure",
    ];

    /// <summary>The words that enum members may hold.</summary>
    /// <remarks>
    /// <para>Purpose: The same list as the exporter's, without the words of the extract's own arguments.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: A fixed set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HashSet<string> Words =
    [
        "strategic", "ai", "human", "small", "medium", "large", "last_side_standing", "most_city_hexes_at_turn_limit", "turn_limit", "mutual_elimination",
        "ended_by_human", "home_control", "no_city_hexes", "home_cities_destroyed", "low", "high", "ranged", "airStrike", "urban", "airport", "seaport",
        "infantry", "armor", "naval", "air", "missile", "antiAir", "infrastructureCounterFire", "returnFire", "meleeAttack", "meleeDefense", "neutral",
        "view", "resolution", "expected", "opponent", "opponent2", "opponent3", "opponent4", string.Empty, "global", "Antarctica", "Australia and New Zealand",
        "Caribbean", "Central America", "Central Asia", "Eastern Africa", "Eastern Asia", "Eastern Europe", "Melanesia", "Micronesia", "Middle Africa",
        "Northern Africa", "Northern America", "Northern Europe", "Polynesia", "Seven seas (open ocean)", "South America", "South-Eastern Asia",
        "Southern Africa", "Southern Asia", "Southern Europe", "Western Africa", "Western Asia", "Western Europe",
    ];

    /// <summary>The extracts hold the number of turns that were recorded.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the extract against a change of the exporter. The manifest's hash is checked when the file is read.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: 15 and 14 turns, with a view and an expected state for each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheExtractsHoldTheirTurns()
    {
        Assert.Equal(15, ReplayExtract.Lines("fog-off").Count(line => line.Text(0) == "expected"));
        Assert.Equal(14, ReplayExtract.Lines("fog-on").Count(line => line.Text(0) == "expected"));
        Assert.Equal(14, ReplayExtract.Lines("fog-off").Count(line => line.Text(0) == "resolution"));
        Assert.Equal(13, ReplayExtract.Lines("fog-on").Count(line => line.Text(0) == "resolution"));
    }

    /// <summary>The extracts hold only game facts.</summary>
    /// <remarks>
    /// <para>Purpose: No nickname, area name, country name, model name, prompt, reply or message may be in a file. Every property name must be on the list, and every string must be a hex, a unit ID, an area code, or one of the listed words.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Every line passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheExtractsHoldNoText()
    {
        foreach (string name in ReplayExtract.Names)
        {
            foreach (GoldenCase line in ReplayExtract.Lines(name))
            {
                Check(line.Args, name);
                Check(line.Answer, name);
            }
        }
    }

    /// <summary>Tells a hex from an area code and a unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the shape of a string that is not a listed word.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: True for an H3 index, a unit ID or an area code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The string.</param>
    private static bool IsShape(string text) => Shape().IsMatch(text);

    /// <summary>Matches an H3 index, a unit ID or an area code.</summary>
    /// <remarks>
    /// <para>Purpose: The three shapes of game facts.</para>
    /// <para>When to use: By <see cref="IsShape"/>.</para>
    /// <para>Expected outcome: A regular expression for the whole text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("^([0-9a-f]{15}|[ha][1-6]-[itnam][1-9][0-9]*|[A-Z]{2}(-[A-Z0-9]{1,3})?)$", RegexOptions.CultureInvariant)]
    private static partial Regex Shape();

    /// <summary>Checks a value and everything in it.</summary>
    /// <remarks>
    /// <para>Purpose: Fails with the file and the property, never the value.</para>
    /// <para>When to use: By <see cref="TheExtractsHoldNoText"/>.</para>
    /// <para>Expected outcome: Returns when every name and string is allowed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The value.</param>
    /// <param name="file">The file's name, for the message.</param>
    private static void Check(JsonElement value, string file)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (JsonProperty property in value.EnumerateObject())
                {
                    Assert.True(Names.Contains(property.Name), $"{file}: a property is not on the list.");
                    Check(property.Value, file);
                }

                break;
            case JsonValueKind.Array:
                foreach (JsonElement item in value.EnumerateArray())
                {
                    Check(item, file);
                }

                break;
            case JsonValueKind.String:
                string text = value.GetString()!;
                Assert.True(Words.Contains(text) || IsShape(text), $"{file}: a string is not a game fact.");
                break;
        }
    }
}
