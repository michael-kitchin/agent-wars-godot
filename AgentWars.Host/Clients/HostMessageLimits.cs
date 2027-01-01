using System.Collections.Immutable;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Clients;

/// <summary>Bounds what a client accepts from a host.</summary>
/// <remarks>
/// <para>Purpose: A host is also a stranger. A message that is within the line limit can still hold a list of a million rows or a text that a screen cannot lay out, so the client checks the lists and texts of the messages that screens read before it hands them on.</para>
/// <para>When to use: By <see cref="SeatClient"/> for every message that is not a heartbeat.</para>
/// <para>Expected outcome: False for a message with a missing list, a list over its bound or a text over its bound. Messages that carry the match itself are checked by their own readers and pass here.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class HostMessageLimits
{
    /// <summary>The most seats, rows and sides any list names. A match has six sides and a lobby has the same.</summary>
    public const int MaxSeats = 12;

    /// <summary>The most chat lines a message holds, as many as the host keeps.</summary>
    public const int MaxChatLines = 100;

    /// <summary>The most runs that a list of playback steps may hold.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the list on one line of the connection.</para>
    /// <para>When to use: The host refuses a longer history, and a client refuses a longer answer.</para>
    /// <para>Expected outcome: 10,000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxTimelineRuns = 10_000;

    /// <summary>The most steps that the runs of a list may add up to.</summary>
    /// <remarks>
    /// <para>Purpose: A run names its count, so a short list could name any number of steps.</para>
    /// <para>When to use: The host refuses a longer history, and a client refuses a longer answer.</para>
    /// <para>Expected outcome: 100,000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxTimelineSteps = 100_000;

    /// <summary>The most turns a replay list holds.</summary>
    public const int MaxReplayTurns = 10_000;

    /// <summary>The most sight lines or births one replay step holds.</summary>
    public const int MaxReplayLines = 20_000;

    /// <summary>The most lines of the drop and start lists.</summary>
    public const int MaxNotices = 64;

    /// <summary>The longest text of a name, a map or a line that this class checks, in characters.</summary>
    public const int MaxTextLength = 512;

    /// <summary>Tells whether a message is within the bounds.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a hostile list out of the screens.</para>
    /// <para>When to use: Once for each message that was read.</para>
    /// <para>Expected outcome: True when the message may be handed on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message that was read.</param>
    public static bool Accepts(HostMessage message) => message switch
    {
        LobbyStateUpdate lobby => Within(lobby.Seats, MaxSeats) && Within(lobby.StartWaits, MaxNotices) && Text(lobby.MapId) && lobby.Seats.All(Accepts),
        LobbyChatUpdate chat => Within(chat.Lines, MaxChatLines) && chat.Lines.All(line => Text(line.From) && Text(line.Text)),
        MatchStarting starting => Text(starting.MapId),
        PauseUpdate pause => Within(pause.Seats, MaxSeats),
        PlayersUpdate players => Within(players.Rows, MaxSeats) && players.Rows.All(row => row.Name is null || Text(row.Name)),
        CommanderStatusUpdate status => Within(status.Rows, MaxSeats) && status.Rows.All(row => row.Model is null || Text(row.Model)),
        OrdersDropped dropped => Within(dropped.Problems, MaxNotices) && dropped.Problems.All(Text),
        SeatViewUpdate seat => Within(seat.Seats, MaxSeats),
        ObserverViewUpdate observer => Within(observer.Seats, MaxSeats),
        ReplayTimelineUpdate timeline => Accepts(timeline),
        ReplayTurnsUpdate turns => Within(turns.Turns, MaxReplayTurns) && (turns.Refusal is null || Text(turns.Refusal)),
        ReplayStepUpdate step => Within(step.Sights, MaxReplayLines) && Within(step.Births, MaxReplayLines) && Within(step.Reports, MaxSeats) && Accepts(step) && (step.Refusal is null || Text(step.Refusal)),
        ReplayBeatsUpdate beats => Within(beats.Beats, MaxReplayTurns) && Text(beats.Battle) && (beats.Refusal is null || Text(beats.Refusal)),
        ReplayBeatUpdate beat => beat.Refusal is null || Text(beat.Refusal),
        RequestRejected rejected => rejected.Detail is null || Text(rejected.Detail),
        _ => true,
    };

    /// <summary>Tells whether a lobby row is within the bounds.</summary>
    /// <remarks>
    /// <para>Purpose: A row's names are shown beside a flag and must fit.</para>
    /// <para>When to use: By <see cref="Accepts(HostMessage)"/>.</para>
    /// <para>Expected outcome: True when every text of the row is bounded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The row.</param>
    private static bool Accepts(LobbySeat seat) =>
        (seat.PlayerName is null || Text(seat.PlayerName)) && (seat.HomeId is null || Text(seat.HomeId)) && Text(seat.CommanderName) && (seat.Model is null || Text(seat.Model));

    /// <summary>Tells whether a list exists and is not too long.</summary>
    /// <remarks>
    /// <para>Purpose: A list that the codec left default would fail when it is read.</para>
    /// <para>When to use: By <see cref="Accepts(HostMessage)"/>.</para>
    /// <para>Expected outcome: True for a list with at most the bound.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The kind of item.</typeparam>
    /// <param name="list">The list.</param>
    /// <param name="bound">The most items.</param>
    /// <summary>Checks a list of steps: its runs, the sum of their counts and the text of each battle.</summary>
    private static bool Accepts(ReplayTimelineUpdate timeline) =>
        Within(timeline.Runs, MaxTimelineRuns)
        && timeline.Runs.All(run => run is { Count: >= 1 } && (run.Battle is null || Text(run.Battle)))
        && timeline.Runs.Sum(run => (long)run.Count) <= MaxTimelineSteps
        && (timeline.Refusal is null || Text(timeline.Refusal));

    /// <summary>Checks the battle names of a step.</summary>
    private static bool Accepts(ReplayStepUpdate step) =>
        (step.Step.Battle is null || Text(step.Step.Battle)) && (step.Battle is null || Text(step.Battle.View.Id)) && (step.BattleEnd is null || Text(step.BattleEnd.View.Id));

    private static bool Within<T>(ImmutableArray<T> list, int bound) => !list.IsDefault && list.Length <= bound;

    /// <summary>Tells whether a text exists and is not too long.</summary>
    /// <remarks>
    /// <para>Purpose: A text bound keeps a screen's layout cheap.</para>
    /// <para>When to use: By <see cref="Accepts(HostMessage)"/>.</para>
    /// <para>Expected outcome: True for a text of at most <see cref="MaxTextLength"/> characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null.</param>
    private static bool Text(string? text) => text is not null && text.Length <= MaxTextLength;
}
