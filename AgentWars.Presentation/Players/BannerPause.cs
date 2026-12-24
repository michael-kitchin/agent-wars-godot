using System.Collections.Immutable;

namespace AgentWars.Presentation.Players;

/// <summary>The pause, as a banner needs it.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="MatchBanners"/> and <see cref="DropDialogModel"/>'s caller.</para>
/// <para>When to use: Built by the client's adapter.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record BannerPause
{
    /// <summary>Whether the match is paused.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether a pause banner is shown, and which names count as dropped and which as waited for.</para>
    /// <para>When to use: <see cref="BannersFeed.Of"/> sets it from <see cref="PlayersFeedPause"/>; <see cref="MatchBanners.Of"/> reads it.</para>
    /// <para>Expected outcome: True while the match plays no turn, beat or battle; false shows at most the notice that the match resumed after being empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Paused { get; init; }

    /// <summary>Why the match is paused.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a pause with nobody connected from showing the banners of a wait for players.</para>
    /// <para>When to use: <see cref="BannersFeed.Of"/> sets it from <see cref="PlayersFeedPause"/>; <see cref="MatchBanners.Of"/> shows a waiting, deciding or answer banner only for <see cref="PauseCauseInput.WaitingForSeats"/>.</para>
    /// <para>Expected outcome: <see cref="PauseCauseInput.None"/> until the host sends a pause.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PauseCauseInput Cause { get; init; }

    /// <summary>The names of the players that the match waits for.</summary>
    /// <remarks>
    /// <para>Purpose: Names the players in the pause banner's title, and keeps them out of the dropped-player banner.</para>
    /// <para>When to use: <see cref="BannersFeed.Of"/> sets it from the paused seats' names; <see cref="MatchBanners.Of"/> lists them with "and".</para>
    /// <para>Expected outcome: The names in seat order; empty when the match is not paused, which shows no waiting banner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> WaitedNames { get; init; }

    /// <summary>Whether somebody has yet to choose what the waited-for seats do.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses between the banner that asks for an answer, the one that says the host is deciding, and the plain waiting banner.</para>
    /// <para>When to use: <see cref="BannersFeed.Of"/> sets it from <see cref="PlayersFeedPause"/>; <see cref="MatchBanners.Of"/> reads it.</para>
    /// <para>Expected outcome: True shows the answer banner when <see cref="CanAnswer"/> is true and the host-deciding banner otherwise; false shows the waiting banner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool QuestionOpen { get; init; }

    /// <summary>Whether this client may answer for the waited-for seats or stop waiting.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the banner offers the Answer or Stop waiting button.</para>
    /// <para>When to use: <see cref="BannersFeed.Of"/> sets it from <see cref="PlayersFeedPause"/>; <see cref="MatchBanners.Of"/> reads it.</para>
    /// <para>Expected outcome: True offers the button; false shows the banner with no button and words it as the host's choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanAnswer { get; init; }

    /// <summary>Whether the match was paused while nobody was connected and this client is the first back.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the one-time notice that the host waited while the match was empty.</para>
    /// <para>When to use: <see cref="BannersFeed.Of"/> sets it from <see cref="PlayersFeedPause"/>; <see cref="MatchBanners.Of"/> reads it only when <see cref="Paused"/> is false.</para>
    /// <para>Expected outcome: True shows the paused-after-empty notice; false shows nothing for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ResumedAfterEmpty { get; init; }

    /// <summary>Whether a battle is on, so the pause banners say that the battle is paused.</summary>
    /// <remarks>
    /// <para>Purpose: Words the deciding, answer and waiting banners for a battle in place of the match.</para>
    /// <para>When to use: <see cref="BannersFeed.Of"/> sets it from the feed context's battle flag; <see cref="MatchBanners.Of"/> reads it.</para>
    /// <para>Expected outcome: True words the banners for a paused battle; false, the default, words them for the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool InBattle { get; init; }
}
