using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>Sends every human client the broadcasts and strategy notes of the AI commanders.</summary>
/// <remarks>
/// <para>Purpose: Works like <see cref="MessageFeed"/>: it remembers what each client has, sends only what is new or changed after each settled commander, and sends everything on the first flush after a connection, in parts. Every client that holds a seat or observes gets all of it, as the reference's one human sees it, and a client with no role gets nothing.</para>
/// <para>When to use: One for a session, flushed with the message feed.</para>
/// <para>Expected outcome: A line is sent again when a second consultation in a turn replaced its text. The notes of a knocked-out commander stay. Only the strategy text of a turn note is sent, never the message or the loss summaries in it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match whose commanders speak.</param>
/// <param name="claims">The seats and their holders.</param>
/// <param name="observers">The clients that observe.</param>
internal sealed class WordsFeed(HostedMatch match, SeatClaims claims, Observers observers)
{
    /// <summary>The most lines in one update.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps an update far under the limit of a socket line.</para>
    /// <para>When to use: By <see cref="Flush"/>.</para>
    /// <para>Expected outcome: One hundred.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int PartLines = 100;

    /// <summary>The most characters in one update.</summary>
    /// <remarks>
    /// <para>Purpose: A strategy note of a few thousand characters keeps a part far under the limit of a socket line.</para>
    /// <para>When to use: By <see cref="Flush"/>.</para>
    /// <para>Expected outcome: A part holds at most this many characters, or one line when that line is longer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int PartCharacters = 250_000;

    /// <summary>The lines each client has had, by speaker, turn, battle and beat, so only new or changed lines are sent again.</summary>
    private readonly Dictionary<ClientConnection, Dictionary<(SeatId From, int Turn, string? Battle, int? Beat), CommanderWords>> _sent = [];

    /// <summary>The lines last read from each commander's memory, kept with that memory so they are read again only when it changes.</summary>
    private readonly Dictionary<SeatId, (CommanderMemory Memory, bool Hidden, ImmutableArray<CommanderWords> Lines)> _read = [];

    /// <summary>The beat entries each commander has had while this host ran, in the order they first came.</summary>
    /// <remarks>
    /// <para>Purpose: The start of a battle clears the strategies of earlier battles from the commander's memory, and drops the beats that had no broadcast, so that the commander's next prompt forgets them. The players were already shown those words, and reading the cleared memory would send every earlier beat again as changed.</para>
    /// <para>When to use: By <see cref="Beats"/>.</para>
    /// <para>Expected outcome: Each beat keeps the last strategy and broadcast that it had.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<SeatId, List<BattleBeatEntry>> _beats = [];

    /// <summary>Sends each client what it has not had.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the commanders' memories and sends the difference.</para>
    /// <para>When to use: After every view that the session sends.</para>
    /// <para>Expected outcome: Each human client has every line once, and again when its text changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Flush()
    {
        ImmutableArray<CommanderWords> all = Read(match.State);
        HashSet<ClientConnection> clients = [.. claims.Holders.Select(holder => holder.Value), .. observers.Watching.Select(entry => entry.Client)];
        foreach (ClientConnection client in clients)
        {
            Feed(client, ForClient(client, all));
        }
    }

    /// <summary>Forgets what a client has had.</summary>
    /// <remarks>
    /// <para>Purpose: A client that comes back starts with the whole history.</para>
    /// <para>When to use: When a client's connection ends.</para>
    /// <para>Expected outcome: The next flush after a new connection sends everything.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client that left.</param>
    public void Forget(ClientConnection client) => _sent.Remove(client);

    /// <summary>Reads the words of every AI commander.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the memories into lines, once for each memory that changed since the last read.</para>
    /// <para>When to use: By <see cref="Flush"/>.</para>
    /// <para>Expected outcome: The lines of every AI seat, by seat, turn and beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <returns>The lines.</returns>
    private ImmutableArray<CommanderWords> Read(MatchState state)
    {
        ImmutableArray<CommanderWords>.Builder lines = ImmutableArray.CreateBuilder<CommanderWords>();
        foreach (MatchSeat seat in state.Seats)
        {
            bool hidden = StandIns.StandInPrivacy.Hides(state, seat);
            if (!_read.TryGetValue(seat.Id, out (CommanderMemory Memory, bool Hidden, ImmutableArray<CommanderWords> Lines) known) || !ReferenceEquals(known.Memory, seat.Memory) || known.Hidden != hidden)
            {
                known = (seat.Memory, hidden, Lines(seat, Beats(seat), hidden));
                _read[seat.Id] = known;
            }

            lines.AddRange(known.Lines);
        }

        return lines.ToImmutable();
    }

    /// <summary>Makes the lines of one commander.</summary>
    /// <remarks>
    /// <para>Purpose: Pairs the strategy text and the broadcast of each turn. Only the strategy text of a turn note is used.</para>
    /// <para>When to use: When a commander's memory changed.</para>
    /// <para>Expected outcome: One line for each turn that has a text, oldest first, then one for each beat of a battle that has a text, in the order the beats came.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="beats">The commander's beat entries, from <see cref="Beats"/>.</param>
    /// <param name="hidden">Whether the seat belongs to a person, so that its strategy notes stay unread until the match ends.</param>
    /// <returns>The lines.</returns>
    private static ImmutableArray<CommanderWords> Lines(MatchSeat seat, IReadOnlyList<BattleBeatEntry> beats, bool hidden)
    {
        Dictionary<int, string> strategies = [];
        foreach (TurnNote note in seat.Memory.TurnNotes.Where(candidate => !hidden && !string.IsNullOrWhiteSpace(candidate.StrategyText)))
        {
            strategies[note.TurnNumber] = note.StrategyText!;
        }

        Dictionary<int, string> broadcasts = [];
        foreach (Broadcast broadcast in seat.Memory.Broadcasts.Where(candidate => !string.IsNullOrWhiteSpace(candidate.Body)))
        {
            broadcasts[broadcast.TurnNumber] = broadcast.Body;
        }

        IEnumerable<CommanderWords> turns = strategies.Keys.Union(broadcasts.Keys).Order().Select(turn => new CommanderWords(seat.Id, turn, broadcasts.GetValueOrDefault(turn), strategies.GetValueOrDefault(turn)));
        // A battle's beats keep their broadcast and strategy apart from the turn's, and the reference's pool shows them as they settle.
        IEnumerable<CommanderWords> beatLines = beats
            .Select(entry => (Entry: entry, Broadcast: string.IsNullOrWhiteSpace(entry.Propaganda) ? null : entry.Propaganda, Strategy: hidden || string.IsNullOrWhiteSpace(entry.Strategy) ? null : entry.Strategy))
            .Where(row => row.Broadcast is not null || row.Strategy is not null)
            .Select(row => new CommanderWords(seat.Id, row.Entry.StrategicTurn, row.Broadcast, row.Strategy) { Battle = row.Entry.Battle.Value, Beat = row.Entry.Beat });
        return [.. turns, .. beatLines];
    }

    /// <summary>Merges a commander's beat entries into those it had, and gives them all.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the words of a beat that the memory cleared (see <see cref="_beats"/>).</para>
    /// <para>When to use: Before a commander's lines are made.</para>
    /// <para>Expected outcome: A beat that the memory still holds takes its newer texts, and a cleared strategy or a blank broadcast keeps the earlier one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The commander's seat.</param>
    /// <returns>The entries, in the order they first came.</returns>
    private List<BattleBeatEntry> Beats(MatchSeat seat)
    {
        if (!_beats.TryGetValue(seat.Id, out List<BattleBeatEntry>? kept))
        {
            kept = [];
            _beats[seat.Id] = kept;
        }

        MergeBeats(kept, seat.Memory.BattleBeats);
        return kept;
    }

    /// <summary>Merges beat entries into those kept.</summary>
    /// <remarks>
    /// <para>Purpose: The rule of <see cref="Beats"/>, apart from the feed so that it can be tested alone.</para>
    /// <para>When to use: By <see cref="Beats"/>.</para>
    /// <para>Expected outcome: A new beat is added at the end. A known beat takes the newer texts, and keeps its strategy when the newer is null and its broadcast when the newer is blank.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kept">The entries kept, which are changed.</param>
    /// <param name="entries">The entries of the memory.</param>
    internal static void MergeBeats(List<BattleBeatEntry> kept, ImmutableArray<BattleBeatEntry> entries)
    {
        foreach (BattleBeatEntry entry in entries)
        {
            int index = kept.FindIndex(old => old.Battle == entry.Battle && old.Beat == entry.Beat);
            if (index < 0)
            {
                kept.Add(entry);
                continue;
            }

            BattleBeatEntry old = kept[index];
            kept[index] = entry with { Strategy = entry.Strategy ?? old.Strategy, Propaganda = string.IsNullOrWhiteSpace(entry.Propaganda) ? old.Propaganda : entry.Propaganda };
        }
    }

    /// <summary>Adds the notes that the stand-in wrote for a player's own seat.</summary>
    /// <remarks>
    /// <para>Purpose: Nobody else may read them before the match ends, but the seat's own player may once they have the seat back.</para>
    /// <para>When to use: For each client, before its lines are compared with what it was sent.</para>
    /// <para>Expected outcome: The same lines, with the strategy texts of the client's own seat when a person plays it again. Stances, postures and agreement records stay hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="all">The lines that everyone may read.</param>
    private ImmutableArray<CommanderWords> ForClient(ClientConnection client, ImmutableArray<CommanderWords> all)
    {
        if (claims.SeatOf(client) is not { } own || match.State.Seats.FirstOrDefault(seat => seat.Id == own) is not { Kind: SeatKind.Human } row)
        {
            return all;
        }

        ImmutableArray<CommanderWords> notes = Lines(row, Beats(row), false);
        return notes.IsEmpty ? all : [.. all.Where(line => line.From != own), .. notes];
    }

    /// <summary>Sends one client what is new for it.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the lines with what the client has had.</para>
    /// <para>When to use: For each client, on every flush.</para>
    /// <para>Expected outcome: Nothing for a client that is up to date. A first flush sends a whole history, with its restart flag, even when it is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="all">Every line.</param>
    private void Feed(ClientConnection client, ImmutableArray<CommanderWords> all)
    {
        bool first = !_sent.TryGetValue(client, out Dictionary<(SeatId From, int Turn, string? Battle, int? Beat), CommanderWords>? known);
        if (first)
        {
            known = [];
            _sent[client] = known;
        }

        ImmutableArray<CommanderWords> fresh = [.. all.Where(line => !known!.TryGetValue(Key(line), out CommanderWords? had) || had != line)];
        if (fresh.IsEmpty && !first)
        {
            return;
        }

        foreach (CommanderWords line in fresh)
        {
            known![Key(line)] = line;
        }

        GameLog.Debug("Sending {0} commander lines, {1}", fresh.Length, first ? "a whole history" : "the new ones");
        Send(client, fresh, first);
    }

    /// <summary>Sends lines in parts.</summary>
    /// <remarks>
    /// <para>Purpose: A part holds at most 100 lines and 250,000 characters.</para>
    /// <para>When to use: By <see cref="Feed"/>.</para>
    /// <para>Expected outcome: One update for each part, the first with the restart flag when the history is whole.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="restart">Whether this is a whole history.</param>
    private static void Send(ClientConnection client, ImmutableArray<CommanderWords> lines, bool restart)
    {
        if (lines.IsEmpty)
        {
            client.Send(new CommanderWordsUpdate(restart, []));
            return;
        }

        int start = 0;
        while (start < lines.Length)
        {
            int end = start;
            int characters = 0;
            while (end < lines.Length && end - start < PartLines && (end == start || characters + Size(lines[end]) <= PartCharacters))
            {
                characters += Size(lines[end]);
                end++;
            }

            client.Send(new CommanderWordsUpdate(restart && start == 0, [.. lines.Skip(start).Take(end - start)]));
            start = end;
        }
    }

    /// <summary>The key that a line replaces an earlier one by.</summary>
    /// <param name="line">The line.</param>
    private static (SeatId From, int Turn, string? Battle, int? Beat) Key(CommanderWords line) => (line.From, line.TurnNumber, line.Battle, line.Beat);

    /// <summary>Counts the characters of a line.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a part under the character cap.</para>
    /// <para>When to use: By <see cref="Send"/>.</para>
    /// <para>Expected outcome: The length of the broadcast and the strategy note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    /// <returns>The characters.</returns>
    private static int Size(CommanderWords line) => (line.Broadcast?.Length ?? 0) + (line.Strategy?.Length ?? 0);
}
