using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Statistics;

/// <summary>Reads every side's numbers from a match state.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's readSideStatistics. It applies no fog of war.</para>
/// <para>When to use: By <see cref="StatisticsRecorder"/>.</para>
/// <para>Expected outcome: One record for each seat, in seat order, knocked-out seats included.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SideStatisticsReader
{
    /// <summary>Reads the statistics of every seat.</summary>
    /// <remarks>
    /// <para>Purpose: One reading of the numbers a turn boundary records.</para>
    /// <para>When to use: At the match start and after a resolution.</para>
    /// <para>Expected outcome: Records with <see cref="SideStatistics.UnitsLost"/> null, for the recorder to fill in.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state to read.</param>
    /// <param name="turn">The turn that the records describe.</param>
    /// <param name="costOf">Gives the model cost of a seat in US dollars.</param>
    /// <returns>The records.</returns>
    public static IReadOnlyList<SideStatistics> Read(GameMap map, MatchState state, int turn, Func<SeatId, double> costOf)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(costOf);
        return [.. state.Seats.OrderBy(seat => seat.Id.Number).Select(seat => ReadSeat(map, state, turn, seat, costOf(seat.Id)))];
    }

    /// <summary>Reads one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Adds up the seat's units and hexes.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The seat's record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static SideStatistics ReadSeat(GameMap map, MatchState state, int turn, MatchSeat seat, double cost)
    {
        MatchUnit[] units = [.. state.Units.Where(unit => unit.Owner.Seat == seat.Id)];
        HexCell[] held = [.. state.Control.Where(pair => pair.Value.Seat == seat.Id).Select(pair => pair.Key)];
        return new SideStatistics
        {
            Seat = seat.Id,
            TurnNumber = turn,
            BuiltUnits = Tally(units.Where(unit => !unit.IsMercenary)),
            MercenaryUnits = Tally(units.Where(unit => unit.IsMercenary)) with { Missile = 0 },
            Hexes = held.Length,
            ProductionPerTurn = held
                .Where(cell => map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Role != HexRole.NeutralBorder)
                .Sum(cell => Math.Max(0, state.Infrastructure.TryGetValue(cell, out HexInfrastructure infra) ? infra.UrbanCells : map.Hexes[cell].Infrastructure.UrbanCells)),
            StoredPoints = held.Sum(cell => state.Production.TryGetValue(cell, out var production) ? production.StoredPoints : 0),
            Treasury = seat.Credits,
            UpkeepPerTurn = HireFees.Upkeep(map, state, seat.Id).Upkeep,
            CostUsd = cost,
            IsOut = seat.Knockout is not null,
        };
    }

    /// <summary>Counts units by type.</summary>
    /// <remarks>
    /// <para>Purpose: Builds a tally.</para>
    /// <para>When to use: By <see cref="ReadSeat"/>.</para>
    /// <para>Expected outcome: A count for every type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static UnitTally Tally(IEnumerable<MatchUnit> units)
    {
        MatchUnit[] list = [.. units];
        int Of(UnitType type) => list.Count(unit => unit.Type == type);
        return new UnitTally(Of(UnitType.Infantry), Of(UnitType.Armor), Of(UnitType.Naval), Of(UnitType.Air), Of(UnitType.Missile));
    }
}
