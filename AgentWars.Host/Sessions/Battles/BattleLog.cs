using AgentWars.Core.Battles;
using AgentWars.Core.Logging;
using AgentWars.Core.State;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>Writes the log lines about battles.</summary>
/// <remarks>
/// <para>Purpose: Logs the options at the start and a short line after each battle, never a unit list.</para>
/// <para>When to use: At the start of a session and when a battle ends.</para>
/// <para>Expected outcome: One line each.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BattleLog
{
    /// <summary>Logs the battle options of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how the match was set up.</para>
    /// <para>When to use: When the session starts.</para>
    /// <para>Expected outcome: One line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    public static void Options(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        BattleSettings settings = state.Settings.Battles;
        GameLog.Info(
            "Battles: AI-only {0}, beat limit {1}, with humans {2}",
            AiOnlyBattleModes.ToStored(settings.AiOnly),
            settings.BeatLimit?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? AiOnlyBeatLimit.Unlimited,
            settings.WithHumans);
    }

    /// <summary>Logs the end of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Records the battle, its hex, its beats and why it ended.</para>
    /// <para>When to use: When a battle ends, with the battle as it stood.</para>
    /// <para>Expected outcome: One line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle as it stood at its end.</param>
    public static void Ended(Battle battle)
    {
        ArgumentNullException.ThrowIfNull(battle);
        GameLog.Info("Battle {0} on {1} ended after {2} beats: {3}", battle.Id, battle.Hex, battle.Beat - 1, battle.EndReason?.ToString() ?? "left");
    }
}
