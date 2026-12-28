using AgentWars.Core.Replies;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Tests the log text that counts refused rows.</summary>
/// <remarks>
/// <para>Purpose: Proves that each cause gets its word and that nothing a model wrote can reach the log through a reason.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RefusalCountsTests
{
    /// <summary>Counts reasons of several causes.</summary>
    /// <remarks>
    /// <para>Purpose: The log should say why rows were refused.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The causes in a fixed order, each with its count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReasonsAreCountedByCause()
    {
        Assert.Equal(
            "memory 1, duplicate 2, unknown unit 1, out of range 1, too far 1, other 1",
            RefusalCounts.Text(["Infantry 1 -> 8f: Invalid distance", "Duplicate order for Infantry 1", "Duplicate ranged for Infantry 2", "Unit not found: x", "Ranged Armor 1 -> 8f: Target out of range", "Memory plan: too long", "Something else"]));
    }

    /// <summary>Counts a reason that quotes the model.</summary>
    /// <remarks>
    /// <para>Purpose: A model chooses its memory keys and can make up unit IDs.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The quoted words are not in the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NothingTheModelWroteIsInTheText()
    {
        string text = RefusalCounts.Text(["Memory secret-plan: too long", "Unit not found: secret-unit", "secret words"]);

        Assert.DoesNotContain("secret", text, StringComparison.Ordinal);
        Assert.Equal("memory 1, unknown unit 1, other 1", text);
    }

    /// <summary>Counts each kind of row by the texts that refuse it.</summary>
    /// <remarks>
    /// <para>Purpose: Boarding, air, missile, standing order and agreement rows each get their own word, so a reader of the log can tell, for one, whether a commander tried to move units by sea. A row kind wins over the causes that any row can have.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Each text under its kind, in the fixed order.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EachRowKindHasItsWord()
    {
        Assert.Equal(
            "agreement 1, air 4, missile 3, boarding 7, standing order 4, malformed 1, not yours 1, out of range 1, too far 1",
            RefusalCounts.Text([
                "agreementDecisions entry dropped: expected a positive integer id and a decision of keep or break.",
                "Air strike Air 1: Target out of range",
                "Ferry Air 2: no airport",
                "Air unit Air 3 cannot strike and drop in the same turn",
                "airStrikes entry dropped: expected an object.",
                "Duplicate missile launch for Missile 1",
                "Missiles cannot move.",
                "That target is more than 4 hexes from the missile.",
                "embark Infantry 1: requires navalUnitId",
                "disembark Infantry 2: destination 8f is not on this map",
                "transport_move Naval 1: requires navalUnitId and a destination hex code",
                "Embarkation requires a valid port.",
                "Only infantry and armor can board a carrier.",
                "That carrier has only 4 cargo slots.",
                "Duplicate embark for Infantry 3",
                "assign_order Infantry 4: March requires destination coordinates that resolve to an on-map cell.",
                "cancel_order Infantry 5: standing orders cannot be cancelled via tactical sub-unit ids this beat",
                "No standing order found for unit Infantry 6",
                "Patrol waypoint 2 is not a place on the operational map (expected a briefing hex code).",
                "ranged_attack Armor 1: requires exactly one of targetHexCode or targetUnitId",
                "Armor 2: A commander can order only its own side's units",
                "Tactical march Armor 3 -> 8f: out_of_range (no_progress)",
                "Armor 4: can move at most 2 hex(es)",
            ]));
    }

    /// <summary>Counts no reasons.</summary>
    /// <remarks>
    /// <para>Purpose: Most replies have no refused row.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The word none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoReasonsAreNone() => Assert.Equal("none", RefusalCounts.Text([]));
}
