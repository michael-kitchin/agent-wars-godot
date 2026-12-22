namespace AgentWars.Core.Battles;

/// <summary>The value of the human battles option that holds until the host picks one.</summary>
/// <remarks>
/// <para>Purpose: The user decided that battles between players are offered at once when no AI seat plays, and only against AI otherwise. The lobby of a hosted match and its option row read the same rule from here.</para>
/// <para>When to use: While the host has not picked a value for the option in a lobby of a new match.</para>
/// <para>Expected outcome: <see cref="HumanBattles.Every"/> when every open seat is human, otherwise <see cref="HumanBattles.HumanAgainstAi"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HumanBattleDefault
{
    /// <summary>Gives the default for the seats of a lobby.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the rule.</para>
    /// <para>When to use: Each time the seats or the option are read.</para>
    /// <para>Expected outcome: The default value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="allSeatsHuman">Whether every open seat is a human seat.</param>
    public static HumanBattles For(bool allSeatsHuman) => allSeatsHuman ? HumanBattles.Every : HumanBattles.HumanAgainstAi;
}
