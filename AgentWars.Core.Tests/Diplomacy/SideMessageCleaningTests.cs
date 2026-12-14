using System.Text.Json.Nodes;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Replies;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks how message text and relationship scores are cleaned.</summary>
/// <remarks>
/// <para>Purpose: Checks how message text and relationship scores are cleaned.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The last two cases of <c>sideMessages.test.ts</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SideMessageCleaningTests
{
    /// <summary>Cleaning collapses whitespace, strips controls, and cuts at the limit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case of <c>sideMessages.test.ts</c> against the cleaner that propaganda already uses.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same texts as the reference, including the invisible marks, joined emoji and a cut that must not leave half a pair.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void CleaningCollapsesWhitespaceStripsControlsAndCutsAtTheLimit()
    {
        Assert.Equal("a b c", SideMessageText.Clean("a\n\n b\t c", 20));
        Assert.Equal("ab", SideMessageText.Clean("a\u0001b", 20));
        Assert.Equal(280, SideMessageText.Clean(new string('x', 285), 280).Length);
        Assert.Equal("no strikes", SideMessageText.Clean("no \u200B \u2060strikes", 40));
        Assert.Equal("read evil x abc", SideMessageText.Clean("read \u202Eevil\u202C \u2066x\u2069 a\u200Bb\u200Fc", 40));
        Assert.Equal("\U0001F468\u200D\U0001F469\u200D\U0001F467", SideMessageText.Clean("\U0001F468\u200D\U0001F469\u200D\U0001F467", 20));
        string kept = new string('a', 279) + "\U0001F600";
        Assert.Equal(kept, SideMessageText.Clean(kept, 280));
        string cut = SideMessageText.Clean(new string('a', 280) + "\U0001F600", 280);
        Assert.Equal(new string('a', 280), cut);
        Assert.DoesNotContain(cut, character => char.IsSurrogate(character));
    }

    /// <summary>A relationship score is a whole number from 0 to 4, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Numbers and numeric text from 0 to 4 are kept, and every other value is null.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ARelationshipScoreIsAWholeNumberFromZeroToFourOrNull()
    {
        Assert.Equal(0, RelationshipScores.Clean(JsonValue.Create(0)));
        Assert.Equal(4, RelationshipScores.Clean(JsonValue.Create(4)));
        Assert.Equal(3, RelationshipScores.Clean(JsonValue.Create("3")));
        Assert.Equal(2, RelationshipScores.Clean(JsonValue.Create(2.0)));
        Assert.Equal(3, RelationshipScores.Clean(JsonValue.Create(" 0x3 ")));
        JsonNode?[] bad = [JsonValue.Create(5), JsonValue.Create(-1), JsonValue.Create(2.5), JsonValue.Create("x"), JsonValue.Create(string.Empty), JsonValue.Create("  "), null, JsonValue.Create(true), JsonValue.Create("1e1")];
        Assert.All(bad, value => Assert.Null(RelationshipScores.Clean(value)));
    }

}
