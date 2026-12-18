using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Messages;

/// <summary>Everything the commanders said that this client has received.</summary>
/// <remarks>
/// <para>Purpose: The host sends broadcasts and strategy notes apart from the messages, so the client puts them back together, one dispatch for each commander and turn. The window and the Reports tab read the same store.</para>
/// <para>When to use: By the match screen, for each update of words or messages.</para>
/// <para>Expected outcome: An immutable value. A restart replaces what the feed sent before, and adds no news.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record CommanderSpeech
{
    /// <summary>A store with nothing in it.</summary>
    /// <remarks>
    /// <para>Purpose: The start of a match.</para>
    /// <para>When to use: As the first value.</para>
    /// <para>Expected outcome: An empty store.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static CommanderSpeech Empty { get; } = new();

    /// <summary>The broadcasts and strategy notes.</summary>
    /// <remarks>
    /// <para>Purpose: One entry for each commander and turn.</para>
    /// <para>When to use: By <see cref="Dispatch"/>.</para>
    /// <para>Expected outcome: Empty at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableDictionary<(SeatId Seat, int Turn), SpokenWords> Words { get; init; } = ImmutableDictionary<(SeatId Seat, int Turn), SpokenWords>.Empty;

    /// <summary>The lines to other sides.</summary>
    /// <remarks>
    /// <para>Purpose: One list for each writer and turn, in the order they arrived.</para>
    /// <para>When to use: By <see cref="Dispatch"/>.</para>
    /// <para>Expected outcome: Empty at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableDictionary<(SeatId Seat, int Turn, string Part), ImmutableArray<SpokenMessage>> Lines { get; init; } = ImmutableDictionary<(SeatId Seat, int Turn, string Part), ImmutableArray<SpokenMessage>>.Empty;

    /// <summary>Takes in a part of the broadcasts and strategy notes.</summary>
    /// <remarks>
    /// <para>Purpose: A restart first empties the words. Later words for the same commander and turn replace the earlier ones.</para>
    /// <para>When to use: For each words update of the host.</para>
    /// <para>Expected outcome: The new store and the dispatches that changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="isRestart">Whether the part starts the feed again.</param>
    /// <param name="words">The words.</param>
    /// <returns>The result.</returns>
    public SpeechTaken TakeWords(bool isRestart, IEnumerable<SpokenWords> words)
    {
        ArgumentNullException.ThrowIfNull(words);
        ImmutableDictionary<(SeatId Seat, int Turn), SpokenWords> kept = isRestart ? Words.Clear() : Words;
        SortedSet<(int Turn, int Seat, string Part)> touched = [];
        foreach (SpokenWords part in words)
        {
            kept = kept.SetItem((part.From, part.Turn), part);
            touched.Add((part.Turn, part.From.Number, string.Empty));
        }

        return Taken(this with { Words = kept }, isRestart, touched);
    }

    /// <summary>Takes in a part of the messages.</summary>
    /// <remarks>
    /// <para>Purpose: A restart first empties the lines. A message from a side that has no tab is kept all the same, and the window shows only commanders' tabs.</para>
    /// <para>When to use: For each messages update of the host.</para>
    /// <para>Expected outcome: The new store and the dispatches that changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="isRestart">Whether the part starts the feed again.</param>
    /// <param name="messages">The messages that have a recipient.</param>
    /// <returns>The result.</returns>
    public SpeechTaken TakeMessages(bool isRestart, IEnumerable<SpokenMessage> messages)
    {
        ArgumentNullException.ThrowIfNull(messages);
        ImmutableDictionary<(SeatId Seat, int Turn, string Part), ImmutableArray<SpokenMessage>> kept = isRestart ? Lines.Clear() : Lines;
        SortedSet<(int Turn, int Seat, string Part)> touched = [];
        foreach (SpokenMessage message in messages)
        {
            string part = PartOf(message);
            (SeatId From, int Turn, string Part) key = (message.From, message.Turn, part);
            kept = kept.SetItem(key, kept.TryGetValue(key, out ImmutableArray<SpokenMessage> before) ? before.Add(message) : [message]);
            touched.Add((message.Turn, message.From.Number, part));
        }

        return Taken(this with { Lines = kept }, isRestart, touched);
    }

    /// <summary>Puts together what one commander said in one turn.</summary>
    /// <remarks>
    /// <para>Purpose: The broadcast and the strategy note come from the words, the lines from the messages. Texts with only blank space are dropped.</para>
    /// <para>When to use: By the window and the Reports tab.</para>
    /// <para>Expected outcome: A dispatch, which may have no prose.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The commander's side.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The dispatch.</returns>
    public CommanderDispatch Dispatch(SeatId seat, int turn) => Dispatch(seat, turn, string.Empty);

    /// <summary>Gives what one commander said in one turn or in one part of it.</summary>
    /// <remarks>
    /// <para>Purpose: The turn's dispatch holds the broadcast, the strategy and the turn's messages. A battle part holds only the messages written in that battle at that beat.</para>
    /// <para>When to use: When filing a commander's words in Reports.</para>
    /// <para>Expected outcome: The dispatch. It has no prose when nothing was said.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="part">The part's key, or empty for the turn.</param>
    public CommanderDispatch Dispatch(SeatId seat, int turn, string part)
    {
        SpokenWords? words = null;
        if (part.Length == 0)
        {
            Words.TryGetValue((seat, turn), out words);
        }

        ImmutableArray<SpokenMessage> written = Lines.TryGetValue((seat, turn, part), out ImmutableArray<SpokenMessage> found) ? found : [];
        ImmutableArray<SpokenLine> lines = [.. written
            .Select(message => (message.To, Text: CommanderDispatch.Prose(message.Text)))
            .Where(row => row.Text is not null)
            .Select(row => new SpokenLine(row.To, row.Text!))];
        SpokenMessage? first = written.IsDefaultOrEmpty ? null : written[0];
        return new CommanderDispatch(seat, turn, CommanderDispatch.Prose(words?.Broadcast), CommanderDispatch.Prose(words?.Strategy), lines)
        {
            InBattle = part.Length > 0,
            BattleId = first?.BattleId,
            Beat = first?.Beat,
        };
    }

    /// <summary>Lists every dispatch with prose: each turn's, then each battle part's.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the Reports after a restart of a feed.</para>
    /// <para>When to use: After a restart.</para>
    /// <para>Expected outcome: Dispatches in the order of turn, seat and part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<CommanderDispatch> All()
    {
        SortedSet<(int Turn, int Seat, string Part)> keys =
        [
            .. Words.Keys.Select(key => (key.Turn, key.Seat.Number, string.Empty)),
            .. Lines.Keys.Select(key => (key.Turn, key.Seat.Number, key.Part)),
        ];
        return [.. keys.Select(key => Dispatch(new SeatId(key.Seat), key.Turn, key.Part)).Where(dispatch => dispatch.HasProse)];
    }

    private static string PartOf(SpokenMessage message) =>
        !message.InBattle ? string.Empty : message.BattleId is null || message.Beat is null ? "?" : string.Concat(message.BattleId, "#", message.Beat.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));

    private static SpeechTaken Taken(CommanderSpeech next, bool isRestart, SortedSet<(int Turn, int Seat, string Part)> touched) => new(next, isRestart ? [] : [.. touched.Select(key => next.Dispatch(new SeatId(key.Seat), key.Turn, key.Part))]);
}
