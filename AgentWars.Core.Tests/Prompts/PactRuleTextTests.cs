using System.Text.Json.Nodes;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Tests.Prompts;

/// <summary>Tests the pact sentences of the campaign and operation rules, and the agreement decisions of the answer.</summary>
/// <remarks>
/// <para>Purpose: Ports the message and agreement cases of the reference's campaign, operation, envelope and schema text tests.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The sentences appear only while agreements are in play and a pact kind is offered, and the field appears in the contract and the schema only while decisions are allowed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PactRuleTextTests
{
    /// <summary>Builds gates with the given pact kinds.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests a gate set without a match.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: Gates with the talk stage on and every mode of all.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="agreements">Whether agreements are in play.</param>
    /// <param name="pacts">The pact kinds that the match offers.</param>
    private static TalkGates Gates(bool agreements, params AgreementKind[] pacts) => new()
    {
        TalkEnabled = true,
        Mode = SideMessageMode.All,
        AgreementsEnabled = agreements,
        Kinds = [.. AgreementNames.Kinds],
        PactKinds = [.. pacts],
        PromisesAllowed = agreements,
        Partners = [new SeatId(2)],
    };

    /// <summary>The campaign rule names the pact kinds that the match offers.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the condition of the pact sentences of the campaign rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both kinds are named with "or"; no sentence appears without agreements or without a pact kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCampaignRuleNamesThePactKinds()
    {
        string both = CampaignRuleText.Build(true, Gates(true, AgreementKind.NonAggression, AgreementKind.CeasefireInPlace));
        Assert.Contains("a side you have an active non_aggression or ceasefire_in_place agreement with, and it drops a target it picked itself once you record one with that city's holder. To attack such a side, name its city in \"campaignTarget\".", both, StringComparison.Ordinal);
        Assert.DoesNotContain("agreement", CampaignRuleText.Build(true, Gates(false)), StringComparison.Ordinal);
        Assert.DoesNotContain("agreement", CampaignRuleText.Build(true, Gates(true)), StringComparison.Ordinal);
        Assert.DoesNotContain("agreement", CampaignRuleText.Build(true), StringComparison.Ordinal);
    }

    /// <summary>The operation rule says the engine never launches a row against a pact partner.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the sentence and its place right after the land row sentence.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The sentence follows "It never launches a land row." and is missing without a pact kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOperationRuleNamesThePactKinds()
    {
        string text = OperationRuleText.Build(true, true, Gates(true, AgreementKind.NonAggression));
        Assert.Contains("It never launches a land row. It never launches a row against a city held by a side you have an active non_aggression agreement with; launch that row yourself to attack that side.", text, StringComparison.Ordinal);
        Assert.DoesNotContain("never launches a row against", OperationRuleText.Build(true, true, Gates(true)), StringComparison.Ordinal);
    }

    /// <summary>The agreement decisions field is in the contract and the schema only while allowed.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the gate of the field, its place before the hold fire field, and its schema.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The field is listed after the posture field when the gate is on, and the schema requires its id and decision.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheDecisionsFieldFollowsItsGate()
    {
        EnvelopeGates off = new(false, false, false) { IncludePosture = true };
        EnvelopeGates on = off with { IncludeAgreementDecisions = true };
        Assert.DoesNotContain("agreementDecisions", EnvelopeContract.Fields(off));
        List<string> fields = [.. EnvelopeContract.Fields(on)];
        Assert.True(fields.IndexOf("posture") < fields.IndexOf("agreementDecisions"));
        Assert.True(fields.IndexOf("agreementDecisions") < fields.IndexOf("holdAutomaticFireAgainst"));
        string schema = AnswerSchema.ResponseFormat(on).ToJsonString();
        Assert.Contains("\"agreementDecisions\":{\"type\":\"array\"", schema, StringComparison.Ordinal);
        Assert.Contains("\"required\":[\"id\",\"decision\"]", schema, StringComparison.Ordinal);
        Assert.Contains("\"enum\":[\"keep\",\"break\"]", schema, StringComparison.Ordinal);
        Assert.DoesNotContain("agreementDecisions", AnswerSchema.ResponseFormat(off).ToJsonString(), StringComparison.Ordinal);
    }
}
