using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Messages;

namespace AgentWars.Presentation.Reports;

/// <summary>The reports of a match, newest first.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>consoleReportLog.ts</c> and the bookkeeping of <c>consoleReports.ts</c>: at most 200 entries, the filter by sender, the count of reports that came while the tab was not open, and the gold dots on entries filed since the player last left the tab. An error toast is never filed.</para>
/// <para>When to use: As the Reports tab's state, for a match.</para>
/// <para>Expected outcome: An immutable value. Each change gives a new log.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ReportLog
{
    /// <summary>The most entries the log keeps.</summary>
    public const int MaxEntries = 200;

    /// <summary>A log with no entry.</summary>
    public static ReportLog Empty { get; } = new();

    /// <summary>The entries, newest first.</summary>
    public ImmutableArray<ReportEntry> Entries { get; init; } = [];

    /// <summary>Whether the Reports tab is open.</summary>
    public bool IsOpen { get; init; }

    /// <summary>The filing number of the last entry.</summary>
    public int Latest { get; init; }

    /// <summary>The number the tab last showed, so later ones count as unread.</summary>
    public int ReadThrough { get; init; }

    /// <summary>The number of the last entry that was there when the tab was last left.</summary>
    public int LeftAt { get; init; }

    /// <summary>The seat whose messages stay when filtering, or null for everyone.</summary>
    public SeatId? Filter { get; init; }

    /// <summary>How many reports came since the tab was last open, never more than the log holds.</summary>
    public int Unread => Math.Min(Entries.Count(entry => entry.Number > ReadThrough), Entries.Length);

    /// <summary>Makes the tag of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatConsoleReportTag</c>. A strategic turn is T and the number.</para>
    /// <para>When to use: When an entry is filed.</para>
    /// <para>Expected outcome: T7, or an empty tag for no turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn, or null.</param>
    public static string Tag(int? turn) => turn is { } number ? string.Create(CultureInfo.InvariantCulture, $"T{number}") : string.Empty;

    /// <summary>Gives the tag of a battle beat's entry.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's reports and its commanders' messages are filed under "B{n}", where a turn's have "T{n}".</para>
    /// <para>When to use: When filing a beat's report or a battle message.</para>
    /// <para>Expected outcome: "B" and the beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beat">The beat, from 1.</param>
    public static string BeatTag(int beat) => string.Create(CultureInfo.InvariantCulture, $"B{beat}");

    /// <summary>Files a report.</summary>
    /// <remarks>
    /// <para>Purpose: The entry goes first and the oldest beyond 200 drop out. While the tab is open nothing counts as unread.</para>
    /// <para>When to use: For a turn report, a message or an informational toast.</para>
    /// <para>Expected outcome: A log with the entry at the front.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <param name="tag">When it was filed.</param>
    /// <param name="body">What it said.</param>
    /// <param name="sender">The seat that wrote a message, or null.</param>
    public ReportLog File(ReportKind kind, string tag, ReportText body, SeatId? sender = null)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentNullException.ThrowIfNull(body);
        int number = Latest + 1;
        ImmutableArray<ReportEntry> entries = [new ReportEntry(number, kind, tag, body, sender), .. Entries.Take(MaxEntries - 1)];
        return this with { Entries = entries, Latest = number, ReadThrough = IsOpen ? number : ReadThrough };
    }

    /// <summary>Files what a commander said, or updates the entry it already has.</summary>
    /// <remarks>
    /// <para>Purpose: Each commander makes one Message entry for each turn. Later words of the same turn, or the same words again after a feed restarts, change that entry instead of adding another, and words that read the same leave it as it is, so it is not marked unread again. An entry that changes moves to the top with a new number, so the unread count counts it once.</para>
    /// <para>When to use: When a commander's words arrive.</para>
    /// <para>Expected outcome: The new log.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tag">The turn's tag.</param>
    /// <param name="speech">What the commander said.</param>
    /// <param name="turn">The turn the words belong to.</param>
    /// <param name="model">The commander's model name, or null.</param>
    /// <param name="battlePart">The key of the battle part that the words belong to, or null for the turn's own entry. An entry is replaced only when its sender, turn and battle part are all equal.</param>
    /// <returns>The new log.</returns>
    public ReportLog FileSpeech(string tag, SpeechReport speech, int turn, string? model, string? battlePart = null)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentNullException.ThrowIfNull(speech);
        int at = Entries.ToList().FindIndex(entry => entry.Kind == ReportKind.Message && entry.Sender == speech.Sender && entry.Turn == turn && string.Equals(entry.BattlePart, battlePart, StringComparison.Ordinal));
        if (at >= 0 && string.Equals(Entries[at].Speech?.AsText(), speech.AsText(), StringComparison.Ordinal) && string.Equals(Entries[at].Model, model, StringComparison.Ordinal))
        {
            return this;
        }

        ImmutableArray<ReportEntry> others = at >= 0 ? Entries.RemoveAt(at) : Entries;
        int number = Latest + 1;
        var entry = new ReportEntry(number, ReportKind.Message, tag, ReportText.Plain(speech.AsText()), speech.Sender) { Speech = speech, Model = model, Turn = turn, BattlePart = battlePart };
        return this with { Entries = [entry, .. others.Take(MaxEntries - 1)], Latest = number, ReadThrough = IsOpen ? number : ReadThrough };
    }

    /// <summary>Opens the tab.</summary>
    /// <remarks>
    /// <para>Purpose: Opening the tab reads everything.</para>
    /// <para>When to use: When the Reports tab is chosen.</para>
    /// <para>Expected outcome: No unread entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReportLog Open() => IsOpen ? this : this with { IsOpen = true, ReadThrough = Latest };

    /// <summary>Leaves the tab.</summary>
    /// <remarks>
    /// <para>Purpose: Entries filed from now on get a gold dot, and the dots of the earlier ones go out.</para>
    /// <para>When to use: When another tab is chosen or the console folds.</para>
    /// <para>Expected outcome: The dots are cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReportLog Leave() => IsOpen ? this with { IsOpen = false, LeftAt = Latest } : this;

    /// <summary>Chooses whose messages to show.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the "Show reports from" select.</para>
    /// <para>When to use: When the player picks a side or Everyone.</para>
    /// <para>Expected outcome: Messages of other seats are hidden. Turn reports and notices stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat, or null for everyone.</param>
    public ReportLog Filtered(SeatId? seat) => this with { Filter = seat };

    /// <summary>Lists the entries that the filter shows.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>consoleReportVisible</c>.</para>
    /// <para>When to use: When the list is drawn.</para>
    /// <para>Expected outcome: Every entry, or without the messages of other seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<ReportEntry> Visible() => Entries.Where(entry => Filter is null || entry.Kind != ReportKind.Message || entry.Sender == Filter);

    /// <summary>Tells whether an entry has a gold dot.</summary>
    /// <remarks>
    /// <para>Purpose: Marks what was filed since the player last left the tab.</para>
    /// <para>When to use: When an entry is drawn.</para>
    /// <para>Expected outcome: True for a newer entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The entry.</param>
    public bool IsFresh(ReportEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Number > LeftAt;
    }
}
