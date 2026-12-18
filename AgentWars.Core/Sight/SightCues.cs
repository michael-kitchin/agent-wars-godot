using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Sight;

/// <summary>What each active AI seat could see at planning time, drawn as lines.</summary>
/// <remarks>
/// <para>Purpose: A port of the reference's <c>sightCueBeams.ts</c>. One line runs from each hex that a seat's units stand on to every other hex they see that holds another owner's unit.</para>
/// <para>When to use: At the very start of resolving a strategic turn, on the planning positions, before anything moves. See <see cref="SightCueStage"/>.</para>
/// <para>Expected outcome: Missiles do not spot, and the units of one hex see together. A line is a new contact when a unit on its target was not on the seat's list from the turn before. No random number is drawn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SightCues
{
    /// <summary>Works out the lines and the memory.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>computeSightCueBeams</c>.</para>
    /// <para>When to use: By <see cref="SightCueStage"/>, with the active AI seats in seat order.</para>
    /// <para>Expected outcome: See <see cref="SightCueResult"/>. A seat that saw nothing has an empty list in the memory.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state at planning time.</param>
    /// <param name="spotters">The active AI seats, in seat order.</param>
    public static SightCueResult Compute(GameMap map, MatchState state, IEnumerable<SeatId> spotters)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(spotters);
        GameLog.Debug("Working out the sight cues of {0} units", state.Units.Length);
        ILookup<HexCell, MatchUnit> byHex = state.Units.ToLookup(unit => unit.Cell);
        ImmutableArray<SightBeam>.Builder beams = ImmutableArray.CreateBuilder<SightBeam>();
        ImmutableSortedDictionary<SeatId, ImmutableSortedSet<UnitId>>.Builder memory = ImmutableSortedDictionary.CreateBuilder<SeatId, ImmutableSortedSet<UnitId>>();
        foreach (SeatId seat in spotters)
        {
            ImmutableSortedSet<UnitId> previous = state.SightCueMemory.GetValueOrDefault(seat) ?? [];
            ImmutableSortedSet<UnitId>.Builder seen = ImmutableSortedSet.CreateBuilder<UnitId>();
            beams.AddRange(BeamsOf(map, state, (seat, previous), byHex, seen));
            memory[seat] = seen.ToImmutable();
        }

        GameLog.Debug("Sight cues: {0} lines, {1} of them new contacts", beams.Count, beams.Count(beam => beam.IsNewContact));
        return new SightCueResult(beams.ToImmutable(), memory.ToImmutable());
    }

    /// <summary>Finds the lines of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Draws a line from each hex with units of the seat to each other hex where they see units of another side.</para>
    /// <para>When to use: By the run, once for each AI seat.</para>
    /// <para>Expected outcome: The lines in the order of their hexes, each marked when it shows a unit that the seat had not seen before. The units that are seen now are added to <paramref name="seen"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static IEnumerable<SightBeam> BeamsOf(GameMap map, MatchState state, (SeatId Seat, ImmutableSortedSet<UnitId> Previous) own, ILookup<HexCell, MatchUnit> byHex, ImmutableSortedSet<UnitId>.Builder seen)
    {
        (SeatId seat, ImmutableSortedSet<UnitId> previous) = own;
        // The units of one hex see together, so each origin hex has one set of hexes it sees, in the order its units come.
        Dictionary<HexCell, HashSet<HexCell>> visible = [];
        List<HexCell> origins = [];
        foreach (MatchUnit spotter in state.Units.Where(unit => unit.Owner == Owner.Of(seat) && unit.Type != UnitType.Missile))
        {
            if (!visible.TryGetValue(spotter.Cell, out HashSet<HexCell>? hexes))
            {
                hexes = [];
                visible[spotter.Cell] = hexes;
                origins.Add(spotter.Cell);
            }

            hexes.UnionWith(HexGrid.DiskCells(spotter.Cell, SeatSight.RangeOf(spotter.Type)).Where(map.Hexes.ContainsKey));
        }

        List<SightBeam> beams = [];
        foreach (HexCell origin in origins)
        {
            foreach (HexCell hex in visible[origin])
            {
                MatchUnit[] targets = [.. byHex[hex].Where(unit => unit.Owner != Owner.Of(seat))];
                seen.UnionWith(targets.Select(target => target.Id));
                if (hex != origin && targets.Length > 0)
                {
                    beams.Add(new SightBeam(seat, origin, hex, targets.Any(target => !previous.Contains(target.Id))));
                }
            }
        }

        return beams.OrderBy(beam => beam.From.ToString(), StringComparer.Ordinal).ThenBy(beam => beam.To.ToString(), StringComparer.Ordinal);
    }
}
