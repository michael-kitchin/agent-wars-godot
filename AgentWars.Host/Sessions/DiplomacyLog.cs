using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.State;

namespace AgentWars.Host.Sessions;

/// <summary>Logs the options for messages and agreements, and how much has been said.</summary>
/// <remarks>
/// <para>Purpose: Lets someone who reads the console see how the match was set up and that its commanders talk, without any text of a message.</para>
/// <para>When to use: <see cref="Options"/> once when the match starts, and <see cref="Counts"/> after each resolved turn.</para>
/// <para>Expected outcome: One information line each. The lines hold names of options and counts only.</para>
/// <para>Exceptions: An argument null exception when the state is missing.</para>
/// </remarks>
internal static class DiplomacyLog
{
    /// <summary>Logs the eight options.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the settings the match started with.</para>
    /// <para>When to use: Once, at the start of the match.</para>
    /// <para>Expected outcome: One line with AI messages, the five allowances, the knocked-out option and the reveal option.</para>
    /// <para>Exceptions: An argument null exception when the state is missing.</para>
    /// </remarks>
    /// <param name="state">The state at the start.</param>
    public static void Options(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        DiplomacySettings settings = state.Settings.Diplomacy;
        GameLog.Info(
            "Messages: AI messages {0}, agreements {1}, knocked-out messages {2}, reveal direct {3}",
            settings.AiMessages ? "on" : "off",
            string.Join(", ", Enum.GetValues<AgreementKind>().Select(kind => $"{AgreementNames.Of(kind)}={AgreementNames.Of(settings.Agreements.For(kind))}")),
            settings.KnockedOutMayMessage ? "on" : "off",
            settings.RevealDirectMessages ? "on" : "off");
    }

    /// <summary>Logs how many messages, stances and agreements the match holds.</summary>
    /// <remarks>
    /// <para>Purpose: Shows that the commanders talk.</para>
    /// <para>When to use: After each resolved turn.</para>
    /// <para>Expected outcome: One line with three counts.</para>
    /// <para>Exceptions: An argument null exception when the state is missing.</para>
    /// </remarks>
    /// <param name="state">The state after the turn.</param>
    public static void Counts(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Info("Turn {0}: {1} messages, {2} stances, {3} agreements", state.TurnNumber, state.Diplomacy.Messages.Length, state.Diplomacy.Stances.Length, state.Diplomacy.Agreements.Length);
    }
}
