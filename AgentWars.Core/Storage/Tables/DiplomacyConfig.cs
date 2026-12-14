using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The config keys of the match options for messages and agreements.</summary>
/// <remarks>
/// <para>Purpose: Stores <c>ai_messages</c> (<c>1</c> or <c>0</c>), <c>side_agreement_options</c> (the reference's JSON) and the two new keys <c>knocked_out_messages</c> and <c>reveal_direct_messages</c> (<c>1</c> or <c>0</c>).</para>
/// <para>When to use: Listed in <see cref="ConfigGroups.All"/>.</para>
/// <para>Expected outcome: All four keys are written. A missing <c>ai_messages</c> reads as on, a missing or unreadable allowance as unlimited, as in the reference, and a missing new key as off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class DiplomacyConfig : IConfigGroup
{
    /// <summary>The key of AI messages.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the frozen name in one place.</para>
    /// <para>When to use: When the option is written or read.</para>
    /// <para>Expected outcome: The text <c>ai_messages</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string AiMessagesKey = "ai_messages";

    /// <summary>The key of agreement options.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the frozen name in one place.</para>
    /// <para>When to use: When the option is written or read.</para>
    /// <para>Expected outcome: The text <c>side_agreement_options</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string AgreementOptionsKey = "side_agreement_options";

    /// <summary>The key of the allowance for knocked-out players to write.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the frozen name in one place.</para>
    /// <para>When to use: When the option is written or read.</para>
    /// <para>Expected outcome: The text <c>knocked_out_messages</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string KnockedOutKey = "knocked_out_messages";

    /// <summary>The key of the choice to reveal direct messages at the end.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the frozen name in one place.</para>
    /// <para>When to use: When the option is written or read.</para>
    /// <para>Expected outcome: The text <c>reveal_direct_messages</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string RevealKey = "reveal_direct_messages";

    /// <summary>Lists the keys of the options.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the options of the match.</para>
    /// <para>When to use: By <see cref="Tables.GameConfigTable"/>.</para>
    /// <para>Expected outcome: Four keys.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        DiplomacySettings settings = state.Settings.Diplomacy;
        yield return new(AiMessagesKey, ConfigValues.Text(settings.AiMessages));
        yield return new(AgreementOptionsKey, AgreementOptionsText.ToStored(settings.Agreements));
        yield return new(KnockedOutKey, ConfigValues.Text(settings.KnockedOutMayMessage));
        yield return new(RevealKey, ConfigValues.Text(settings.RevealDirectMessages));
    }

    /// <summary>Reads the options into the state.</summary>
    /// <remarks>
    /// <para>Purpose: Restores the options and falls back as the reference does for a missing or damaged value.</para>
    /// <para>When to use: By <see cref="Tables.GameConfigTable"/>.</para>
    /// <para>Expected outcome: The state with its diplomacy settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="values">Every key.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(state);
        var settings = new DiplomacySettings
        {
            AiMessages = AiMessagesSetting.FromStored(values.GetValueOrDefault(AiMessagesKey)),
            Agreements = AgreementOptionsText.FromStored(values.GetValueOrDefault(AgreementOptionsKey)),
            KnockedOutMayMessage = values.GetValueOrDefault(KnockedOutKey) == "1",
            RevealDirectMessages = values.GetValueOrDefault(RevealKey) == "1",
        };
        return state with { Settings = state.Settings with { Diplomacy = settings } };
    }
}
