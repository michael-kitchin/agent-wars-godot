using System.Collections.Immutable;
using System.Text.RegularExpressions;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Recordings;

/// <summary>Turns the Electron game's texts for seats, owners, units and hexes into the port's types.</summary>
/// <remarks>
/// <para>Purpose: A recording names its seats with texts such as <c>human</c> or <c>opponent2</c>, which say nothing about the seat's number. The number is the seat's <c>seatOrder</c>, so every lookup goes through the snapshot's own seat list. A text that cannot be read makes the turn damaged and is never skipped.</para>
/// <para>When to use: By <see cref="SnapshotViews"/> and by the readers of results, one instance for each snapshot.</para>
/// <para>Expected outcome: Seats sorted by order, and lookups that either answer or throw <see cref="RecordingException"/> with <see cref="RecordingProblem.Damaged"/>.</para>
/// <para>Exceptions: <see cref="RecordingException"/> when the seat list or a text is not valid.</para>
/// </remarks>
internal sealed partial class RecordingNames
{
    /// <summary>The most entries that a list of a snapshot or a result may hold.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a hostile file from making endless work.</para>
    /// <para>When to use: By <see cref="Guard{T}"/>.</para>
    /// <para>Expected outcome: 20,000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxListLength = 20_000;

    /// <summary>The seat of each of the file's seat IDs.</summary>
    /// <remarks>
    /// <para>Purpose: Answers <see cref="Seat"/> and <see cref="Owner"/>.</para>
    /// <para>When to use: By the lookups.</para>
    /// <para>Expected outcome: One entry for each seat of the snapshot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<string, SeatId> _seatIds;

    /// <summary>Makes the lookup for a checked seat list.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the sorted seats with their lookup.</para>
    /// <para>When to use: By <see cref="From"/>.</para>
    /// <para>Expected outcome: A ready instance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The seats in seat order.</param>
    /// <param name="seatIds">The lookup of seat IDs.</param>
    private RecordingNames(ImmutableArray<SnapshotSeatJson> seats, Dictionary<string, SeatId> seatIds)
    {
        Seats = seats;
        _seatIds = seatIds;
    }

    /// <summary>Gets the seats in seat order.</summary>
    /// <remarks>
    /// <para>Purpose: The order of the seats gives the side codes and the colors.</para>
    /// <para>When to use: When the seat summaries are built.</para>
    /// <para>Expected outcome: Two to six seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SnapshotSeatJson> Seats { get; }

    /// <summary>Checks a seat list and makes the lookup.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses a list that a later dictionary or the drawing would fail on: fewer than two or more than six seats, an order outside 1 to 6, or a seat ID or order twice.</para>
    /// <para>When to use: At the start of every view and result.</para>
    /// <para>Expected outcome: The lookup.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The list is not valid.</exception>
    /// <param name="seats">The seats of the snapshot.</param>
    public static RecordingNames From(List<SnapshotSeatJson>? seats)
    {
        IReadOnlyList<SnapshotSeatJson> listed = Guard(seats);
        if (listed.Count is < 2 or > SeatList.MaxSeats)
        {
            throw Damaged();
        }

        var ids = new Dictionary<string, SeatId>(StringComparer.Ordinal);
        var orders = new HashSet<int>();
        foreach (SnapshotSeatJson seat in listed)
        {
            if (string.IsNullOrEmpty(seat.SeatId) || seat.SeatOrder is not (>= 1 and <= SeatList.MaxSeats) || !orders.Add(seat.SeatOrder.Value) || ids.ContainsKey(seat.SeatId))
            {
                throw Damaged();
            }

            ids[seat.SeatId] = new SeatId(seat.SeatOrder.Value);
        }

        return new RecordingNames([.. listed.OrderBy(seat => seat.SeatOrder)], ids);
    }

    /// <summary>Makes the exception for a text or a value that cannot be right.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the damaged refusal, which never holds a text of the file.</para>
    /// <para>When to use: Wherever a snapshot or a result is not valid.</para>
    /// <para>Expected outcome: An exception with <see cref="RecordingProblem.Damaged"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RecordingException Damaged() => new(RecordingProblem.Damaged);

    /// <summary>Checks the length and the entries of a list.</summary>
    /// <remarks>
    /// <para>Purpose: A list that is missing counts as empty. One past the limit, or with an empty entry, is refused here, so no reader meets a null that the types do not promise.</para>
    /// <para>When to use: For every list of a snapshot or a result.</para>
    /// <para>Expected outcome: The list, or an empty one.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The list has more than 20,000 entries, or one of them is <c>null</c>.</exception>
    /// <typeparam name="T">The entry type.</typeparam>
    /// <param name="list">The list of the file, or null.</param>
    public static IReadOnlyList<T> Guard<T>(List<T>? list)
        where T : class =>
        list is null ? [] : list.Count > MaxListLength || list.Exists(entry => entry is null) ? throw Damaged() : list;

    /// <summary>Looks up a seat by the file's seat ID.</summary>
    /// <remarks>
    /// <para>Purpose: Never works out the number from the ID's text.</para>
    /// <para>When to use: For an owner, a winner, a knockout seat and a result's player.</para>
    /// <para>Expected outcome: The seat.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The ID is not a seat of the snapshot.</exception>
    /// <param name="text">The seat ID of the file.</param>
    public SeatId Seat(string? text) => text is not null && _seatIds.TryGetValue(text, out SeatId seat) ? seat : throw Damaged();

    /// <summary>Looks up a seat, or null for no text.</summary>
    /// <remarks>
    /// <para>Purpose: A winner or a knockout seat may be empty.</para>
    /// <para>When to use: For the optional seat members.</para>
    /// <para>Expected outcome: The seat, or null for null or empty text.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The text names no seat.</exception>
    /// <param name="text">The seat ID of the file, or null or empty.</param>
    public SeatId? SeatOrNone(string? text) => string.IsNullOrEmpty(text) ? null : Seat(text);

    /// <summary>Looks up an owner: a seat or Neutral.</summary>
    /// <remarks>
    /// <para>Purpose: Reads a unit's owner or a hex's controller.</para>
    /// <para>When to use: For every <c>player</c> and controller text.</para>
    /// <para>Expected outcome: The owner.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The text is neither a seat of the snapshot nor <c>neutral</c>.</exception>
    /// <param name="text">The owner text of the file.</param>
    public Owner Owner(string? text) => string.Equals(text, "neutral", StringComparison.Ordinal) ? State.Owner.Neutral : State.Owner.Of(Seat(text));

    /// <summary>Gives the owner that the Electron game calls <c>human</c>, when the snapshot has such a seat.</summary>
    /// <remarks>
    /// <para>Purpose: A move without an owner belongs to a unit in neither snapshot, which can only be a unit of the person's seat.</para>
    /// <para>When to use: By the playback reader, as the last resort.</para>
    /// <para>Expected outcome: The seat's owner, or null in a match with no human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Owner? HumanOwner() => _seatIds.TryGetValue("human", out SeatId seat) ? State.Owner.Of(seat) : null;

    /// <summary>Reads a unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: The Electron game's unit IDs have the port's format.</para>
    /// <para>When to use: For every unit text.</para>
    /// <para>Expected outcome: The ID.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The text is not a unit ID.</exception>
    /// <param name="text">The unit ID text.</param>
    public static UnitId Unit(string? text) => UnitId.TryParse(text) ?? throw Damaged();

    /// <summary>Reads a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Reads an H3 index.</para>
    /// <para>When to use: For every hex text.</para>
    /// <para>Expected outcome: The cell.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The text is not an H3 index.</exception>
    /// <param name="text">The H3 text.</param>
    public static HexCell Cell(string? text) => HexCell.TryParse(text) ?? throw Damaged();

    /// <summary>Runs a parser of stored texts and turns its failure into damage.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="StoredText"/> throws an exception that quotes the text, which must not travel any further.</para>
    /// <para>When to use: For every enum text of a snapshot.</para>
    /// <para>Expected outcome: The parsed value.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The text is unknown.</exception>
    /// <typeparam name="T">The parsed type.</typeparam>
    /// <param name="parse">The parser.</param>
    /// <param name="text">The text.</param>
    public static T Parse<T>(Func<string, T> parse, string? text)
    {
        try
        {
            return parse(text ?? throw Damaged());
        }
        catch (MatchStorageException)
        {
            throw Damaged();
        }
    }

    /// <summary>Picks the code of a unit's flag.</summary>
    /// <remarks>
    /// <para>Purpose: A code is kept only when it looks like an area code, so no other text of the file reaches the screen.</para>
    /// <para>When to use: For each unit of a snapshot.</para>
    /// <para>Expected outcome: The subdivision code if it looks like one, else the country code if it does, else null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="origin">The origin of the unit, or null.</param>
    public static string? OriginCode(SnapshotOriginJson? origin) =>
        origin is null ? null
        : origin.BirthSubdivisionCode is { } sub && AreaCode().IsMatch(sub) ? sub
        : origin.BirthCountryCode is { } country && AreaCode().IsMatch(country) ? country
        : null;

    /// <summary>Matches an area code: two capitals, then at most a hyphen and one to three capitals or digits.</summary>
    /// <remarks>
    /// <para>Purpose: The shape of the codes such as <c>US</c> and <c>US-TX</c>.</para>
    /// <para>When to use: By <see cref="OriginCode"/>.</para>
    /// <para>Expected outcome: A regular expression that matches the whole text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("^[A-Z]{2}(-[A-Z0-9]{1,3})?$", RegexOptions.CultureInvariant)]
    private static partial Regex AreaCode();
}
