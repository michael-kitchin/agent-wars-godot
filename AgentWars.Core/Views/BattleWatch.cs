using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Views;

/// <summary>Cuts a battle's view and playback down to what a watching seat's own fog shows.</summary>
/// <remarks>
/// <para>Purpose: A seat that sees a battle's hex but does not fight in it watches through its own fog: the cells of a neighbouring hex it does not see show no units, and those of a hex it has not explored show no fortification or rubble. Another side's units show no cargo and no mercenary mark, as in the strategic view. The parties see the whole battle, because a battle has no fog for those who fight it.</para>
/// <para>When to use: By <see cref="BattleViews"/> for a watcher that is not a party.</para>
/// <para>Expected outcome: Pure functions. With fog off every hex is visible and explored, so only the cargo and mercenary marks of other sides go.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleWatch
{
    /// <summary>Cuts a battle view for a watching seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cells and the units the seat may see.</para>
    /// <para>When to use: For a seat that sees the battle's hex and is not a party.</para>
    /// <para>Expected outcome: The same cells, with the fortification owner and the rubble left out where the seat does not know them, and only the units on hexes it sees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="perspective">The seat's view of the match.</param>
    /// <param name="view">The whole view.</param>
    public static BattleView View(GameMap map, SeatPerspective perspective, BattleView view)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(perspective);
        ArgumentNullException.ThrowIfNull(view);
        Owner own = Owner.Of(perspective.Seat);
        ImmutableArray<BattleCellView> cells =
        [
            .. view.Cells.Select(cell => perspective.KnowsFortifications(HexOf(map, cell.Cell)) ? cell : cell with { Fortified = null, Rubble = false }),
        ];
        ImmutableArray<BattleUnitView> units =
        [
            .. view.Units.Where(unit => Sees(map, perspective, unit.Cell)).Select(unit => unit.Owner == own ? unit : unit with { EmbarkedOn = null, IsMercenary = false }),
        ];
        return view with { Cells = cells, Units = units };
    }

    /// <summary>Cuts a beat's playback for a watching seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what happened on the hexes the seat sees: the marches that start and end there, the shots, strikes and drops whose two ends it sees, the losses and kills there, and the dice rolled there.</para>
    /// <para>When to use: For a seat that sees the battle's hex and is not a party.</para>
    /// <para>Expected outcome: The playback with every row on an unseen hex left out. A march keeps its path only when every cell of it is seen, and a drop names its infantry only for the seat's own side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="perspective">The seat's view of the match.</param>
    /// <param name="playback">The whole playback.</param>
    public static BeatPlayback Playback(GameMap map, SeatPerspective perspective, BeatPlayback playback)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(perspective);
        ArgumentNullException.ThrowIfNull(playback);
        Owner own = Owner.Of(perspective.Seat);
        bool Seen(HexCell cell) => Sees(map, perspective, cell);
        ImmutableArray<PlaybackMarch> Marches(ImmutableArray<PlaybackMarch> marches) =>
            [.. marches.Where(march => Seen(march.From) && Seen(march.To)).Select(march => march.Path is { } path && !path.All(Seen) ? march with { Path = null } : march)];
        ImmutableArray<SubUnit> Removed(ImmutableArray<SubUnit> removed) =>
            [.. removed.Where(unit => Seen(unit.Cell)).Select(unit => unit.Owner == own ? unit : unit with { EmbarkedOn = null, IsMercenary = false })];
        ImmutableArray<SubUnit> rangedRemoved = Removed(playback.RangedRemoved);
        ImmutableArray<SubUnit> airRemoved = Removed(playback.AirRemoved);
        ImmutableArray<SubUnit> meleeRemoved = Removed(playback.MeleeRemoved);
        HashSet<SubUnitId> lost = [.. rangedRemoved.Concat(airRemoved).Concat(meleeRemoved).Select(unit => unit.Id)];
        ImmutableArray<BattleKill> Kills(ImmutableArray<BattleKill> kills) => [.. kills.Where(kill => lost.Contains(kill.Victim))];
        ImmutableArray<HexCell> Cells(ImmutableArray<HexCell> cells) => [.. cells.Where(Seen)];
        ImmutableArray<DieRoll> Dice(ImmutableArray<DieRoll> dice) => [.. dice.Where(roll => Seen(roll.Cell))];
        return playback with
        {
            LeadMoves = Marches(playback.LeadMoves),
            OpposingMoves = Marches(playback.OpposingMoves),
            RangedCombatCells = Cells(playback.RangedCombatCells),
            RangedCasualtyCells = Cells(playback.RangedCasualtyCells),
            RangedRemoved = rangedRemoved,
            ShotLines = [.. playback.ShotLines.Where(line => Seen(line.From) && Seen(line.To))],
            KillsByDirectFire = Kills(playback.KillsByDirectFire),
            KillsByReturnFire = Kills(playback.KillsByReturnFire),
            KillsByAirStrike = Kills(playback.KillsByAirStrike),
            KillsByMelee = Kills(playback.KillsByMelee),
            Infrastructure = [.. playback.Infrastructure.Where(row => Seen(row.Hex))],
            Fortifications = [.. playback.Fortifications.Where(row => Seen(row.Cell))],
            StrikeMoves = [.. playback.StrikeMoves.Where(move => Seen(move.From) && Seen(move.Target))],
            DropMoves = [.. playback.DropMoves.Where(move => Seen(move.From) && Seen(move.Target)).Select(move => move.Owner == own ? move : move with { Infantry = [] })],
            StrikeCells = Cells(playback.StrikeCells),
            AirCasualtyCells = Cells(playback.AirCasualtyCells),
            AirRemoved = airRemoved,
            MeleeCombatCells = Cells(playback.MeleeCombatCells),
            MeleeCasualtyCells = Cells(playback.MeleeCasualtyCells),
            MeleeRemoved = meleeRemoved,
            AirDice = Dice(playback.AirDice),
            RangedDice = Dice(playback.RangedDice),
            MeleeDice = Dice(playback.MeleeDice),
            Damaged = [.. playback.Damaged.Where(row => Seen(row.Cell))],

            // These sum up the whole beat, also the fire on cells that the seat does not see.
            AirStrikeAttempts = 0,
            LeadFired = false,
            OpposingFired = false,
        };
    }

    /// <summary>Tells whether a seat sees the hex of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's cells are finer than the strategic hexes that fog works on.</para>
    /// <para>When to use: By the cuts of this class.</para>
    /// <para>Expected outcome: True when the seat sees the strategic hex that holds the cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="perspective">The seat's view of the match.</param>
    /// <param name="cell">A battle cell or a strategic hex.</param>
    private static bool Sees(GameMap map, SeatPerspective perspective, HexCell cell) => perspective.Visible.Contains(HexOf(map, cell));

    /// <summary>Gives the strategic hex of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Some playback rows name a strategic hex and others a battle cell.</para>
    /// <para>When to use: By the cuts of this class.</para>
    /// <para>Expected outcome: The cell itself when it is a strategic hex, otherwise its parent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="cell">The cell.</param>
    private static HexCell HexOf(GameMap map, HexCell cell) =>
        map.Hexes.ContainsKey(cell) ? cell : map.Profile.Resolutions.StrategicParentCell(cell);
}
