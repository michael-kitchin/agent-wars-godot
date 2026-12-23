using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Panels;

/// <summary>What the top bar shows.</summary>
/// <remarks>
/// <para>Purpose: Builds the seat chips with their status, the choices of View as, and the date block, so the Godot bar only copies them.</para>
/// <para>When to use: Build with <see cref="Create"/> each time a view or a seat's readiness changes.</para>
/// <para>Expected outcome: This seat's chip first, marked "You", then one chip per other seat in seat order. While observing there is no such chip and View as lists every side.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TopBarModel
{
    /// <summary>The names of the twelve months.</summary>
    /// <remarks>
    /// <para>Purpose: The date block spells the month.</para>
    /// <para>When to use: By <see cref="DateText"/>.</para>
    /// <para>Expected outcome: January to December.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] Months = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];

    /// <summary>Creates a model from its parts.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="Create"/> gathers the parts.</para>
    /// <para>When to use: Only from <see cref="Create"/>.</para>
    /// <para>Expected outcome: A model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chips">The chips.</param>
    /// <param name="viewAs">The View as choices.</param>
    /// <param name="date">The date line.</param>
    /// <param name="turn">The turn line.</param>
    /// <param name="readouts">The numeric readouts.</param>
    private TopBarModel(ImmutableArray<TopBarChip> chips, ImmutableArray<ViewAsChoice> viewAs, string date, string turn, ImmutableArray<TopBarReadout> readouts)
    {
        Readouts = readouts;
        Chips = chips;
        ViewAs = viewAs;
        Date = date;
        Turn = turn;
    }

    /// <summary>The seat chips.</summary>
    /// <remarks>
    /// <para>Purpose: One chip per seat.</para>
    /// <para>When to use: When drawing the bar.</para>
    /// <para>Expected outcome: This seat first, then the others in seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TopBarChip> Chips { get; }

    /// <summary>The numeric readouts between View as and the date block.</summary>
    /// <remarks>
    /// <para>Purpose: Production, Credits, Forces and the home or city counts, as the reference's bar.</para>
    /// <para>When to use: When drawing the bar.</para>
    /// <para>Expected outcome: See <see cref="TopBarReadouts.Create"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TopBarReadout> Readouts { get; }

    /// <summary>The choices of View as.</summary>
    /// <remarks>
    /// <para>Purpose: The dropdown that shows only while observing.</para>
    /// <para>When to use: When observing.</para>
    /// <para>Expected outcome: All sides, then each seat. Empty when not observing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ViewAsChoice> ViewAs { get; }

    /// <summary>The first line of the date block.</summary>
    /// <remarks>
    /// <para>Purpose: The match date from the game calendar.</para>
    /// <para>When to use: When drawing the bar.</para>
    /// <para>Expected outcome: "March, Year 1" on the global map, "March 8th, Year 1" on a regional map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Date { get; }

    /// <summary>The second line of the date block.</summary>
    /// <remarks>
    /// <para>Purpose: The turn and the phase.</para>
    /// <para>When to use: When drawing the bar.</para>
    /// <para>Expected outcome: "Turn N · Planning", or "Turn N · Observing" while observing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Turn { get; }

    /// <summary>Tells whether another model draws the same bar.</summary>
    /// <remarks>
    /// <para>Purpose: The bar is redrawn once a second so that a waiting time stays current, but nothing in it shows that time, so rebuilding its controls for an equal look only costs a frame.</para>
    /// <para>When to use: By the bar before it rebuilds.</para>
    /// <para>Expected outcome: True when the chips (apart from the status sentence), readouts, view choices, date and turn are all equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The model last drawn, or null.</param>
    public bool HasSameLook(TopBarModel? other) =>
        other is not null
        && Date == other.Date
        && Turn == other.Turn
        && Chips.SequenceEqual(other.Chips, SameChip.Instance)
        && Readouts.SequenceEqual(other.Readouts)
        && ViewAs.SequenceEqual(other.ViewAs);

    /// <summary>Leaves named mercenaries out of Forces.</summary>
    /// <remarks>
    /// <para>Purpose: A view does not say which units were hired. A recording does, so its replay can show the reference's number.</para>
    /// <para>When to use: When the caller knows the hired units, as a replay does. Pass the seat whose numbers the bar shows, so a replayed turn reads as the live bar of that seat.</para>
    /// <para>Expected outcome: The same bar with the readouts of the seat, or of every side still playing when the seat is null, counted without the mercenaries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map of the view.</param>
    /// <param name="view">The view that this model was made from.</param>
    /// <param name="seat">The seat whose numbers to show, the player's or the one an observer looks as, or null for every side still playing.</param>
    /// <param name="mercenaries">The hired units.</param>
    public TopBarModel WithMercenaries(GameMap map, MatchView view, SeatId? seat, IReadOnlySet<UnitId> mercenaries) =>
        new(Chips, ViewAs, Date, Turn, TopBarReadouts.Create(map, view, seat, mercenaries));

    /// <summary>Compares chips by what the bar draws.</summary>
    /// <remarks>
    /// <para>Purpose: A chip's status sentence holds the waiting time, which the bar does not show.</para>
    /// <para>When to use: By <see cref="HasSameLook"/>.</para>
    /// <para>Expected outcome: Chips that differ only in <see cref="TopBarChip.StatusText"/> are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class SameChip : IEqualityComparer<TopBarChip>
    {
        /// <summary>The one comparer.</summary>
        public static readonly SameChip Instance = new();

        /// <summary>Compares two chips.</summary>
        /// <param name="x">The first chip.</param>
        /// <param name="y">The second chip.</param>
        /// <returns>Whether the bar draws them alike.</returns>
        public bool Equals(TopBarChip? x, TopBarChip? y) => x is null || y is null ? x is null && y is null : x with { StatusText = string.Empty } == y with { StatusText = string.Empty };

        /// <summary>Gives a hash of what the bar draws.</summary>
        /// <param name="obj">The chip.</param>
        /// <returns>The hash.</returns>
        public int GetHashCode(TopBarChip obj) => HashCode.Combine(obj.Seat, obj.Name, obj.Status, obj.IsYou, obj.KnockoutTurn);
    }

    /// <summary>Builds the model of a view.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the view's seat summaries, the readiness of each seat and the calendar.</para>
    /// <para>When to use: When a view arrives or a seat's readiness changes.</para>
    /// <para>Expected outcome: A model. An AI seat that is not ready reads Thinking with the wait time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view that is on the screen.</param>
    /// <param name="seats">The readiness of every seat.</param>
    /// <param name="viewer">The seat that this client plays, or null while observing.</param>
    /// <param name="aiWaitSeconds">The longest wait of an AI seat.</param>
    /// <param name="viewAs">The seat that an observer looks as, or null for every side.</param>
    public static TopBarModel Create(GameMap map, MatchView view, IReadOnlyCollection<SeatReadiness> seats, SeatId? viewer, int aiWaitSeconds, SeatId? viewAs = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        ImmutableArray<TopBarChip> chips =
        [
            .. view.Seats
                .OrderBy(summary => summary.Id == viewer ? 0 : 1)
                .ThenBy(summary => summary.Id.Number)
                .Select(summary => ChipOf(map, view, summary, seats.FirstOrDefault(seat => seat.Seat == summary.Id), viewer, aiWaitSeconds)),
        ];
        ImmutableArray<ViewAsChoice> choices = viewer is null
            ? [new ViewAsChoice(null, "All sides, no fog", true) { IsCurrent = viewAs is null }, .. view.Seats.OrderBy(summary => summary.Id.Number).Select(summary => new ViewAsChoice(summary.Id, SideNames.Of(map, summary), summary.Knockout is null) { IsCurrent = summary.Id == viewAs })]
            : [];
        return new TopBarModel(chips, choices, DateText(map, view), string.Create(CultureInfo.InvariantCulture, $"Turn {LastTurnPlayed.Of(view)} · {(viewer is null ? "Observing" : "Planning")}"), TopBarReadouts.Create(map, view, viewer ?? viewAs));
    }

    /// <summary>Spells the date of the current turn.</summary>
    /// <remarks>
    /// <para>Purpose: The date block's first line.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: The month, the day with its ordinal on a regional map, and the year.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    public static string DateText(GameMap map, MatchView view)
    {
        GameDate date = GameCalendar.DateFor(map.Profile.Id, LastTurnPlayed.Of(view), view.Settings.Bonuses.StartMonth);
        string month = Months[Math.Clamp(date.MonthIndex, 0, 11)];
        return date.Day is { } day
            ? string.Create(CultureInfo.InvariantCulture, $"{month} {day}{Suffix(day)}, Year {date.Year}")
            : string.Create(CultureInfo.InvariantCulture, $"{month}, Year {date.Year}");
    }

    /// <summary>Gives the ordinal suffix of a day.</summary>
    /// <remarks>
    /// <para>Purpose: 1st, 2nd, 3rd, 4th, and 11th to 13th.</para>
    /// <para>When to use: By <see cref="DateText"/>.</para>
    /// <para>Expected outcome: st, nd, rd or th.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="day">The day of the month.</param>
    private static string Suffix(int day) => day % 100 is >= 11 and <= 13 ? "th" : (day % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };

    /// <summary>Picks the status a seat's chip shows.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out seat first, then a person who is away or never came, then Ready, then a stand-in that plays, then Thinking or Planning. Away and Vacant apply only to a person's seat, so that a solo match reads as before.</para>
    /// <para>When to use: By <see cref="Create"/> for each chip.</para>
    /// <para>Expected outcome: One status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="summary">The seat in the view.</param>
    /// <param name="readiness">The seat's readiness.</param>
    private static SeatStatusKind StatusOf(SeatSummary summary, SeatReadiness readiness)
    {
        if (summary.Knockout is not null)
        {
            return SeatStatusKind.KnockedOut;
        }

        bool person = summary.Kind == SeatKind.Human && !readiness.IsStandIn;
        return readiness switch
        {
            { Presence: SeatPresence.Vacant } when person => SeatStatusKind.Vacant,
            { Presence: SeatPresence.Away } when person => SeatStatusKind.Away,
            { IsReady: true } => SeatStatusKind.Ready,
            { IsStandIn: true } => SeatStatusKind.StandIn,
            _ => summary.Kind == SeatKind.Ai ? SeatStatusKind.Thinking : SeatStatusKind.Planning,
        };
    }

    /// <summary>Builds one chip.</summary>
    /// <remarks>
    /// <para>Purpose: Maps a seat's summary and readiness onto a status.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: A chip. Knocked out comes from the summary, not from readiness.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view the chip's counts come from.</param>
    /// <param name="summary">The seat's summary.</param>
    /// <param name="readiness">The seat's readiness, or the default when unknown.</param>
    /// <param name="viewer">The viewer.</param>
    /// <param name="aiWaitSeconds">The AI wait.</param>
    private static TopBarChip ChipOf(GameMap map, MatchView view, SeatSummary summary, SeatReadiness readiness, SeatId? viewer, int aiWaitSeconds)
    {
        SeatStatusKind status = StatusOf(summary, readiness);
        string text = status switch
        {
            SeatStatusKind.KnockedOut => "Knocked out",
            SeatStatusKind.Ready => "Ready",
            SeatStatusKind.Away => "Away · standing orders",
            SeatStatusKind.StandIn => "Stand-in playing",
            SeatStatusKind.Vacant => "Vacant seat",
            SeatStatusKind.Thinking => string.Create(CultureInfo.InvariantCulture, $"Thinking {Math.Max(0, aiWaitSeconds) / 60}:{Math.Max(0, aiWaitSeconds) % 60:00}"),
            _ => "Planning",
        };
        bool counted = viewer is null ? summary.Kind == SeatKind.Ai : summary.Id == viewer;
        return new TopBarChip(summary.Id, SideNames.Of(map, summary), status, summary.Id == viewer, text, summary.Knockout?.Turn) { Counts = counted ? SideUnitCounts.Of(map, view, summary.Id) : null, IsStandIn = readiness.IsStandIn, IsAi = !(summary.Kind == SeatKind.Human && !readiness.IsStandIn) };
    }
}
