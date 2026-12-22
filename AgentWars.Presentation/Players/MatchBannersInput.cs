using System.Collections.Immutable;

namespace AgentWars.Presentation.Players;

/// <summary>What the banners are made from.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="MatchBanners"/>.</para>
/// <para>When to use: Built by the client's adapter.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Connection">The connection.</param>
/// <param name="Pause">The pause.</param>
/// <param name="DroppedNames">The names of players that dropped and whose sides play standing orders.</param>
/// <param name="Clock">The running clock, or null.</param>
/// <param name="Battle">Another player's battle, or null.</param>
public sealed record MatchBannersInput(BannerConnection Connection, BannerPause Pause, ImmutableArray<string> DroppedNames, ClockInput? Clock, BannerBattleInput? Battle)
{
    /// <summary>The seats that a loaded match waits for, or null when it waits for none.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the strip say what a loaded match waits for, which no other banner does.</para>
    /// <para>When to use: Set by <see cref="BannersFeed"/> from the seats that the host flags for Give to AI.</para>
    /// <para>Expected outcome: Null unless some seat is flagged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BannerSeatWait? SeatWait { get; init; }
}
