using System.Text.Json;
using AgentWars.Core.Diplomacy;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks how the agreement options are read from a request and from the match file.</summary>
/// <remarks>
/// <para>Purpose: Checks how the agreement options are read from a request and from the match file.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The six cases of <c>sideAgreementOptions.test.ts</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AgreementOptionsTextTests
{
    /// <summary>A mix of allowances.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the round-trip case something other than the default.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Each kind has a different allowance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly AgreementOptions Mixed = new(AgreementAllowance.Off, AgreementAllowance.Exclusive, AgreementAllowance.Limited, AgreementAllowance.Unlimited, AgreementAllowance.Exclusive);

    /// <summary>A request without options reads as default for every kind.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of <c>sideAgreementOptions.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every kind is limited.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ARequestWithoutOptionsReadsAsDefaultForEveryKind()
    {
        Assert.Equal(AgreementOptions.Default, AgreementOptionsText.ForRequest(null));
        Assert.Equal(AgreementAllowance.Limited, AgreementOptions.Default.NonAggression);
        Assert.All(AgreementNames.Kinds, kind => Assert.Equal(AgreementAllowance.Limited, AgreementOptions.Default.For(kind)));
    }

    /// <summary>A listed allowance is kept, and an unlisted or missing one reads as default.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A valid word is kept, and an unknown word and a missing kind are limited.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AListedAllowanceIsKeptAndAnUnlistedOneReadsAsDefault()
    {
        AgreementOptions read = AgreementOptionsText.ForRequest(Json("""{"non_aggression":"exclusive","joint_action":"sometimes"}"""));

        Assert.Equal(AgreementOptions.Default with { NonAggression = AgreementAllowance.Exclusive }, read);
    }

    /// <summary>Options written to storage are read back unchanged.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case, and checks the text of the row.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The round trip keeps every kind, and the row is the JSON of the reference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OptionsWrittenToStorageAreReadBackUnchanged()
    {
        Assert.Equal(Mixed, AgreementOptionsText.FromStored(AgreementOptionsText.ToStored(Mixed)));
        Assert.Equal("""{"non_aggression":"off","ceasefire_in_place":"exclusive","no_entry_zone":"limited","joint_action":"unlimited","information_sharing":"exclusive"}""", AgreementOptionsText.ToStored(Mixed));
    }

    /// <summary>A missing row or text that does not parse reads as unlimited.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both give every kind unlimited.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMissingRowOrTextThatDoesNotParseReadsAsUnlimited()
    {
        Assert.Equal(AgreementOptionsText.UnlimitedOptions, AgreementOptionsText.FromStored("not json"));
        Assert.Equal(AgreementOptionsText.UnlimitedOptions, AgreementOptionsText.FromStored(null));
        Assert.Equal(AgreementAllowance.Unlimited, AgreementOptionsText.UnlimitedOptions.NonAggression);
    }

    /// <summary>A row saved before the rename keeps its unlimited kinds.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The old word default reads as unlimited in a stored row and in a request.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ARowSavedBeforeTheRenameKeepsItsUnlimitedKinds()
    {
        string legacy = AgreementOptionsText.ToStored(Mixed).Replace("\"joint_action\":\"unlimited\"", "\"joint_action\":\"default\"", StringComparison.Ordinal).Replace("\"information_sharing\":\"exclusive\"", "\"information_sharing\":\"default\"", StringComparison.Ordinal);

        Assert.Equal(Mixed with { InformationSharing = AgreementAllowance.Unlimited }, AgreementOptionsText.FromStored(legacy));
        Assert.Equal(AgreementAllowance.Unlimited, AgreementOptionsText.ForRequest(Json("""{"non_aggression":"default"}""")).NonAggression);
    }

    /// <summary>The guard accepts only an object that names every kind.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sixth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An object that lacks a kind is refused, and a complete one is accepted.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheGuardAcceptsOnlyAnObjectThatNamesEveryKind()
    {
        Assert.False(AgreementOptionsText.IsOptions(Json("""{"non_aggression":"off","ceasefire_in_place":"off","no_entry_zone":"off","joint_action":"off"}""")));
        Assert.True(AgreementOptionsText.IsOptions(Json(AgreementOptionsText.ToStored(Mixed))));
        Assert.False(AgreementOptionsText.IsOptions(Json("[]")));
    }

    /// <summary>Parses a JSON value.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests a value that a request could carry.</para>
    /// <para>When to use: By the tests above.</para>
    /// <para>Expected outcome: The parsed element.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The JSON text.</param>
    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement.Clone();
}
