using AgentWars.Core.Bonuses;
using AgentWars.Core.Logging;
using AgentWars.Core.State;

namespace AgentWars.Core.Outcomes;

/// <summary>Changes the victory rule, the turn limit and the bonuses during a match.</summary>
/// <remarks>
/// <para>Purpose: The reference's options dialog may change these while a player plans a turn. They are read from the settings on every resolution, so the new values count from the resolution of the turn in progress.</para>
/// <para>When to use: When the host accepts a change that passed its checks.</para>
/// <para>Expected outcome: A state with the new rule, limit and four bonus levels, and with the size, the fog and the starting month as they were.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RuleOptionChange
{
    /// <summary>Applies a choice.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the victory settings and the bonus levels, and keeps the starting month, because the weather follows it.</para>
    /// <para>When to use: After the host checked the choice.</para>
    /// <para>Expected outcome: The state with the new settings.</para>
    /// <para>Exceptions: An argument null exception when a value is null.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="victory">The new victory settings.</param>
    /// <param name="levels">The new bonuses. Their starting month is ignored.</param>
    /// <returns>The new state.</returns>
    public static MatchState Apply(MatchState state, VictorySettings victory, MatchBonuses levels)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(victory);
        ArgumentNullException.ThrowIfNull(levels);
        GameLog.Debug("Changing the victory rule and the bonuses on turn {0}", state.TurnNumber);
        MatchBonuses kept = state.Settings.Bonuses with { Origin = levels.Origin, Terrain = levels.Terrain, Weather = levels.Weather, Tech = levels.Tech };
        return state with { Settings = state.Settings with { Victory = victory, Bonuses = kept } };
    }
}
