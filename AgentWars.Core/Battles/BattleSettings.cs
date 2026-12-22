namespace AgentWars.Core.Battles;

/// <summary>The options that decide whether and how battles are fought.</summary>
/// <remarks>
/// <para>Purpose: Keeps the three battle options of a match in one value: which AI-only battles are offered, how long an AI-only battle may last and which humans may fight.</para>
/// <para>When to use: In <see cref="State.MatchSettings.Battles"/>.</para>
/// <para>Expected outcome: <see cref="Off"/> for a new match, which leaves every hosted match as it is without battles. The client asks for battles of a human against AI sides itself when a person plays. The reference's own AI-only default is Balanced.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="AiOnly">Which AI-only battles are offered.</param>
/// <param name="BeatLimit">The most beats of an AI-only battle, or null for no limit.</param>
/// <param name="WithHumans">Which humans may fight.</param>
public sealed record BattleSettings(AiOnlyBattles AiOnly, int? BeatLimit, HumanBattles WithHumans)
{
    /// <summary>The most beats of a battle between two humans, or null for no limit.</summary>
    /// <remarks>
    /// <para>Purpose: A battle between two people ends only when a side is wiped out, a player exits or this limit is reached, and not after quiet beats.</para>
    /// <para>When to use: When the host decides whether a battle between two humans has ended.</para>
    /// <para>Expected outcome: <see cref="HumanBeatLimits.DefaultLimit"/> for a match that names none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? HumanBeatLimit { get; init; } = HumanBeatLimits.DefaultLimit;

    /// <summary>The settings of a new match: no battle.</summary>
    /// <remarks>
    /// <para>Purpose: The default of the console and the host, which have no player to answer an offer. The beat limit keeps the reference's default of 30, which counts only when AI-only battles are turned on.</para>
    /// <para>When to use: As the default of <see cref="State.MatchSettings.Battles"/>.</para>
    /// <para>Expected outcome: No AI-only battle, a limit of 30 and no human battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static BattleSettings Off { get; } = new(AiOnlyBattles.None, AiOnlyBeatLimit.DefaultLimit, HumanBattles.Off);
}
