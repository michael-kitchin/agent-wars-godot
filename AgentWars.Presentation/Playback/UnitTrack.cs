using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Playback;

/// <summary>Where one unit is at every time of a playback.</summary>
/// <remarks>
/// <para>Purpose: Holds every rule for one unit: where it stands, when it glides, flies, fades, lands or switches.</para>
/// <para>When to use: One per unit that either board or the playback names, built by <see cref="PlaybackScript"/>.</para>
/// <para>Expected outcome: <see cref="At"/> gives the unit to draw, or null when nothing is drawn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class UnitTrack
{
    /// <summary>The timing of the playback.</summary>
    private readonly PlaybackPhase _phase;

    /// <summary>Whether the unit's switch waits for the end of all stages.</summary>
    private readonly bool _switchesLate;

    /// <summary>The unit that <see cref="_standing"/> was made from.</summary>
    private BoardUnit? _standingOf;

    /// <summary>The last drawing of the unit at rest, which is given again while it does not change.</summary>
    private PlaybackUnit? _standing;

    /// <summary>Creates a track.</summary>
    /// <remarks>
    /// <para>Purpose: Collects what the two boards and the playback say about the unit.</para>
    /// <para>When to use: By <see cref="PlaybackScript"/>.</para>
    /// <para>Expected outcome: A track.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="phase">The timing.</param>
    /// <param name="switchesLate">True for own units and for a viewer of every side, whose new or missing units come from building, hiring or desertion.</param>
    public UnitTrack(PlaybackPhase phase, bool switchesLate)
    {
        _phase = phase;
        _switchesLate = switchesLate;
    }

    /// <summary>The unit on the board before the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Where and whose it was.</para>
    /// <para>When to use: Set when the track is built.</para>
    /// <para>Expected outcome: The unit, or null when the viewer did not see it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BoardUnit? Before { get; init; }

    /// <summary>The unit on the board after the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Where and whose it is.</para>
    /// <para>When to use: Set when the track is built.</para>
    /// <para>Expected outcome: The unit, or null when it is gone or not seen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BoardUnit? After { get; init; }

    /// <summary>The unit's move, if the playback has one.</summary>
    /// <remarks>
    /// <para>Purpose: Drives the movement stage.</para>
    /// <para>When to use: Set when the track is built.</para>
    /// <para>Expected outcome: The move or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlaybackMove? Move { get; init; }

    /// <summary>The flight of this unit, if it flew.</summary>
    /// <remarks>
    /// <para>Purpose: A unit on a flight is drawn by the flight.</para>
    /// <para>When to use: Set when the track is built.</para>
    /// <para>Expected outcome: The flight or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlaybackFlight? Flight { get; init; }

    /// <summary>The flight that put this unit down, if it landed.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry stands on the target from the end of the air stage.</para>
    /// <para>When to use: Set when the track is built.</para>
    /// <para>Expected outcome: The flight or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlaybackFlight? Landing { get; init; }

    /// <summary>The flight that this unit rode on, if its carrier flew.</summary>
    /// <remarks>
    /// <para>Purpose: A passenger is away with its carrier, also one that boarded this turn and is aboard in no earlier view.</para>
    /// <para>When to use: Set when the track is built. Only the owner and observers of every side are told who was aboard.</para>
    /// <para>Expected outcome: The flight or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlaybackFlight? Ride { get; init; }

    /// <summary>The unit's loss, if it was lost.</summary>
    /// <remarks>
    /// <para>Purpose: A lost unit stands until its stage's casualty time ends.</para>
    /// <para>When to use: Set when the track is built.</para>
    /// <para>Expected outcome: The loss or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlaybackLoss? Loss { get; init; }

    /// <summary>Gives the unit to draw at a time.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that decides where a unit is during a playback.</para>
    /// <para>When to use: For every track, every frame.</para>
    /// <para>Expected outcome: The unit to draw, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The time since the playback started.</param>
    public PlaybackUnit? At(double elapsed)
    {
        PlaybackUnit? unit = Position(elapsed);
        return unit is not null && Loss is { } loss && elapsed >= _phase.LossEnd(loss.Stage) ? null : unit;
    }

    /// <summary>Gives the wreck of the unit's lost coin at a time.</summary>
    /// <remarks>
    /// <para>Purpose: The coin stays drawn until its stage's loss time ends and then plays as a wreck, at the cell where it stood just before. A coin that was mid-path uses the path's cell nearest where it was.</para>
    /// <para>When to use: For every track with a loss, every frame.</para>
    /// <para>Expected outcome: The wreck from the end of the loss time until <see cref="WreckMotion.Seconds"/> later, or null. A unit that was not drawn then, such as one carried by an aircraft, has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The time since the playback started.</param>
    public PlaybackWreck? WreckAt(double elapsed)
    {
        if (Loss is not { } loss)
        {
            return null;
        }

        double start = _phase.LossEnd(loss.Stage);
        if (elapsed < start || elapsed >= start + (WreckMotion.Seconds * 1000.0) || Position(start - 1) is not { } last)
        {
            return null;
        }

        int index = last.Path.Length <= 1 ? 0 : (int)Math.Round(last.Along * (last.Path.Length - 1));
        return new PlaybackWreck(last.Unit, last.Path[Math.Clamp(index, 0, last.Path.Length - 1)], (elapsed - start) / (WreckMotion.Seconds * 1000.0));
    }

    /// <summary>Gives when the unit's wreck has finished playing.</summary>
    /// <remarks>
    /// <para>Purpose: A wreck of the last stage plays after the stages end, so the playback runs on until it is done.</para>
    /// <para>When to use: By <see cref="PlaybackScript"/> when it works out its length.</para>
    /// <para>Expected outcome: The time in milliseconds, or null when the unit has no wreck.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? WreckEnd => Loss is { } loss && WreckAt(_phase.LossEnd(loss.Stage)) is not null ? _phase.LossEnd(loss.Stage) + (WreckMotion.Seconds * 1000.0) : null;

    /// <summary>Works out the unit's place, ignoring its loss.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the rule that applies to this unit. Infantry that landed and then moved on lands first and moves from the movement stage on.</para>
    /// <para>When to use: By <see cref="At"/>.</para>
    /// <para>Expected outcome: The unit or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The time.</param>
    private PlaybackUnit? Position(double elapsed)
    {
        if (Before is null && After is null)
        {
            return null;
        }

        if (Landing is { } landing && (Move is null || elapsed <= _phase.MovementStart))
        {
            return Landed(elapsed, landing);
        }

        if (Ride is not null && elapsed > _phase.AirOutboundStart && elapsed < _phase.AirEnd)
        {
            return null;
        }

        if (Flight is { } flight)
        {
            return Flying(elapsed, flight);
        }

        return Move is { } move ? Moving(elapsed, move) : Resting(elapsed);
    }

    /// <summary>Places infantry that an air drop put down.</summary>
    /// <remarks>
    /// <para>Purpose: It is aboard before the flight, gone while the carrier flies, and on the target from the end of the air stage. Infantry lost with its carrier is never drawn landing.</para>
    /// <para>When to use: By <see cref="Position"/>.</para>
    /// <para>Expected outcome: The unit or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The time.</param>
    /// <param name="landing">The flight.</param>
    private PlaybackUnit? Landed(double elapsed, PlaybackFlight landing)
    {
        BoardUnit unit = After ?? Before!;
        if (elapsed <= _phase.AirOutboundStart)
        {
            return Before is { } start ? Stand(start, start.Cell) : null;
        }

        if (!landing.Returns || elapsed < _phase.AirEnd)
        {
            return null;
        }

        return Stand(unit, landing.To, unit.Owner, null);
    }

    /// <summary>Places an air unit on its flight.</summary>
    /// <remarks>
    /// <para>Purpose: It flies out, stays over the target through combat, and flies home when it survives.</para>
    /// <para>When to use: By <see cref="Position"/>.</para>
    /// <para>Expected outcome: The unit or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The time.</param>
    /// <param name="flight">The flight.</param>
    private PlaybackUnit? Flying(double elapsed, PlaybackFlight flight)
    {
        BoardUnit unit = Before ?? After!;
        HexCell home = flight.From ?? unit.Cell;
        if (elapsed < _phase.AirOutboundStart)
        {
            return Stand(unit, home);
        }

        if (elapsed < _phase.AirCombatStart)
        {
            return Glide(unit, [home, flight.To], PlaybackPhase.Progress(elapsed, _phase.AirOutboundStart, _phase.AirCombatStart), flies: true);
        }

        if (elapsed < _phase.AirReturnStart)
        {
            return Stand(unit, flight.To);
        }

        if (!flight.Returns)
        {
            return null;
        }

        if (elapsed < _phase.AirEnd)
        {
            return Glide(unit, [flight.To, home], PlaybackPhase.Progress(elapsed, _phase.AirReturnStart, _phase.AirEnd), flies: true);
        }

        return Stand(After ?? unit, (After ?? unit).Cell);
    }

    /// <summary>Places a unit with a move row.</summary>
    /// <remarks>
    /// <para>Purpose: It stands on its start until movement, glides along its path, and stands on its end. With one end unknown it fades in or out at the known end, so nothing hints at a direction. A unit that came from a hex that the viewer may not know stays where the viewer last saw it until movement starts.</para>
    /// <para>When to use: By <see cref="Position"/>.</para>
    /// <para>Expected outcome: The unit or null. A unit that rides on a carrier is not drawn while the move runs. A unit that goes ashore by its move travels by itself, although the board before shows it aboard.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The time.</param>
    /// <param name="move">The move.</param>
    private PlaybackUnit? Moving(double elapsed, PlaybackMove move)
    {
        if (elapsed <= _phase.MovementStart)
        {
            return Before is { } waiting ? Stand(waiting, waiting.Cell) : null;
        }

        BoardUnit unit = Before ?? After!;
        BoardUnit arrived = After ?? unit;
        UnitId? carrier = After is null ? move.Carrier : After.Carrier;
        double progress = PlaybackPhase.Progress(elapsed, _phase.MovementStart, _phase.MovementEnd);
        if (move.From is { } from && move.To is { } to)
        {
            if (elapsed >= _phase.MovementEnd || from == to)
            {
                return Stand(arrived, to, arrived.Owner, carrier);
            }

            ImmutableArray<HexCell> path = move.Path.IsDefaultOrEmpty || move.Path.Length < 2 ? [from, to] : move.Path;
            return move.Carrier is null ? Glide(unit with { Carrier = null }, path, progress) : null;
        }

        if (move.From is { } start)
        {
            return elapsed >= _phase.MovementEnd ? null : Fade(unit with { Carrier = move.Carrier }, start, 1 - progress);
        }

        if (move.To is { } end)
        {
            return elapsed >= _phase.MovementEnd ? Stand(arrived, end, arrived.Owner, carrier) : Fade(arrived with { Carrier = carrier }, end, progress);
        }

        return null;
    }

    /// <summary>Places a unit that has no move row.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that changed hex without a move, such as one that came into or left sight, switches when movement ends, and so does whether it is aboard a carrier. A new or missing own unit, and a change of owner, switch after the last stage.</para>
    /// <para>When to use: By <see cref="Position"/>.</para>
    /// <para>Expected outcome: The unit or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The time.</param>
    private PlaybackUnit? Resting(double elapsed)
    {
        double lateOrMovement = _switchesLate ? _phase.TotalMs : _phase.MovementEnd;
        if (Before is { } before && After is { } after)
        {
            BoardUnit placed = elapsed >= _phase.MovementEnd ? after : before;
            return Stand(before, placed.Cell, elapsed >= _phase.TotalMs ? after.Owner : before.Owner, placed.Carrier);
        }

        if (Before is { } gone)
        {
            return elapsed < lateOrMovement || Loss is not null ? Stand(gone, gone.Cell) : null;
        }

        return elapsed >= lateOrMovement && After is { } arrived ? Stand(arrived, arrived.Cell) : null;
    }

    /// <summary>Makes a unit that stands in a hex with its own owner and carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the unit in the hex to draw.</para>
    /// <para>When to use: By the placing rules.</para>
    /// <para>Expected outcome: A solid unit with a path of one hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="cell">The hex.</param>
    private PlaybackUnit Stand(BoardUnit unit, HexCell cell) => Stand(unit, cell, unit.Owner, unit.Carrier);

    /// <summary>Makes a unit that stands in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Most units stand still through most of a playback. Giving back the same object while nothing changes lets <see cref="PlaybackScript.At"/> keep its piles, and keeps garbage, whose collection stops the picture, low.</para>
    /// <para>When to use: By the placing rules.</para>
    /// <para>Expected outcome: A solid unit with a path of one hex. It is the object of the last call when the arguments are the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="owner">The owner to draw.</param>
    /// <param name="carrier">The carrier to draw, or null.</param>
    private PlaybackUnit Stand(BoardUnit unit, HexCell cell, Owner owner, UnitId? carrier)
    {
        if (_standing is { } kept && ReferenceEquals(_standingOf, unit) && kept.Unit.Cell == cell && kept.Unit.Owner == owner && kept.Unit.Carrier == carrier)
        {
            return kept;
        }

        _standingOf = unit;
        _standing = new PlaybackUnit(unit with { Cell = cell, Owner = owner, Carrier = carrier }, [cell], 0, 1);
        return _standing;
    }

    /// <summary>Makes a unit that travels.</summary>
    /// <remarks>
    /// <para>Purpose: Places the unit partway along a path.</para>
    /// <para>When to use: By the placing rules.</para>
    /// <para>Expected outcome: A solid unit with its path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="path">The hexes, at least two.</param>
    /// <param name="progress">How far, from 0 to 1.</param>
    /// <param name="flies">Whether the unit flies the path, rising in the arc of its flight.</param>
    private static PlaybackUnit Glide(BoardUnit unit, ImmutableArray<HexCell> path, double progress, bool flies = false) => new(unit with { Cell = path[0] }, path, progress, 1) { Flies = flies };

    /// <summary>Makes a unit that fades at a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Shows a unit that appears from or goes into the fog.</para>
    /// <para>When to use: By the placing rules.</para>
    /// <para>Expected outcome: A unit with an opacity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="opacity">The opacity.</param>
    private static PlaybackUnit Fade(BoardUnit unit, HexCell cell, double opacity) => new(unit with { Cell = cell }, [cell], 0, opacity);
}
