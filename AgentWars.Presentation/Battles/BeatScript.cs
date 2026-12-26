using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Battles;

/// <summary>Turns the playback of a beat into the playback of a turn.</summary>
/// <remarks>
/// <para>Purpose: Lets <see cref="PlaybackScript"/> play a battle's beat on stand-in unit IDs, so the world map's playback code is not copied.</para>
/// <para>When to use: For each beat that arrives with a playback.</para>
/// <para>Expected outcome: Moves, flights, shots, losses by stage and the dice of the beat. The numbers of the turn are the beat's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BeatScript
{
    /// <summary>Gives the turn playback of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: Maps each fact of the beat to its place in a turn's playback.</para>
    /// <para>When to use: With the board as it stood before the beat.</para>
    /// <para>Expected outcome: A strike or drop flies back only when it returns, dropped infantry lands, and cargo moves with its carrier.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when an argument is null.</para>
    /// </remarks>
    /// <param name="playback">The beat's playback.</param>
    /// <param name="beat">The beat that the playback shows.</param>
    /// <param name="before">The board before the beat.</param>
    public static TurnPlayback ToTurn(BeatPlayback playback, int beat, BattleUnitBoard before)
    {
        ArgumentNullException.ThrowIfNull(playback);
        ArgumentNullException.ThrowIfNull(before);
        ImmutableArray<PlaybackLoss> losses = Losses(playback, before);
        return new TurnPlayback(beat)
        {
            Flights = Flights(playback, before),
            Shots = Shots(playback),
            Moves = Moves(playback, before, losses),
            Losses = losses,
            AirDice = playback.AirDice,
            RangedDice = playback.RangedDice,
            MeleeDice = playback.MeleeDice,
        };
    }

    /// <summary>Gives the extra marks of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: A melee combat cell with no die still shows that it was fought over.</para>
    /// <para>When to use: Together with <see cref="ToTurn"/>.</para>
    /// <para>Expected outcome: The melee combat cells that no die names. A ranged or air cell with no shot and no die gets no mark.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playback">The beat's playback.</param>
    public static PlaybackExtras ExtrasOf(BeatPlayback playback)
    {
        ArgumentNullException.ThrowIfNull(playback);
        HashSet<HexCell> rolled = [.. playback.MeleeDice.Select(die => die.Cell)];
        return new PlaybackExtras([], [.. playback.MeleeCombatCells.Where(cell => !rolled.Contains(cell))]);
    }

    private static ImmutableArray<PlaybackFlight> Flights(BeatPlayback playback, BattleUnitBoard before)
    {
        List<PlaybackFlight> flights = [];
        foreach (AirStrikeMove move in playback.StrikeMoves)
        {
            UnitId unit = TacticalLossIds.Encode(move.Unit);
            flights.Add(new PlaybackFlight(unit, move.Owner, move.From, move.Target, move.ReturnsToBase, []) { Aboard = Aboard(before, unit) });
        }

        foreach (AirDropMove move in playback.DropMoves)
        {
            UnitId unit = TacticalLossIds.Encode(move.Unit);
            flights.Add(new PlaybackFlight(unit, move.Owner, move.From, move.Target, move.ReturnsToBase, [.. move.Infantry.Select(TacticalLossIds.Encode)]) { Aboard = Aboard(before, unit) });
        }

        return [.. flights];
    }

    private static ImmutableArray<UnitId> Aboard(BattleUnitBoard before, UnitId carrier) =>
        [.. before.Piles.SelectMany(pile => pile.Units).Where(unit => unit.Carrier == carrier).Select(unit => unit.Id).Order()];

    private static ImmutableArray<PlaybackShot> Shots(BeatPlayback playback)
    {
        List<PlaybackShot> merged = [];
        foreach (ShotLine line in playback.ShotLines)
        {
            var shot = new PlaybackShot(null, line.From, line.To, line.Style == ShotLineStyle.AirStrike);
            int found = merged.FindIndex(candidate => candidate.From == shot.From && candidate.To == shot.To);
            if (found < 0)
            {
                merged.Add(shot);
            }
            else
            {
                merged[found] = merged[found] with { FromAir = merged[found].FromAir && shot.FromAir };
            }
        }

        return [.. merged];
    }

    private static ImmutableArray<PlaybackLoss> Losses(BeatPlayback playback, BattleUnitBoard before)
    {
        List<PlaybackLoss> losses = [];
        Dictionary<UnitId, PlaybackStage> known = [];
        Dictionary<UnitId, HexCell> shotDown = ShotDownOver(playback, before);
        void Add(PlaybackStage stage, IEnumerable<SubUnit> rows)
        {
            foreach (SubUnit row in rows)
            {
                UnitId unit = TacticalLossIds.Encode(row.Id);
                if (known.TryAdd(unit, stage))
                {
                    // The result gives a unit that flew the hex it took off from, and it was destroyed where it flew to.
                    HexCell cell = stage == PlaybackStage.Air && shotDown.TryGetValue(unit, out HexCell target) ? target : row.Cell;
                    losses.Add(new PlaybackLoss(stage, unit, row.Owner, cell));
                }
            }
        }

        Add(PlaybackStage.Air, playback.AirRemoved);
        Add(PlaybackStage.Ranged, playback.RangedRemoved);
        Add(PlaybackStage.Melee, playback.MeleeRemoved);

        // What a lost carrier carried is lost with it, at the same stage, where the result lists no row for it.
        bool changed = true;
        while (changed)
        {
            changed = false;
            foreach (BoardUnit cargo in before.Piles.SelectMany(pile => pile.Units).Where(unit => unit.Carrier is not null && !known.ContainsKey(unit.Id)))
            {
                if (known.TryGetValue(cargo.Carrier!.Value, out PlaybackStage stage))
                {
                    HexCell cell = losses.First(row => row.Unit == cargo.Carrier).Cell;
                    known[cargo.Id] = stage;
                    losses.Add(new PlaybackLoss(stage, cargo.Id, cargo.Owner, cell));
                    changed = true;
                }
            }
        }

        return [.. losses];
    }

    /// <summary>Gives where each unit that was shot down on a flight was destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's result names the base of an air unit and its passengers as their hex, also when they were destroyed over the target. The strategic match records the target.</para>
    /// <para>When to use: By <see cref="Losses"/>, for the losses of the air stage.</para>
    /// <para>Expected outcome: The target of every flight that does not return, for its air unit and for what was aboard or about to drop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playback">The beat.</param>
    /// <param name="before">The board before it.</param>
    private static Dictionary<UnitId, HexCell> ShotDownOver(BeatPlayback playback, BattleUnitBoard before)
    {
        Dictionary<UnitId, HexCell> cells = [];
        foreach (PlaybackFlight flight in Flights(playback, before).Where(flight => !flight.Returns && flight.Unit is not null))
        {
            foreach (UnitId unit in flight.Aboard.Concat(flight.Landed).Prepend(flight.Unit!.Value))
            {
                cells.TryAdd(unit, flight.To);
            }
        }

        return cells;
    }

    private static ImmutableArray<PlaybackMove> Moves(BeatPlayback playback, BattleUnitBoard before, ImmutableArray<PlaybackLoss> losses)
    {
        Dictionary<UnitId, BoardUnit> units = before.Piles.SelectMany(pile => pile.Units).ToDictionary(unit => unit.Id);
        Dictionary<UnitId, PlaybackMove> raw = [];
        foreach (PlaybackMarch march in playback.LeadMoves.Concat(playback.OpposingMoves))
        {
            UnitId unit = TacticalLossIds.Encode(march.Unit);
            if (!units.TryGetValue(unit, out BoardUnit? row))
            {
                continue;
            }

            ImmutableArray<HexCell> path = march.Path is { Length: >= 2 } whole ? whole : [march.From, march.To];
            raw.TryAdd(unit, new PlaybackMove(unit, row.Owner, march.From, march.To, path) { Carrier = row.Carrier is { } carrier && ValueOrNull(raw, carrier) is not null ? carrier : null });
        }

        List<PlaybackMove> moves = [.. raw.Values];
        foreach (PlaybackMove carrier in raw.Values.ToList())
        {
            // Cargo that the march does not list rides along, or it would stay behind and jump at the end.
            foreach (BoardUnit cargo in units.Values.Where(unit => unit.Carrier == carrier.Unit && !raw.ContainsKey(unit.Id)).OrderBy(unit => unit.Id))
            {
                moves.Add(new PlaybackMove(cargo.Id, cargo.Owner, carrier.From, carrier.To, carrier.Path) { Carrier = carrier.Unit });
            }
        }

        return [.. moves.Where(move => Plays(move, losses))];
    }

    private static PlaybackMove? ValueOrNull(Dictionary<UnitId, PlaybackMove> moves, UnitId id) => moves.GetValueOrDefault(id);

    private static bool Plays(PlaybackMove move, ImmutableArray<PlaybackLoss> losses)
    {
        PlaybackLoss? loss = losses.FirstOrDefault(row => row.Unit == move.Unit);
        return loss is null || (loss.Stage == PlaybackStage.Melee && loss.Cell == move.To && loss.Cell != move.From);
    }
}
