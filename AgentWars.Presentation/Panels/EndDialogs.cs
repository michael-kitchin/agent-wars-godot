using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Panels;

/// <summary>Decides and words the knocked-out dialog and the result screen's heading.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>knockoutDialogCopy.ts</c> and the rule that a match which ends in the same turn shows only its own dialog.</para>
/// <para>When to use: After each turn's playback, with the view that the playback leads to.</para>
/// <para>Expected outcome: The dialog to open and its words.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class EndDialogs
{
    /// <summary>The title of the knocked-out dialog.</summary>
    public const string KnockedOutTitle = "You're out";

    /// <summary>The sentence when no side won.</summary>
    public const string NoWinner = "No side won.";

    /// <summary>Decides which dialog to open.</summary>
    /// <remarks>
    /// <para>Purpose: A finished match always shows its own dialog, and only that one. A seat that has just been knocked out is told once.</para>
    /// <para>When to use: When a view is shown for good.</para>
    /// <para>Expected outcome: None while the match goes on and the seat is in it, or while observing.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null view.</para>
    /// </remarks>
    /// <param name="view">The view that is now shown.</param>
    /// <param name="viewer">The seat of this client, or null when observing.</param>
    public static EndDialog Which(MatchView view, SeatId? viewer)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (view.Result is not null)
        {
            return EndDialog.MatchOver;
        }

        return viewer is { } seat && view.Seats.Any(summary => summary.Id == seat && summary.Knockout is not null) ? EndDialog.KnockedOut : EndDialog.None;
    }

    /// <summary>Tells whether the client should watch every side behind the knocked-out dialog.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is out loses its knowledge of the map, so its own view shows nothing explored. The reference shows every side without fog as soon as its human is out, and so the map behind the dialog does too.</para>
    /// <para>When to use: When the knocked-out dialog opens, before asking the host to observe.</para>
    /// <para>Expected outcome: True when the seat is out, the match goes on and no human seat still plays. The host refuses observers while one does.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null view.</para>
    /// </remarks>
    /// <param name="view">The view that is now shown.</param>
    /// <param name="viewer">The seat of this client, or null when observing.</param>
    public static bool ShowsEverySide(MatchView view, SeatId? viewer) =>
        Which(view, viewer) == EndDialog.KnockedOut && !view.Seats.Any(summary => summary.Kind == SeatKind.Human && summary.Knockout is null);

    /// <summary>Writes the knocked-out dialog.</summary>
    /// <remarks>
    /// <para>Purpose: The lead names the side credited with the knockout, and otherwise says why, as the reference does.</para>
    /// <para>When to use: When <see cref="Which"/> says KnockedOut.</para>
    /// <para>Expected outcome: The title, the lead and the place.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the seat is not knocked out in the view.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="seat">The knocked-out seat.</param>
    public static KnockedOutText KnockedOut(GameMap map, MatchView view, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        SeatSummary summary = view.Seats.First(candidate => candidate.Id == seat);
        SeatKnockout knockout = summary.Knockout ?? throw new ArgumentException("The seat is not knocked out.", nameof(seat));
        SeatSummary? by = knockout.By is { } credited ? view.Seats.FirstOrDefault(candidate => candidate.Id == credited) : null;
        string lead = by is null
            ? ReasonLead(knockout.Reasons, map.Profile.HomeLossShare)
            : string.Create(CultureInfo.InvariantCulture, $"{SideNames.Of(map, by)} knocked you out on turn {knockout.Turn}.");
        int place = summary.Place ?? view.Seats.Length;
        return new KnockedOutText(KnockedOutTitle, lead, string.Create(CultureInfo.InvariantCulture, $"You placed {Ordinals.Of(place)} of {view.Seats.Length}."));
    }

    /// <summary>Writes the heading of the result screen.</summary>
    /// <remarks>
    /// <para>Purpose: Names the winner, or says that no side won.</para>
    /// <para>When to use: When <see cref="Which"/> says MatchOver.</para>
    /// <para>Expected outcome: The viewer's own place, or the winner's name with the winner's seat for the flag beside it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The finished match's view.</param>
    /// <param name="viewer">The seat that this client played, or null when it only watched.</param>
    public static MatchOverText MatchOver(GameMap map, MatchView view, SeatId? viewer = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        SeatSummary? winner = view.Result?.Winner is { } seat ? view.Seats.FirstOrDefault(candidate => candidate.Id == seat) : null;
        if (winner is null)
        {
            return new MatchOverText(NoWinner, null);
        }

        SeatSummary? player = viewer is { } playing ? view.Seats.FirstOrDefault(candidate => candidate.Id == playing) : null;
        string heading = player is null
            ? string.Create(CultureInfo.InvariantCulture, $"{SideNames.Of(map, winner)} wins.")
            : string.Create(CultureInfo.InvariantCulture, $"You placed {Ordinals.Of(player.Place ?? view.Seats.Length)} of {view.Seats.Length}.");
        return new MatchOverText(heading, player is null ? winner.Id : null);
    }

    /// <summary>Writes why a seat is out when no side is credited.</summary>
    /// <remarks>
    /// <para>Purpose: Home control, then no city hexes, then a destroyed home, as the reference orders them.</para>
    /// <para>When to use: By <see cref="KnockedOut"/>.</para>
    /// <para>Expected outcome: One or more sentences, or "You are out of the match." when none is known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reasons">The reasons that held.</param>
    /// <param name="share">The share of the home's cities that decides its loss.</param>
    private static string ReasonLead(ImmutableArray<SeatOutReason> reasons, double share)
    {
        List<string> sentences = [];
        if (reasons.Contains(SeatOutReason.HomeControl))
        {
            sentences.Add(share >= 1.0
                ? "Other sides and Neutral hold all of your home."
                : string.Create(CultureInfo.InvariantCulture, $"Other sides and Neutral hold {Math.Round(share * 100.0, MidpointRounding.AwayFromZero):0}% of your home's cities."));
        }

        if (reasons.Contains(SeatOutReason.NoCityHexes))
        {
            sentences.Add("You hold no city hexes.");
        }

        if (reasons.Contains(SeatOutReason.HomeCitiesDestroyed))
        {
            sentences.Add("Your home has no cities left.");
        }

        return sentences.Count == 0 ? "You are out of the match." : string.Join(' ', sentences);
    }
}
