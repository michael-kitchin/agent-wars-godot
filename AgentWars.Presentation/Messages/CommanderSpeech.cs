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
    public ImmutableDictionary<(SeatId Seat, int Turn), ImmutableArray<SpokenMessage>> Lines { get; init; } = ImmutableDictionary<(SeatId Seat, int Turn), ImmutableArray<SpokenMessage>>.Empty;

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
        SortedSet<(int Turn, int Seat)> touched = [];
        foreach (SpokenWords part in words)
        {
            kept = kept.SetItem((part.From, part.Turn), part);
            touched.Add((part.Turn, part.From.Number));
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
        ImmutableDictionary<(SeatId Seat, int Turn), ImmutableArray<SpokenMessage>> kept = isRestart ? Lines.Clear() : Lines;
        SortedSet<(int Turn, int Seat)> touched = [];
        foreach (SpokenMessage message in messages)
        {
            (SeatId From, int Turn) key = (message.From, message.Turn);
            kept = kept.SetItem(key, kept.TryGetValue(key, out ImmutableArray<SpokenMessage> before) ? before.Add(message) : [message]);
            touched.Add((message.Turn, message.From.Number));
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
    public CommanderDispatch Dispatch(SeatId seat, int turn)
    {
        Words.TryGetValue((seat, turn), out SpokenWords? words);
        ImmutableArray<SpokenMessage> written = Lines.TryGetValue((seat, turn), out ImmutableArray<SpokenMessage> found) ? found : [];
        ImmutableArray<SpokenLine> lines = [.. written
            .Select(message => (message.To, Text: CommanderDispatch.Prose(message.Text)))
            .Where(row => row.Text is not null)
            .Select(row => new SpokenLine(row.To, row.Text!))];
        return new CommanderDispatch(seat, turn, CommanderDispatch.Prose(words?.Broadcast), CommanderDispatch.Prose(words?.Strategy), lines);
    }

    /// <summary>Lists every dispatch that has prose.</summary>
    /// <remarks>
    /// <para>Purpose: The Reports tab and a late join read them all.</para>
    /// <para>When to use: When a screen needs every turn.</para>
    /// <para>Expected outcome: The dispatches, oldest turn first and then in side order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The dispatches.</returns>
    public ImmutableArray<CommanderDispatch> All()
    {
        SortedSet<(int Turn, int Seat)> keys = [.. Words.Keys.Select(key => (key.Turn, key.Seat.Number)), .. Lines.Keys.Select(key => (key.Turn, key.Seat.Number))];
        return [.. keys.Select(key => Dispatch(new SeatId(key.Seat), key.Turn)).Where(dispatch => dispatch.HasProse)];
    }

    /// <summary>Builds a result for the touched keys.</summary>
    /// <remarks>
    /// <para>Purpose: News is what changed, never the history that a restart brings.</para>
    /// <para>When to use: By the two Take methods.</para>
    /// <para>Expected outcome: The result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="next">The new store.</param>
    /// <param name="isRestart">Whether the part was a restart.</param>
    /// <param name="touched">The turns and sides that the part touched.</param>
    /// <returns>The result.</returns>
    private static SpeechTaken Taken(CommanderSpeech next, bool isRestart, SortedSet<(int Turn, int Seat)> touched) => new(next, isRestart ? [] : [.. touched.Select(key => next.Dispatch(new SeatId(key.Seat), key.Turn))]);
}
