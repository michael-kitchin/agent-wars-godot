using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Builds matches with two sides on one hex, for the battle tests.</summary>
/// <remarks>
/// <para>Purpose: A battle needs units of two sides on one land hex and options that offer it. This puts them there.</para>
/// <para>When to use: By the battle tests of the host.</para>
/// <para>Expected outcome: A state on turn 1 whose units of every seat in the list stand on one hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BattleScenes
{
    /// <summary>Makes the state of a match with two or more sides on one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the opening units, so that no seat loses its home, and adds one infantry unit of each named seat on the first land hex.</para>
    /// <para>When to use: At the start of a battle test.</para>
    /// <para>Expected outcome: The state, with the battle options set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="opening">The opening state of the match.</param>
    /// <param name="settings">The battle options.</param>
    /// <param name="seats">The seats that have a unit on the hex, where 0 is Neutral.</param>
    public static MatchState Contested(GameMap map, MatchState opening, BattleSettings settings, params int[] seats)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(opening);
        return ContestedOn(opening, Hex(map), seats) with { Settings = opening.Settings with { Battles = settings } };
    }

    /// <summary>Adds one infantry unit of each named seat to a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test contest a second hex, or put more sides on the first.</para>
    /// <para>When to use: After <see cref="Contested"/>, with <see cref="OtherHex"/>.</para>
    /// <para>Expected outcome: The state with the units added and the options as they were.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="opening">The state.</param>
    /// <param name="hex">The hex the units stand on.</param>
    /// <param name="seats">The seats that have a unit on the hex, where 0 is Neutral.</param>
    public static MatchState ContestedOn(MatchState opening, HexCell hex, params int[] seats)
    {
        ArgumentNullException.ThrowIfNull(opening);
        int next = opening.Units.Length + 1;
        MatchUnit[] units = [.. seats.Select((seat, index) => Unit(opening, seat, hex, next + index))];
        return opening with { Units = [.. opening.Units, .. units] };
    }

    /// <summary>Adds units of a kind to a hex for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: A battle with aircraft, armor or ships needs more than the infantry that <see cref="ContestedOn"/> adds.</para>
    /// <para>When to use: After <see cref="Contested"/>, for the tests of cargo, drops and strikes.</para>
    /// <para>Expected outcome: The state with one unit of each named kind added for the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="opening">The state.</param>
    /// <param name="hex">The hex the units stand on.</param>
    /// <param name="seat">The seat, or 0 for Neutral.</param>
    /// <param name="types">The kinds of the units to add.</param>
    public static MatchState With(MatchState opening, HexCell hex, int seat, params UnitType[] types)
    {
        ArgumentNullException.ThrowIfNull(opening);
        int next = opening.Units.Length + 100;
        Owner owner = seat == 0 ? Owner.Neutral : Owner.Of(opening.Seats[seat - 1].Id);
        SideCode side = opening.Seats[Math.Max(seat, 1) - 1].Code;
        MatchUnit[] units = [.. types.Select((type, index) => new MatchUnit(new UnitId(side, type, next + index), owner, hex, new UnitOrigin(hex, null, TerrainKind.Plains, false), next + index))];
        return opening with { Units = [.. opening.Units, .. units] };
    }

    /// <summary>A land hex with an airport and a seaport in its battle area, where aircraft and ships are placed.</summary>
    /// <remarks>
    /// <para>Purpose: Aircraft are placed only on airport cells and ships only on water with a way out, so a battle with either needs a hex whose area holds them.</para>
    /// <para>When to use: By the tests of boarding, drops, strikes and ferries.</para>
    /// <para>Expected outcome: The first such hex in cell order, which is the same on every run.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when the map has none.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="opening">The opening state of a match on the map.</param>
    public static HexCell PortHex(GameMap map, MatchState opening)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(opening);
        foreach (HexCell cell in map.Hexes.Values.Where(hex => hex.HasSeaAccess && hex.Terrain == TerrainKind.Plains).Select(hex => hex.Cell).Order())
        {
            MatchState state = With(ContestedOn(opening, cell, 1, 2), cell, 1, UnitType.Air, UnitType.Naval);
            BattlePlacement placed = BattleStart.Place(map, state, cell, new BattleId("port-hex-search"), new SeededRandomSources());
            UnitType[] kinds = [.. placed.Battle?.SubUnits.Where(unit => unit.Owner == Owner.Of(state.Seats[0].Id)).Select(unit => unit.Type).Distinct() ?? []];
            if (kinds.Contains(UnitType.Air) && kinds.Contains(UnitType.Naval))
            {
                return cell;
            }
        }

        throw new InvalidOperationException("The map has no hex with an airport and a seaport in its battle area.");
    }

    /// <summary>A second land hex.</summary>
    /// <remarks>
    /// <para>Purpose: A hex apart from <see cref="Hex"/>, so that two battles can be fought in one turn.</para>
    /// <para>When to use: By the tests that contest two hexes.</para>
    /// <para>Expected outcome: A plains hex that is not the first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    public static HexCell OtherHex(GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Plains).Select(hex => hex.Cell).Order().ElementAt(90);
    }

    /// <summary>The hex the sides stand on.</summary>
    /// <remarks>
    /// <para>Purpose: One fixed land hex, so that the tests agree.</para>
    /// <para>When to use: By the tests that name the hex.</para>
    /// <para>Expected outcome: The first land hex of the map in cell order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    public static HexCell Hex(GameMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Plains).Select(hex => hex.Cell).Order().ElementAt(40);
    }

    /// <summary>Makes a match of the seats with the sides on one hex.</summary>
    /// <remarks>
    /// <para>Purpose: A hosted match ready to resolve its first turn.</para>
    /// <para>When to use: By the runner tests.</para>
    /// <para>Expected outcome: A match that resolves with the given random sources.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="seatCode">One letter for each seat, H for human and A for AI.</param>
    /// <param name="settings">The battle options.</param>
    /// <param name="fighters">The seats that have a unit on the hex, where 0 is Neutral.</param>
    public static HostedMatch Match(GameMap map, string seatCode, BattleSettings settings, params int[] fighters)
    {
        var random = new SeededRandomSources();
        SeatList seats = SessionTestHarness.SeatsFor(seatCode);
        MatchState opening = new HostedMatch(map, seats, 1, random).State;
        return new HostedMatch(map, Contested(map, opening, settings, fighters), random);
    }

    /// <summary>Makes one infantry unit.</summary>
    /// <remarks>
    /// <para>Purpose: A unit of a seat or of Neutral on a hex.</para>
    /// <para>When to use: By <see cref="Contested"/>.</para>
    /// <para>Expected outcome: The unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state, which names the seat's side.</param>
    /// <param name="seat">The seat, or 0 for Neutral.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="number">The unit's number.</param>
    private static MatchUnit Unit(MatchState state, int seat, HexCell cell, int number)
    {
        Owner owner = seat == 0 ? Owner.Neutral : Owner.Of(state.Seats[seat - 1].Id);
        SideCode side = state.Seats[Math.Max(seat, 1) - 1].Code;
        return new MatchUnit(new UnitId(side, UnitType.Infantry, number), owner, cell, new UnitOrigin(cell, null, TerrainKind.Plains, false), number);
    }
}
