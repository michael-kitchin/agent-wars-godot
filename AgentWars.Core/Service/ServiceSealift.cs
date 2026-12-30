using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Service;

/// <summary>Counts the land units that each ship landed.</summary>
/// <remarks>
/// <para>Purpose: Units board and land in planning and in the resolution, so each land unit's record of where it boarded is compared with its carriage at the start of the resolution and again at its end.</para>
/// <para>When to use: By <see cref="ServiceTracker"/>.</para>
/// <para>Expected outcome: A ship that lands a unit on another hex than it boarded at gains one. Air carriers are never counted, because drops have their own count.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ServiceSealift
{
    /// <summary>Applies both comparisons.</summary>
    /// <param name="book">The records.</param>
    /// <param name="start">The state when the resolution began.</param>
    /// <param name="end">The state after it.</param>
    public static void Apply(ServiceBook book, MatchState start, MatchState end)
    {
        Dictionary<UnitId, MatchUnit> started = start.Units.ToDictionary(unit => unit.Id);
        Dictionary<UnitId, MatchUnit> ended = end.Units.ToDictionary(unit => unit.Id);
        foreach (MatchUnit unit in end.Units.Where(unit => unit.Type is UnitType.Infantry or UnitType.Armor))
        {
            MatchUnit? before = started.GetValueOrDefault(unit.Id);
            if (before is not null)
            {
                Compare(book, started, before, before.Cell);
            }

            // A unit that boarded in the resolution did so where it stood when the resolution began.
            Compare(book, ended, unit, before is not null && before.Carrier != unit.Carrier ? before.Cell : unit.Cell);
        }
    }

    /// <summary>Compares one point in time with the record: a unit that left its ship is counted, and a unit on a new ship is noted.</summary>
    /// <param name="book">The records.</param>
    /// <param name="units">The units at that point.</param>
    /// <param name="unit">The land unit at that point.</param>
    /// <param name="boardedAt">The hex to note when the unit is on a new ship.</param>
    private static void Compare(ServiceBook book, Dictionary<UnitId, MatchUnit> units, MatchUnit unit, HexCell boardedAt)
    {
        if (book.Of(unit.Id).Aboard is { } aboard && unit.Carrier != aboard.Carrier)
        {
            if (unit.Cell != aboard.Cell && units.TryGetValue(aboard.Carrier, out MatchUnit? carrier) && carrier.Type == UnitType.Naval)
            {
                book.Edit(carrier.Id, record => record with { UnitsLanded = record.UnitsLanded + 1 });
            }

            book.Edit(unit.Id, record => record with { Aboard = null });
        }

        if (unit.Carrier is { } ship && units.TryGetValue(ship, out MatchUnit? vessel) && vessel.Type == UnitType.Naval && book.Of(unit.Id).Aboard is null)
        {
            book.Edit(unit.Id, record => record with { Aboard = new Boarding(ship, boardedAt) });
        }
    }
}
