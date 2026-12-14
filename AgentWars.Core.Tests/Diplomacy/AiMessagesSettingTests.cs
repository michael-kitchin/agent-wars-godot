using System.Text.Json;
using AgentWars.Core.Diplomacy;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks how the AI messages option is read from a request and from the match file.</summary>
/// <remarks>
/// <para>Purpose: Checks how the AI messages option is read from a request and from the match file.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The three cases of <c>aiMessagesSetting.test.ts</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AiMessagesSettingTests
{
    /// <summary>A start request with no value, or a non-boolean, stores on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of <c>aiMessagesSetting.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Missing and text values give true, and booleans are kept.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ARequestThatIsNotABooleanStoresOn()
    {
        Assert.True(AiMessagesSetting.ForRequest(null));
        Assert.True(AiMessagesSetting.ForRequest(Json("\"no\"")));
        Assert.True(AiMessagesSetting.ForRequest(Json("true")));
        Assert.False(AiMessagesSetting.ForRequest(Json("false")));
    }

    /// <summary>A stored 0 is off, a stored 1 is on, and anything else is on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only 0 turns the option off.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AStoredZeroIsOffAndAnythingElseIsOn()
    {
        Assert.False(AiMessagesSetting.FromStored("0"));
        Assert.True(AiMessagesSetting.FromStored("1"));
        Assert.True(AiMessagesSetting.FromStored(null));
        Assert.True(AiMessagesSetting.FromStored("x"));
    }

    /// <summary>Agreement dropdowns are enabled only when the dialog is editable and AI messages are on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every combination of the two flags.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheAgreementSelectsNeedAnEditableDialogAndAiMessages()
    {
        Assert.False(AiMessagesSetting.AgreementSelectsDisabled(true, true));
        Assert.True(AiMessagesSetting.AgreementSelectsDisabled(false, true));
        Assert.True(AiMessagesSetting.AgreementSelectsDisabled(true, false));
        Assert.True(AiMessagesSetting.AgreementSelectsDisabled(false, false));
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
