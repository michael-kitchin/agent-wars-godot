using System.Text.Json;

namespace AgentWars.Core.Diplomacy;

/// <summary>Reads and writes the AI messages option.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>aiMessagesSetting.ts</c>: a request that gives no boolean stores on, and a stored value that is not 0 or 1 reads as on.</para>
/// <para>When to use: When a start request names the option, and when it is written to or read from the match file.</para>
/// <para>Expected outcome: A boolean.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AiMessagesSetting
{
    /// <summary>Reads the option from a start request.</summary>
    /// <remarks>
    /// <para>Purpose: A value that is missing or not a boolean means on.</para>
    /// <para>When to use: When a match is started or the options are changed.</para>
    /// <para>Expected outcome: The boolean, or true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The JSON value of the request, or null.</param>
    public static bool ForRequest(JsonElement? value) => value is { ValueKind: JsonValueKind.True or JsonValueKind.False } flag ? flag.GetBoolean() : DiplomacySettings.Default.AiMessages;

    /// <summary>Reads the option from the stored row.</summary>
    /// <remarks>
    /// <para>Purpose: Only the text 0 turns the option off.</para>
    /// <para>When to use: When the match file is read.</para>
    /// <para>Expected outcome: False for 0, and true for 1, anything else and a missing row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The stored text, or null when there is no row.</param>
    public static bool FromStored(string? raw) => !string.Equals(raw, "0", StringComparison.Ordinal);

    /// <summary>Tells whether the agreement choices are locked.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the rule that the agreement dropdowns of the options dialog are enabled only when the dialog can be edited and AI messages are on.</para>
    /// <para>When to use: When a client builds the options dialog.</para>
    /// <para>Expected outcome: True when the dialog is read-only or AI messages are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="editable">Whether the dialog can be edited.</param>
    /// <param name="aiMessages">Whether AI messages are on.</param>
    public static bool AgreementSelectsDisabled(bool editable, bool aiMessages) => !editable || !aiMessages;
}
