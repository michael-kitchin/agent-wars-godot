using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Timelines;
using AgentWars.Core.Views;
using AgentWars.Host.Recording;

namespace AgentWars.Host.Replay;

/// <summary>Keeps which people's seats saw each recorded beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: A seat's list of playback steps must not need the frames of beats that it did not see. Reading them takes seconds, holds up saves, and the time of an answer would tell the seat how much it is not shown. So the answer is kept in memory and made apart from any request.</para>
/// <para>When to use: One for each session. A running match notes each beat as it writes it, and a loaded one is filled before it serves any player.</para>
/// <para>Expected outcome: A seat that fights a battle saw all its beats. Any other seat of a person saw the beats whose frame passes <see cref="BattleViews.Sees"/>. A beat that is not kept, or whose frame does not read, counts as not seen.</para>
/// <para>Exceptions: None. All members are safe to call from any thread.</para>
/// </remarks>
/// <param name="map">The match's map.</param>
public sealed class BattleSightIndex(GameMap map)
{
    /// <summary>Guards the two tables, which the session writes and the replay workers read.</summary>
    private readonly Lock _gate = new();

    /// <summary>The parties of each battle, by its ID. A party sees every beat, so no frame is read for it.</summary>
    private readonly Dictionary<string, BattleParties> _parties = new(StringComparer.Ordinal);

    /// <summary>The seats of people that saw each beat without fighting or while fighting.</summary>
    private readonly Dictionary<(string Battle, int Beat), ImmutableHashSet<SeatId>> _seen = [];

    /// <summary>Keeps what the people's seats see of the open battle at its present beat.</summary>
    /// <remarks>
    /// <para>Purpose: The state in memory answers sight far faster than a stored frame.</para>
    /// <para>When to use: With the state that is about to be written with a frame. A beat that is written again is noted again, and the later note replaces the earlier.</para>
    /// <para>Expected outcome: Nothing when no battle is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    public void Note(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Battle is not { } battle)
        {
            return;
        }

        ImmutableHashSet<SeatId> saw = [.. People(state).Where(seat => BattleViews.Sees(map, state, battle, seat))];
        lock (_gate)
        {
            _parties[battle.Id.Value] = battle.Parties;
            _seen[(battle.Id.Value, battle.Beat)] = saw;
        }
    }

    /// <summary>Tells whether a seat saw a beat.</summary>
    /// <remarks>
    /// <para>Purpose: The one question that a seat's list of steps asks.</para>
    /// <para>When to use: For a seat of a person, about a beat.</para>
    /// <para>Expected outcome: True for a party of the battle, or for a seat that the beat was noted with. False for a turn, an unknown beat and a beat whose frame did not read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="step">The beat.</param>
    public bool SawBeat(SeatId seat, TimelineStep step)
    {
        if (step.Battle is not { } battle)
        {
            return false;
        }

        lock (_gate)
        {
            return (_parties.TryGetValue(battle, out BattleParties? parties) && Fights(parties, seat))
                || (_seen.TryGetValue((battle, step.Beat), out ImmutableHashSet<SeatId>? saw) && saw.Contains(seat));
        }
    }

    /// <summary>Completes the index of a loaded match from its file.</summary>
    /// <remarks>
    /// <para>Purpose: A load holds no note of the beats of earlier sessions. It must be complete before the session writes or serves, so that no request ever waits for it.</para>
    /// <para>When to use: Once, on a loaded match that plays on. The frames of a battle are read only when some person's seat did not fight it, or when its start was not recorded. They are read a few at a time on the file's writer and restored on workers, at most half the processors.</para>
    /// <para>Expected outcome: The number of frames read. A frame that does not read is logged by its turn only and skipped, and a store with no records leaves the index empty.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when cancelled.</para>
    /// </remarks>
    /// <param name="store">The store of the match file.</param>
    /// <param name="state">The loaded match, which says which seats are people's.</param>
    /// <param name="cancellationToken">Cancels the fill.</param>
    public async Task<int> FillAsync(IMatchStore store, MatchState state, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(state);
        ImmutableArray<SeatId> people = [.. People(state)];
        List<TimelineStep> wanted;
        try
        {
            wanted = await store.ReadRecordsAsync(reader => BeatsToRead(reader, people), cancellationToken).ConfigureAwait(false);
        }
        catch (MatchStorageException exception)
        {
            GameLog.Error("The beats of the match could not be listed ({0})", exception.GetType().Name);
            return 0;
        }

        int workers = Math.Max(1, Environment.ProcessorCount / 2);
        int read = 0;
        foreach (TimelineStep[] batch in wanted.Chunk(workers))
        {
            cancellationToken.ThrowIfCancellationRequested();
            (TimelineStep Step, PackedFrame Frame)[] frames = await store.ReadRecordsAsync(reader => Take(reader, batch), cancellationToken).ConfigureAwait(false);
            read += frames.Length;
            var options = new ParallelOptions { MaxDegreeOfParallelism = workers, CancellationToken = cancellationToken };
            await Task.Run(() => Parallel.ForEach(frames, options, entry => Keep(entry.Step, entry.Frame, people)), cancellationToken).ConfigureAwait(false);
        }

        GameLog.Debug("{0} frames of earlier beats were read for the playback", read);
        return read;
    }

    /// <summary>The seats of people in a state.</summary>
    private static IEnumerable<SeatId> People(MatchState state) => state.Seats.Where(seat => seat.CountsAsHuman).Select(seat => seat.Id);

    /// <summary>Whether a seat is a party of a battle.</summary>
    private static bool Fights(BattleParties parties, SeatId seat) => parties.Lead == Owner.Of(seat) || parties.Opposing == Owner.Of(seat);

    /// <summary>Keeps each battle's parties and lists the beats whose frames must be read.</summary>
    /// <remarks>
    /// <para>Purpose: Runs on the writer's loop, where only the events and the frame marks are read.</para>
    /// <para>When to use: By <see cref="FillAsync"/>.</para>
    /// <para>Expected outcome: The beats of every battle that some person's seat did not fight, or whose parties are unknown.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for a key that does not read.</para>
    /// </remarks>
    private List<TimelineStep> BeatsToRead(MatchRecordReader reader, ImmutableArray<SeatId> people)
    {
        foreach (StepEvent started in reader.EventsOfType(RecordTypes.BattleStarted))
        {
            try
            {
                BattleStartedFacts facts = reader.Payload<BattleStartedFacts>(started.Row);
                lock (_gate)
                {
                    _parties[facts.Battle.Value] = facts.Parties;
                }
            }
            catch (MatchStorageException)
            {
                // The battle's frames are read below, because its parties are unknown.
                GameLog.Error("The start of a battle of turn {0} could not be read", started.Step.Turn);
            }
        }

        if (people.IsEmpty)
        {
            return [];
        }

        lock (_gate)
        {
            return
            [
                .. reader.FrameMarks()
                    .Select(mark => mark.Step)
                    .Where(step => step.IsBeat && !(_parties.TryGetValue(step.Battle!, out BattleParties? parties) && people.All(seat => Fights(parties, seat))))
                    .Distinct(),
            ];
        }
    }

    /// <summary>Takes the stored bytes of a few frames.</summary>
    private static (TimelineStep Step, PackedFrame Frame)[] Take(MatchRecordReader reader, TimelineStep[] batch)
    {
        List<(TimelineStep, PackedFrame)> frames = [];
        foreach (TimelineStep step in batch)
        {
            if (reader.PackedFrameAt(new StepKey(step.Turn, new BattleId(step.Battle!), step.Beat)) is { } frame)
            {
                frames.Add((step, frame));
            }
        }

        return [.. frames];
    }

    /// <summary>Restores one frame and keeps which people saw its beat.</summary>
    private void Keep(TimelineStep step, PackedFrame frame, ImmutableArray<SeatId> people)
    {
        try
        {
            MatchState state = frame.Restore(map);
            if (state.Battle is { } battle && string.Equals(battle.Id.Value, step.Battle, StringComparison.Ordinal) && battle.Beat == step.Beat)
            {
                ImmutableHashSet<SeatId> saw = [.. people.Where(seat => BattleViews.Sees(map, state, battle, seat))];
                lock (_gate)
                {
                    _seen[(step.Battle!, step.Beat)] = saw;
                }
            }
        }
        catch (Exception exception) when (exception is not (OutOfMemoryException or OperationCanceledException))
        {
            // The exception's text can quote the file, so only its type is logged.
            GameLog.Error("A beat of turn {0} could not be read, so it counts as not seen ({1})", step.Turn, exception.GetType().Name);
        }
    }
}
