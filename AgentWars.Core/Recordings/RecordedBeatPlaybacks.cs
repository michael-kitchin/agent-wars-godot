using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Views;

namespace AgentWars.Core.Recordings;

/// <summary>Makes the playback of a recorded beat from what the Electron game stored.</summary>
/// <remarks>
/// <para>Purpose: A past beat of a recording then animates like one of a match.</para>
/// <para>When to use: For each recorded beat that has a result.</para>
/// <para>Expected outcome: The port's playback, with no damaged units, which the Electron game did not have.</para>
/// <para>Exceptions: <see cref="RecordingException"/> when the playback is damaged or does not fit the board.</para>
/// </remarks>
internal static class RecordedBeatPlaybacks
{
    /// <summary>Converts one recorded playback.</summary>
    /// <remarks>
    /// <para>Purpose: Checks every unit, owner and cell against the board of the beat.</para>
    /// <para>When to use: By the battle reader.</para>
    /// <para>Expected outcome: The playback.</para>
    /// <para>Exceptions: <see cref="RecordingException"/> when the playback is damaged or does not fit the board.</para>
    /// </remarks>
    /// <param name="recorded">The recorded playback.</param>
    /// <param name="before">The board before the beat.</param>
    /// <param name="names">The recording's seats.</param>
    /// <param name="map">The recording's map.</param>
    /// <returns>The playback.</returns>
    public static BeatPlayback Build(BeatPlaybackJson recorded, BattleView before, RecordingNames names, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(recorded);
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(map);
        return new Reader(recorded, before, names, map).Build();
    }

    /// <summary>Converts one recorded playback.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the board's cells and owners at hand for every check.</para>
    /// <para>When to use: By <see cref="RecordedBeatPlaybacks.Build"/>, once for each beat.</para>
    /// <para>Expected outcome: One playback for each instance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="recorded">The recorded playback.</param>
    /// <param name="before">The board before the beat.</param>
    /// <param name="names">The recording's seats.</param>
    /// <param name="map">The recording's map.</param>
    private sealed class Reader(BeatPlaybackJson recorded, BattleView before, RecordingNames names, GameMap map)
    {
        /// <summary>The cells of the board.</summary>
        /// <remarks>
        /// <para>Purpose: Anything off the board is refused.</para>
        /// <para>When to use: By <see cref="Cell"/>.</para>
        /// <para>Expected outcome: Every cell of the board before the beat.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly HashSet<HexCell> _cells = [.. before.Cells.Select(cell => cell.Cell)];

        /// <summary>The owner of each unit by its id.</summary>
        /// <remarks>
        /// <para>Purpose: A recorded move names a unit and not its side.</para>
        /// <para>When to use: By <see cref="March"/>.</para>
        /// <para>Expected outcome: Every unit of the board before the beat.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly Dictionary<string, Owner> _owners = before.Units.ToDictionary(unit => unit.Id, unit => unit.Owner, StringComparer.Ordinal);

        /// <summary>Converts the playback.</summary>
        /// <remarks>
        /// <para>Purpose: Puts the moves under the battle's two sides, because the Electron game puts both AI sides under the opponent.</para>
        /// <para>When to use: Once for each instance.</para>
        /// <para>Expected outcome: The playback that the client animates.</para>
        /// <para>Exceptions: <see cref="RecordingException"/> when a part is damaged or does not fit the board.</para>
        /// </remarks>
        public BeatPlayback Build()
        {
            ImmutableArray<(Owner Owner, PlaybackMarch March)> moves =
                [.. RecordingNames.Guard(recorded.HumanMoves).Concat(RecordingNames.Guard(recorded.OpponentMoves)).Select(March)];
            return new BeatPlayback
            {
                LeadMoves = [.. moves.Where(move => move.Owner == before.Lead).Select(move => move.March)],
                OpposingMoves = [.. moves.Where(move => move.Owner != before.Lead).Select(move => move.March)],
                RangedCombatCells = Cells(recorded.RangedCombatHexes),
                RangedCasualtyCells = Cells(recorded.RangedCasualtyHexes),
                RangedRemoved = Removed(recorded.RangedRemovedUnits),
                ShotLines = [.. RecordingNames.Guard(recorded.RangedResolutionShotLines).Select(line =>
                    new ShotLine(Cell(line.FromH3Index), Cell(line.ToH3Index), string.Equals(line.LineStyle, "airStrike", StringComparison.Ordinal) ? ShotLineStyle.AirStrike : ShotLineStyle.Ranged))],
                KillsByDirectFire = Kills(recorded.KillsByDirectFire),
                KillsByReturnFire = Kills(recorded.KillsByReturnFire),
                KillsByAirStrike = Kills(recorded.KillsByAirStrike),
                KillsByMelee = Kills(recorded.KillsByMelee),
                Infrastructure = [.. RecordingNames.Guard(recorded.InfrastructureDestroyedEvents).Select(row =>
                    new InfrastructureEvent(Struck(row.H3Index), Target(row.TargetType), row.ChangedRubbleCount ?? 0, row.DestroyedAirUnitsCount ?? 0))],
                Fortifications = [.. RecordingNames.Guard(recorded.FortificationReports).Select(row =>
                    new FortificationReport(Cell(row.H3Index), string.IsNullOrEmpty(row.OwnerId) ? null : names.Owner(row.OwnerId), row.Lost ?? 0, row.Remaining ?? 0))],
                AirStrikeAttempts = recorded.AirStrikeAttemptCount ?? 0,
                StrikeMoves = [.. RecordingNames.Guard(recorded.AirStrikeMoves).Select(move => new AirStrikeMove(
                    RecordedBattleViews.SubUnit(move.UnitId), names.Owner(move.Player), RecordingNames.Parse(StoredText.ParseUnitType, move.UnitType),
                    Cell(move.FromH3Index), Cell(move.TargetH3Index), move.ReturnsToBase == true))],
                DropMoves = [.. RecordingNames.Guard(recorded.AirDropMoves).Select(move => new AirDropMove(
                    RecordedBattleViews.SubUnit(move.UnitId), names.Owner(move.Player), Cell(move.FromH3Index), Cell(move.TargetH3Index), move.ReturnsToBase == true,
                    [.. RecordingNames.Guard(move.InfantryUnitIds).Select(RecordedBattleViews.SubUnit)]))],
                StrikeCells = Cells(recorded.AirStrikeHexes),
                AirCasualtyCells = Cells(recorded.AirStrikeCasualtyHexes),
                AirRemoved = Removed(recorded.AirStrikeRemovedUnits),
                MeleeCombatCells = Cells(recorded.MeleeCombatHexes),
                MeleeCasualtyCells = Cells(recorded.MeleeCasualtyHexes),
                MeleeRemoved = Removed(recorded.MeleeRemovedUnits),
                AirDice = RecordedDice.Read(recorded.AirStrikeDiceRolls, names, Cell),
                RangedDice = RecordedDice.Read(recorded.RangedDiceRolls, names, Cell),
                MeleeDice = RecordedDice.Read(recorded.MeleeDiceRolls, names, Cell),
                LeadFired = Fired(before.Lead),
                OpposingFired = Fired(before.Opposing),
            };
        }

        /// <summary>Converts one move.</summary>
        /// <remarks>
        /// <para>Purpose: Finds the side of the unit that moved.</para>
        /// <para>When to use: By <see cref="Build"/>.</para>
        /// <para>Expected outcome: The side and the move, with no path when the file holds fewer than two cells of it.</para>
        /// <para>Exceptions: <see cref="RecordingException"/> for a unit or a cell that is not on the board.</para>
        /// </remarks>
        private (Owner Owner, PlaybackMarch March) March(BeatMoveJson row)
        {
            SubUnitId unit = RecordedBattleViews.SubUnit(row.UnitId);
            if (!_owners.TryGetValue(unit.ToString(), out Owner owner))
            {
                throw RecordingNames.Damaged();
            }

            ImmutableArray<HexCell> path = Cells(row.PathH3Indexes);
            return (owner, new PlaybackMarch(unit, Cell(row.FromH3Index), Cell(row.ToH3Index), path.Length < 2 ? null : path));
        }

        /// <summary>Tells whether a side ordered fire or flights.</summary>
        /// <remarks>
        /// <para>Purpose: The Electron game marks the human side and the other side apart, and names the AI seats that fired when no person plays.</para>
        /// <para>When to use: By <see cref="Build"/>, for both sides.</para>
        /// <para>Expected outcome: True when the side ordered some.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private bool Fired(Owner owner)
        {
            IReadOnlyList<string> ai = RecordingNames.Guard(recorded.AiSeatsWithRangedOrAirOrders);
            if (ai.Any(seat => names.Owner(seat) == owner))
            {
                return true;
            }

            return names.HumanOwner() == owner
                ? recorded.HumanBeatHadSubmittedRangedOrAirOrders == true
                : ai.Count == 0 && recorded.OpponentBeatHadSubmittedRangedOrAirOrders == true;
        }

        /// <summary>Reads a cell of the board.</summary>
        /// <remarks>
        /// <para>Purpose: Nothing may be drawn off the board.</para>
        /// <para>When to use: For every cell of the playback.</para>
        /// <para>Expected outcome: The cell.</para>
        /// <para>Exceptions: <see cref="RecordingException"/> for a cell that does not parse or is not on the board.</para>
        /// </remarks>
        private HexCell Cell(string? text)
        {
            HexCell cell = RecordingNames.Cell(text);
            return _cells.Contains(cell) ? cell : throw SnapshotViews.MapDiffers(map);
        }

        /// <summary>Reads the place of a strike on infrastructure.</summary>
        /// <remarks>
        /// <para>Purpose: Such a strike names the world map's hex of the battle, here as in the port.</para>
        /// <para>When to use: For the infrastructure events.</para>
        /// <para>Expected outcome: The battle's hex, or a cell of the board.</para>
        /// <para>Exceptions: <see cref="RecordingException"/> as for <see cref="Cell"/>.</para>
        /// </remarks>
        private HexCell Struck(string? text) => RecordingNames.Cell(text) == before.Hex ? before.Hex : Cell(text);

        /// <summary>Reads a list of cells of the board.</summary>
        /// <remarks>
        /// <para>Purpose: The marks of each stage are lists of cells.</para>
        /// <para>When to use: For the marks and the paths.</para>
        /// <para>Expected outcome: The cells in the file's order, or none for a missing list.</para>
        /// <para>Exceptions: <see cref="RecordingException"/> as for <see cref="Cell"/>.</para>
        /// </remarks>
        private ImmutableArray<HexCell> Cells(List<string>? rows) => [.. RecordingNames.Guard(rows).Select(Cell)];

        /// <summary>Reads the units that a stage destroyed.</summary>
        /// <remarks>
        /// <para>Purpose: The animation shows them going, and they are not on the next board.</para>
        /// <para>When to use: For each of the three combat stages.</para>
        /// <para>Expected outcome: The units in the file's order.</para>
        /// <para>Exceptions: <see cref="RecordingException"/> for a unit that does not parse or is not on the board.</para>
        /// </remarks>
        private ImmutableArray<SubUnit> Removed(List<BattleSubUnitJson>? rows) =>
            [.. RecordingNames.Guard(rows).Select(row => new SubUnit(
                RecordedBattleViews.SubUnit(row.Id), names.Owner(row.Player), RecordingNames.Parse(StoredText.ParseUnitType, row.UnitType), Cell(row.H3Index)))];

        /// <summary>Reads who destroyed whom.</summary>
        /// <remarks>
        /// <para>Purpose: The beat's report names the units.</para>
        /// <para>When to use: For each kind of fire.</para>
        /// <para>Expected outcome: One kill for each destroyed unit.</para>
        /// <para>Exceptions: <see cref="RecordingException"/> for an id that does not parse.</para>
        /// </remarks>
        private static ImmutableArray<BattleKill> Kills(List<BeatKillJson>? rows) =>
            [.. RecordingNames.Guard(rows).Select(row => new BattleKill(
                RecordedBattleViews.SubUnit(row.VictimId), [.. RecordingNames.Guard(row.KillerIds).Select(RecordedBattleViews.SubUnit)]))];

        /// <summary>Reads what a strike on infrastructure hit.</summary>
        /// <remarks>
        /// <para>Purpose: The names are the Electron game's.</para>
        /// <para>When to use: For the infrastructure events.</para>
        /// <para>Expected outcome: The target.</para>
        /// <para>Exceptions: <see cref="RecordingException"/> for any other name.</para>
        /// </remarks>
        private static StrikeTarget Target(string? text) => text switch
        {
            "urban" => StrikeTarget.Urban,
            "airport" => StrikeTarget.Airport,
            "seaport" => StrikeTarget.Seaport,
            _ => throw RecordingNames.Damaged(),
        };
    }
}
