using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Players;

/// <summary>Works out what the banners are told from the Players feed.</summary>
/// <remarks>
/// <para>Purpose: The screen holds no rule, so which seats count as dropped, whom the match waits for and what the banners are given is decided here and tested.</para>
/// <para>When to use: Each time the banner strip is refreshed in a match between computers.</para>
/// <para>Expected outcome: A <see cref="MatchBannersInput"/>. A person who is away and whose seat no stand-in plays is a dropped player, unless the match waits for them already. This client's own seat is never named as dropped.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BannersFeed
{
    /// <summary>Builds the input of <see cref="MatchBanners"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the feed with the connection, the clock and another player's battle.</para>
    /// <para>When to use: By the strip, each frame that a fact changed.</para>
    /// <para>Expected outcome: The names are the players' own names, else their side's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="feed">The Players feed.</param>
    /// <param name="connection">This client's connection.</param>
    /// <param name="clock">The clock that is shown, or null.</param>
    /// <param name="battle">Another player's battle, or null.</param>
    public static MatchBannersInput Of(PlayersFeed feed, BannerConnection connection, ClockInput? clock, BannerBattleInput? battle)
    {
        ArgumentNullException.ThrowIfNull(feed);
        ArgumentNullException.ThrowIfNull(connection);
        PlayersFeedPause pause = feed.Pause;
        ImmutableArray<string> waited = pause.Paused ? [.. pause.Seats.Select(seat => NameOf(feed, seat))] : [];
        ImmutableArray<string> dropped =
        [
            .. feed.Humans
                .Where(human => human.Presence == LobbyPresenceInput.Away && !human.StandIn && !human.KnockedOut && human.Seat != feed.Context.OwnSeat)
                .OrderBy(human => human.Seat)
                .Select(human => NameOf(feed, human.Seat)),
        ];
        ImmutableArray<string> open =
        [
            .. feed.Humans
                .Where(human => human.CanHandToAi)
                .OrderBy(human => human.Seat)
                .Select(human => feed.Seats.FirstOrDefault(seat => seat.Seat == human.Seat)?.SideName is { Length: > 0 } side ? side : $"seat {human.Seat}"),
        ];
        return new MatchBannersInput(connection, new BannerPause { Paused = pause.Paused, Cause = pause.Cause, WaitedNames = waited, QuestionOpen = pause.QuestionOpen, CanAnswer = pause.CanAnswer, ResumedAfterEmpty = pause.ResumedAfterEmpty, InBattle = feed.Context.InBattle }, dropped, clock, battle)
        {
            SeatWait = open.IsEmpty ? null : new BannerSeatWait(open, feed.Context.YouControl),
        };
    }

    private static string NameOf(PlayersFeed feed, int seat) => SeatNaming.Sentence(feed, seat);
}
