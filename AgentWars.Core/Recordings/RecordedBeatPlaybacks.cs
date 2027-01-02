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

    private sealed class Reader(BeatPlaybackJson recorded, BattleView before, RecordingNames names, GameMap map)
    {
        private readonly HashSet<HexCell> _cells = [.. before.Cells.Select(cell => cell.Cell)];

        private readonly Dictionary<string, Owner> _owners = before.Units.ToDictionary(unit => unit.Id, unit => unit.Owner, StringComparer.Ordinal);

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

        // The Electron game marks the human side and the other side apart, and names the AI seats that fired when no person plays.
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

        private HexCell Cell(string? text)
        {
            HexCell cell = RecordingNames.Cell(text);
            return _cells.Contains(cell) ? cell : throw SnapshotViews.MapDiffers(map);
        }

        // A strike on infrastructure names the strategic hex of the battle, here as in the port.
        private HexCell Struck(string? text) => RecordingNames.Cell(text) == before.Hex ? before.Hex : Cell(text);

        private ImmutableArray<HexCell> Cells(List<string>? rows) => [.. RecordingNames.Guard(rows).Select(Cell)];

        private ImmutableArray<SubUnit> Removed(List<BattleSubUnitJson>? rows) =>
            [.. RecordingNames.Guard(rows).Select(row => new SubUnit(
                RecordedBattleViews.SubUnit(row.Id), names.Owner(row.Player), RecordingNames.Parse(StoredText.ParseUnitType, row.UnitType), Cell(row.H3Index)))];

        private static ImmutableArray<BattleKill> Kills(List<BeatKillJson>? rows) =>
            [.. RecordingNames.Guard(rows).Select(row => new BattleKill(
                RecordedBattleViews.SubUnit(row.VictimId), [.. RecordingNames.Guard(row.KillerIds).Select(RecordedBattleViews.SubUnit)]))];

        private static StrikeTarget Target(string? text) => text switch
        {
            "urban" => StrikeTarget.Urban,
            "airport" => StrikeTarget.Airport,
            "seaport" => StrikeTarget.Seaport,
            _ => throw RecordingNames.Damaged(),
        };
    }
}
