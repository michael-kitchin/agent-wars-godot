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
    /// <para>Purpose: One entry for each commander and turn, and for each beat of a battle it spoke in.</para>
    /// <para>When to use: By <see cref="Dispatch"/>.</para>
    /// <para>Expected outcome: Empty at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableDictionary<(SeatId Seat, int Turn, string Part), SpokenWords> Words { get; init; } = ImmutableDictionary<(SeatId Seat, int Turn, string Part), SpokenWords>.Empty;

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
        ImmutableDictionary<(SeatId Seat, int Turn, string Part), SpokenWords> kept = isRestart ? Words.Clear() : Words;
        SortedSet<(int Turn, int Seat, string Part)> touched = new(PartOrder);
        foreach (SpokenWords part in words)
        {
            string place = PartOf(part);
            kept = kept.SetItem((part.From, part.Turn, place), part);
            touched.Add((part.Turn, part.From.Number, place));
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
        SortedSet<(int Turn, int Seat, string Part)> touched = new(PartOrder);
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
    /// <para>Purpose: The turn's dispatch holds the broadcast, the strategy and the turn's messages. A battle part holds the broadcast, the strategy and the messages of that battle at that beat.</para>
    /// <para>When to use: When filing a commander's words in Reports.</para>
    /// <para>Expected outcome: The dispatch. It has no prose when nothing was said.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="part">The part's key, or empty for the turn.</param>
    public CommanderDispatch Dispatch(SeatId seat, int turn, string part)
    {
        Words.TryGetValue((seat, turn, part), out SpokenWords? words);

        ImmutableArray<SpokenMessage> written = Lines.TryGetValue((seat, turn, part), out ImmutableArray<SpokenMessage> found) ? found : [];
        ImmutableArray<SpokenLine> lines = [.. written
            .Select(message => (message.To, Text: CommanderDispatch.Prose(message.Text)))
            .Where(row => row.Text is not null)
            .Select(row => new SpokenLine(row.To, row.Text!))];
        SpokenMessage? first = written.IsDefaultOrEmpty ? null : written[0];
        return new CommanderDispatch(seat, turn, CommanderDispatch.Prose(words?.Broadcast), CommanderDispatch.Prose(words?.Strategy), lines)
        {
            InBattle = part.Length > 0,
            BattleId = first?.BattleId ?? words?.Battle,
            Beat = first?.Beat ?? words?.Beat,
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
        SortedSet<(int Turn, int Seat, string Part)> keys = new(PartOrder);
        keys.UnionWith(Words.Keys.Select(key => (key.Turn, key.Seat.Number, key.Part)));
        keys.UnionWith(Lines.Keys.Select(key => (key.Turn, key.Seat.Number, key.Part)));
        return [.. keys.Select(key => Dispatch(new SeatId(key.Seat), key.Turn, key.Part)).Where(dispatch => dispatch.HasProse)];
    }

    /// <summary>Orders turns, then seats, then parts: the turn's own part first, then each battle by ordinal comparison of its id and its beats by number, so that beat 10 follows beat 9 and the order never depends on the culture.</summary>
    private static readonly Comparer<(int Turn, int Seat, string Part)> PartOrder = Comparer<(int Turn, int Seat, string Part)>.Create((left, right) =>
    {
        int byTurn = left.Turn.CompareTo(right.Turn);
        int bySeat = byTurn != 0 ? byTurn : left.Seat.CompareTo(right.Seat);
        if (bySeat != 0)
        {
            return bySeat;
        }

        (string leftBattle, int leftBeat) = BattleAndBeat(left.Part);
        (string rightBattle, int rightBeat) = BattleAndBeat(right.Part);
        int byBattle = string.CompareOrdinal(leftBattle, rightBattle);
        return byBattle != 0 ? byBattle : leftBeat != rightBeat ? leftBeat.CompareTo(rightBeat) : string.CompareOrdinal(left.Part, right.Part);
    });

    /// <summary>Splits a part's key into its battle and its beat.</summary>
    /// <param name="part">The key: empty, "?", or the battle and the beat joined by "#".</param>
    /// <returns>The battle and the beat, or the whole key and -1 when it names no beat.</returns>
    private static (string Battle, int Beat) BattleAndBeat(string part)
    {
        int mark = part.LastIndexOf('#');
        return mark > 0 && int.TryParse(part.AsSpan(mark + 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int beat)
            ? (part[..mark], beat)
            : (part, -1);
    }

    /// <summary>The part of a turn that a beat's words belong to, which is the same as its messages' part.</summary>
    /// <param name="words">The words.</param>
    /// <returns>An empty string for a turn's words, or the battle and beat.</returns>
    private static string PartOf(SpokenWords words) =>
        words.Battle is null || words.Beat is null ? string.Empty : string.Concat(words.Battle, "#", words.Beat.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>Gives the key of the part that a message belongs to: empty for a turn, else the battle and beat.</summary>
    /// <param name="message">The message.</param>
    private static string PartOf(SpokenMessage message) =>
        !message.InBattle ? string.Empty : message.BattleId is null || message.Beat is null ? "?" : string.Concat(message.BattleId, "#", message.Beat.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>Builds a result for the touched parts: news is what changed, never the history that a restart brings.</summary>
    /// <param name="next">The new store.</param>
    /// <param name="isRestart">Whether the part was a restart.</param>
    /// <param name="touched">The turns, sides and parts that the part touched.</param>
    private static SpeechTaken Taken(CommanderSpeech next, bool isRestart, SortedSet<(int Turn, int Seat, string Part)> touched) => new(next, isRestart ? [] : [.. touched.Select(key => next.Dispatch(new SeatId(key.Seat), key.Turn, key.Part))]);
}
