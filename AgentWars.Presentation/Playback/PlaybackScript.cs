using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Playback;

/// <summary>A resolved turn laid out on a timeline.</summary>
/// <remarks>
/// <para>Purpose: Built once from the board before, the board after and the playback message. For any time it says what to draw, so the layers decide nothing. A row that names a unit or hex that neither board holds is skipped, and nothing throws.</para>
/// <para>When to use: When an update arrives with a playback that has something to show. See <c>doc/ux/resolution-playback.md</c>.</para>
/// <para>Expected outcome: At time 0 the moment shows the board before, and at <see cref="TotalMs"/> the board after.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlaybackScript
{
    /// <summary>One hex mark with the time it shows.</summary>
    /// <param name="Mark">The mark.</param>
    /// <param name="Start">When it appears.</param>
    /// <param name="End">When it goes.</param>
    private sealed record TimedMark(PlaybackMark Mark, double Start, double End);

    /// <summary>One dice chip with its window.</summary>
    /// <param name="Chip">The chip.</param>
    /// <param name="Start">When it appears.</param>
    /// <param name="End">When it is gone.</param>
    private sealed record TimedChip(DiceChip Chip, double Start, double End);

    /// <summary>The timing of the stages.</summary>
    private readonly PlaybackPhase _phase;

    /// <summary>The playback message.</summary>
    private readonly TurnPlayback _playback;

    /// <summary>The viewer, or null for every side.</summary>
    private readonly SeatId? _viewer;

    /// <summary>The sight lines and lost hexes beside the playback.</summary>
    private readonly PlaybackExtras _extras;

    /// <summary>The track of every unit.</summary>
    private readonly ImmutableArray<UnitTrack> _tracks;

    /// <summary>The tracks of units that were lost, which may give a wreck.</summary>
    private readonly ImmutableArray<UnitTrack> _lossTracks;

    /// <summary>The hex marks with their times.</summary>
    private readonly ImmutableArray<TimedMark> _marks;

    /// <summary>The dice chips with their windows.</summary>
    private readonly ImmutableArray<TimedChip> _chips;

    /// <summary>The units at rest of the last moment.</summary>
    private List<BoardUnit> _resting = [];

    /// <summary>The piles of <see cref="_resting"/>.</summary>
    private ImmutableArray<UnitPile> _restingPiles = [];

    /// <summary>Creates a script.</summary>
    /// <remarks>
    /// <para>Purpose: Works out timing, unit tracks, marks and chips once.</para>
    /// <para>When to use: Through <see cref="Create"/>.</para>
    /// <para>Expected outcome: A script.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The board before the turn.</param>
    /// <param name="after">The board after it.</param>
    /// <param name="playback">The playback message.</param>
    /// <param name="extras">The sight lines and lost hexes.</param>
    private PlaybackScript(IUnitBoard before, IUnitBoard after, TurnPlayback playback, PlaybackExtras extras)
    {
        _playback = playback;
        _extras = extras;
        _viewer = before.Viewer;
        _phase = new PlaybackPhase(playback, extras);
        _tracks = TracksOf(before, after, playback, _phase);
        (_chips, double chipEnd) = ChipsOf(playback, _phase, _viewer);
        _lossTracks = [.. _tracks.Where(track => track.Loss is not null)];
        _marks = MarksOf(playback, extras, _phase);
        TotalMs = Math.Max(Math.Max(_phase.TotalMs, chipEnd), _lossTracks.Select(track => track.WreckEnd ?? 0.0).DefaultIfEmpty(0.0).Max());
    }

    /// <summary>How long the playback lasts, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the stages and the fading of the dice chips.</para>
    /// <para>When to use: By the runner, to know when to show the new view.</para>
    /// <para>Expected outcome: Zero when nothing happens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double TotalMs { get; }

    /// <summary>Tells whether the playback has anything to show.</summary>
    /// <remarks>
    /// <para>Purpose: A playback never starts when it has nothing to show.</para>
    /// <para>When to use: Before starting a playback.</para>
    /// <para>Expected outcome: True when a stage has time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasContent => TotalMs > 0;

    /// <summary>The viewer that the script was made for.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the runner check that the board on screen is the one the script starts from.</para>
    /// <para>When to use: By the runner.</para>
    /// <para>Expected outcome: A seat, or null for every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? Viewer => _viewer;

    /// <summary>Every line that the playback will draw, not grown.</summary>
    /// <remarks>
    /// <para>Purpose: A stage may start with dozens of lines, and building them all in its first frame makes the picture stutter. Knowing them ahead lets the map build a few in each frame.</para>
    /// <para>When to use: Once, when the playback starts.</para>
    /// <para>Expected outcome: Each line once, with a progress of 0, in the order of the stages.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PlaybackLine> Lines =>
    [
        .. new[] { _phase.AirOutboundStart, _phase.AirReturnStart, _phase.RangedCombatStart }.SelectMany(time => LinesAt(time)).Select(line => line with { Progress = 0.0 }).Distinct(),
    ];

    /// <summary>Every mark that the playback will draw.</summary>
    /// <remarks>
    /// <para>Purpose: As for <see cref="Lines"/>.</para>
    /// <para>When to use: Once, when the playback starts.</para>
    /// <para>Expected outcome: Each mark once, in the order of their first time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PlaybackMark> Marks => [.. _marks.OrderBy(timed => timed.Start).Select(timed => timed.Mark).Distinct()];

    /// <summary>Lays a playback out on a timeline.</summary>
    /// <remarks>
    /// <para>Purpose: The only way to make a script.</para>
    /// <para>When to use: When an update has a playback.</para>
    /// <para>Expected outcome: A script. Both boards must be for the same viewer.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument. <see cref="ArgumentException"/> when the boards are for different viewers.</para>
    /// </remarks>
    /// <param name="before">The board before the turn.</param>
    /// <param name="after">The board after it.</param>
    /// <param name="playback">The playback message.</param>
    /// <param name="extras">The sight lines and lost hexes of a recorded turn, or null for none.</param>
    public static PlaybackScript Create(IUnitBoard before, IUnitBoard after, TurnPlayback playback, PlaybackExtras? extras = null)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        ArgumentNullException.ThrowIfNull(playback);
        if (before.Viewer != after.Viewer)
        {
            throw new ArgumentException("Both boards must be for the same viewer.", nameof(after));
        }

        return new PlaybackScript(before, after, playback, extras ?? PlaybackExtras.None);
    }

    /// <summary>Gives what the map draws at a time.</summary>
    /// <remarks>
    /// <para>Purpose: One call for each frame.</para>
    /// <para>When to use: Every frame while the playback runs, from one thread at a time, because the script remembers its last piles.</para>
    /// <para>Expected outcome: A moment. Times before 0 or after the end are clamped. While no unit at rest changes, every moment holds the same <see cref="PlaybackMoment.Piles"/> array, so a caller can tell that nothing has to be drawn again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsedMs">The time since the playback started.</param>
    public PlaybackMoment At(double elapsedMs)
    {
        double elapsed = Math.Clamp(elapsedMs, 0, TotalMs);
        List<BoardUnit> resting = [];
        List<PlaybackUnit> movers = [];
        foreach (UnitTrack track in _tracks)
        {
            if (track.At(elapsed) is not { Opacity: > 0 } unit)
            {
                continue;
            }

            if (unit.IsResting)
            {
                resting.Add(unit.Unit);
            }
            else
            {
                movers.Add(unit);
            }
        }

        // A track gives the same object while its unit does not change.
        if (!resting.SequenceEqual(_resting, ReferenceEqualityComparer.Instance))
        {
            _restingPiles = [.. resting.GroupBy(unit => unit.Cell).Select(group => MapBoard.PileOf(group.Key, group, _viewer)).OrderBy(pile => pile.Cell)];
            _resting = resting;
        }

        List<DiceChipMoment> chips = [];
        foreach (TimedChip timed in _chips)
        {
            double opacity = DiceChips.Opacity(elapsed, timed.Start, timed.End);
            if (opacity > 0)
            {
                chips.Add(new DiceChipMoment(timed.Chip, opacity));
            }
        }

        ImmutableArray<PlaybackMark> marks = [.. _marks.Where(timed => elapsed >= timed.Start && elapsed < timed.End).Select(timed => timed.Mark).Distinct()];
        ImmutableArray<PlaybackWreck> wrecks = [];
        if (elapsed < TotalMs)
        {
            List<PlaybackWreck>? found = null;
            foreach (UnitTrack track in _lossTracks)
            {
                if (track.WreckAt(elapsed) is { } wreck)
                {
                    (found ??= []).Add(wreck);
                }
            }

            if (found is not null)
            {
                wrecks = [.. found];
            }
        }

        return new PlaybackMoment(_restingPiles, [.. movers], LinesAt(elapsed), marks, [.. chips], elapsed >= TotalMs)
        {
            SightMs = elapsed < _phase.SightEnd ? elapsed : null,
            Wrecks = wrecks,
        };
    }

    /// <summary>Builds the track of every unit that a board or the playback names.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the two boards and the rows of the playback by unit ID. Rows for a unit that neither board holds are dropped.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: One track per unit that can be drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The board before.</param>
    /// <param name="after">The board after.</param>
    /// <param name="playback">The playback.</param>
    /// <param name="phase">The timing.</param>
    private static ImmutableArray<UnitTrack> TracksOf(IUnitBoard before, IUnitBoard after, TurnPlayback playback, PlaybackPhase phase)
    {
        FrozenDictionary<UnitId, BoardUnit> was = before.Piles.SelectMany(pile => pile.Units).ToFrozenDictionary(unit => unit.Id);
        FrozenDictionary<UnitId, BoardUnit> now = after.Piles.SelectMany(pile => pile.Units).ToFrozenDictionary(unit => unit.Id);
        Dictionary<UnitId, PlaybackMove> moves = [];
        foreach (PlaybackMove move in playback.Moves)
        {
            moves.TryAdd(move.Unit, move);
        }

        Dictionary<UnitId, PlaybackFlight> flights = MissileFlights.Find(playback, was.Values, now);
        Dictionary<UnitId, PlaybackFlight> landings = [];
        Dictionary<UnitId, PlaybackFlight> rides = [];
        foreach (PlaybackFlight flight in playback.Flights)
        {
            if (flight.Unit is { } flier)
            {
                flights.TryAdd(flier, flight);
            }

            foreach (UnitId landed in flight.Landed.IsDefault ? [] : flight.Landed)
            {
                landings.TryAdd(landed, flight);
            }

            foreach (UnitId rider in flight.Aboard.IsDefault ? [] : flight.Aboard)
            {
                rides.TryAdd(rider, flight);
            }
        }

        Dictionary<UnitId, PlaybackLoss> losses = [];
        foreach (PlaybackLoss loss in playback.Losses)
        {
            losses.TryAdd(loss.Unit, loss);
        }

        SeatId? viewer = before.Viewer;
        List<UnitTrack> tracks = [];
        foreach (UnitId id in was.Keys.Concat(now.Keys).Distinct())
        {
            BoardUnit? first = was.GetValueOrDefault(id) ?? now.GetValueOrDefault(id);
            bool late = viewer is null || first!.Owner.Seat == viewer;
            tracks.Add(new UnitTrack(phase, late)
            {
                Before = was.GetValueOrDefault(id),
                After = now.GetValueOrDefault(id),
                Move = moves.GetValueOrDefault(id),
                Flight = flights.GetValueOrDefault(id),
                Landing = landings.GetValueOrDefault(id),
                Ride = rides.GetValueOrDefault(id),
                Loss = losses.GetValueOrDefault(id),
            });
        }

        return [.. tracks];
    }

    /// <summary>Builds the dice chips and their windows.</summary>
    /// <remarks>
    /// <para>Purpose: Air dice show at air combat, ranged dice at ranged combat and melee dice at melee, each for twice its beat.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: The chips and the time the last one is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playback">The playback.</param>
    /// <param name="phase">The timing.</param>
    /// <param name="viewer">The viewer.</param>
    private static (ImmutableArray<TimedChip> Chips, double End) ChipsOf(TurnPlayback playback, PlaybackPhase phase, SeatId? viewer)
    {
        List<TimedChip> chips = [];
        double end = 0;
        (IEnumerable<AgentWars.Core.Combat.DieRoll> Dice, double Start, double Beat)[] groups =
        [
            (playback.AirDice.IsDefault ? [] : playback.AirDice, phase.AirCombatStart, phase.AirReturnStart),
            (playback.RangedDice.IsDefault ? [] : playback.RangedDice, phase.RangedCombatStart, phase.MovementStart),
            (playback.MeleeDice.IsDefault ? [] : playback.MeleeDice, phase.MeleeCombatStart, phase.TotalMs),
        ];
        foreach ((IEnumerable<AgentWars.Core.Combat.DieRoll> dice, double start, double beat) in groups)
        {
            (double from, double to) = DiceChips.WindowOf(start, beat);
            if (to <= from)
            {
                continue;
            }

            ImmutableArray<DiceChip> built = DiceChips.Build(dice, viewer);
            chips.AddRange(built.Select(chip => new TimedChip(chip, from, to)));
            end = built.IsEmpty ? end : Math.Max(end, to);
        }

        return ([.. chips], end);
    }

    /// <summary>Lists the marked hexes with their times.</summary>
    /// <remarks>
    /// <para>Purpose: Combat shows at the hexes that were fired at or fought over, and a loss at the hex where it happened, during its stage. Missiles share the air stages, and hexes lost without a fight show with melee combat.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: One entry per mark.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playback">The playback.</param>
    /// <param name="extras">The hexes lost without a fight.</param>
    /// <param name="phase">The timing.</param>
    private static ImmutableArray<TimedMark> MarksOf(TurnPlayback playback, PlaybackExtras extras, PlaybackPhase phase)
    {
        List<TimedMark> marks = [];
        void Combat(HexCell cell, double start, double end) => marks.Add(new TimedMark(new PlaybackMark(cell, PlaybackMarkKind.Combat), start, end));
        foreach (PlaybackLaunch launch in playback.Launches)
        {
            Combat(launch.Target, phase.AirCombatStart, phase.AirReturnStart);
        }

        foreach (PlaybackFlight flight in playback.Flights)
        {
            // An air drop is no attack, so only its dice, if any were rolled over its target, show combat there.
            if (flight.Landed.IsEmpty && flight.Aboard.IsEmpty)
            {
                Combat(flight.To, phase.AirCombatStart, phase.AirReturnStart);
            }
        }

        foreach (AgentWars.Core.Combat.DieRoll die in playback.AirDice)
        {
            Combat(die.Cell, phase.AirCombatStart, phase.AirReturnStart);
        }

        foreach (PlaybackShot shot in playback.Shots)
        {
            Combat(shot.To, phase.RangedCombatStart, phase.MovementStart);
        }

        foreach (AgentWars.Core.Combat.DieRoll die in playback.RangedDice)
        {
            Combat(die.Cell, phase.RangedCombatStart, phase.MovementStart);
        }

        foreach (AgentWars.Core.Combat.DieRoll die in playback.MeleeDice)
        {
            Combat(die.Cell, phase.MeleeCombatStart, phase.TotalMs);
        }

        foreach (HexCell cell in extras.LostHexes.IsDefault ? [] : extras.LostHexes)
        {
            Combat(cell, phase.MeleeCombatStart, phase.TotalMs);
        }

        AddEarlyMarks(marks, playback, phase);

        foreach (PlaybackLoss loss in playback.Losses)
        {
            marks.Add(new TimedMark(new PlaybackMark(loss.Cell, PlaybackMarkKind.Loss), CasualtyStart(loss.Stage, phase), phase.LossEnd(loss.Stage)));
        }

        return [.. marks];
    }

    /// <summary>Adds the marks that the reference draws early when no ranged fire happened.</summary>
    /// <remarks>
    /// <para>Purpose: Copies <c>rangedCombatHexes ?? combatHexes</c> and its casualty twin, a bug of the reference. Without ranged fire the ranged combat stage marks the hexes of the melee dice, and without a ranged loss the ranged casualty stage marks the hexes of the air and melee losses. Each lasts only its own stage.</para>
    /// <para>When to use: By <see cref="MarksOf"/>.</para>
    /// <para>Expected outcome: Marks added to the list. Nothing is added when ranged fire or a ranged loss exists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="marks">The list to add to.</param>
    /// <param name="playback">The playback.</param>
    /// <param name="phase">The timing.</param>
    private static void AddEarlyMarks(List<TimedMark> marks, TurnPlayback playback, PlaybackPhase phase)
    {
        if (playback.Shots.IsDefaultOrEmpty && playback.RangedDice.IsDefaultOrEmpty)
        {
            marks.AddRange(playback.MeleeDice.Select(die => new TimedMark(new PlaybackMark(die.Cell, PlaybackMarkKind.Combat), phase.RangedCombatStart, phase.RangedCasualtyStart)));
        }

        if (!playback.Losses.Any(loss => loss.Stage == PlaybackStage.Ranged))
        {
            marks.AddRange(playback.Losses.Where(loss => loss.Stage is PlaybackStage.Air or PlaybackStage.Melee)
                .Select(loss => new TimedMark(new PlaybackMark(loss.Cell, PlaybackMarkKind.Loss), phase.RangedCasualtyStart, phase.MovementStart)));
        }
    }

    /// <summary>Gives when the casualty time of a stage starts.</summary>
    /// <remarks>
    /// <para>Purpose: A loss mark shows during the casualty time only.</para>
    /// <para>When to use: By <see cref="MarksOf"/>.</para>
    /// <para>Expected outcome: A time in milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stage">The stage.</param>
    /// <param name="phase">The timing.</param>
    private static double CasualtyStart(PlaybackStage stage, PlaybackPhase phase) => stage switch
    {
        PlaybackStage.Missiles or PlaybackStage.Air => phase.AirCasualtyStart,
        PlaybackStage.Ranged => phase.RangedCasualtyStart,
        PlaybackStage.Movement => phase.MovementStart,
        _ => phase.MeleeCasualtyStart,
    };

    /// <summary>Lists the lines that show at a time.</summary>
    /// <remarks>
    /// <para>Purpose: Launches and outbound flights grow during the outbound stage, returning flights during the return stage, and shots during ranged combat. A row with no known origin draws no line.</para>
    /// <para>When to use: By <see cref="At"/>.</para>
    /// <para>Expected outcome: The visible lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The time.</param>
    private ImmutableArray<PlaybackLine> LinesAt(double elapsed)
    {
        List<PlaybackLine> lines = [];
        if (elapsed >= _phase.AirOutboundStart && elapsed < _phase.AirCombatStart)
        {
            double progress = PlaybackPhase.Progress(elapsed, _phase.AirOutboundStart, _phase.AirCombatStart);
            lines.AddRange(_playback.Launches.Where(launch => launch.From is not null)
                .Select(launch => new PlaybackLine(PlaybackLineKind.Launch, launch.Owner, launch.From!.Value, launch.Target, progress, false)));
        }

        foreach (PlaybackFlight flight in _playback.Flights.Where(flight => flight.From is not null))
        {
            if (elapsed >= _phase.AirOutboundStart && elapsed < _phase.AirCombatStart)
            {
                double progress = PlaybackPhase.Progress(elapsed, _phase.AirOutboundStart, _phase.AirCombatStart);
                lines.Add(new PlaybackLine(PlaybackLineKind.Outbound, flight.Owner, flight.From!.Value, flight.To, progress, true));
            }
            else if (flight.Returns && elapsed >= _phase.AirReturnStart && elapsed < _phase.AirEnd)
            {
                double progress = PlaybackPhase.Progress(elapsed, _phase.AirReturnStart, _phase.AirEnd);
                lines.Add(new PlaybackLine(PlaybackLineKind.Return, flight.Owner, flight.To, flight.From!.Value, progress, false));
            }
        }

        if (elapsed >= _phase.RangedCombatStart && elapsed < _phase.RangedCasualtyStart)
        {
            double progress = PlaybackPhase.Progress(elapsed, _phase.RangedCombatStart, _phase.RangedCasualtyStart);
            lines.AddRange(_playback.Shots.Where(shot => shot.From is not null)
                .Select(shot => new PlaybackLine(PlaybackLineKind.Shot, shot.Owner, shot.From!.Value, shot.To, progress, shot.FromAir)));
        }

        return [.. lines];
    }
}
