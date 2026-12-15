using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Builds small scenes for the melee and siege cases.</summary>
/// <remarks>
/// <para>Purpose: A match of several AI seats with units placed in chosen hexes and a ledger over a scripted source.</para>
/// <para>When to use: By the melee and siege tests.</para>
/// <para>Expected outcome: A ledger whose state holds only the placed units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CombatScene
{
    /// <summary>The map.</summary>
    /// <remarks>
    /// <para>Purpose: The map of the scene.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The map of the scene, the Caribbean by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public GameMap Map { get; }

    /// <summary>The state with no units.</summary>
    /// <remarks>
    /// <para>Purpose: The base to place units on.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A state of the given number of seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState State { get; private set; }

    /// <summary>Starts a scene with a number of seats and no units.</summary>
    /// <remarks>
    /// <para>Purpose: Seats to own the units.</para>
    /// <para>When to use: At the start of a case.</para>
    /// <para>Expected outcome: The scene.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The number of seats.</param>
    /// <param name="mapId">The map to play on.</param>
    public CombatScene(int seats, string mapId = "caribbean")
        : this([.. Enumerable.Repeat(SeatKind.Ai, seats)], mapId)
    {
    }

    /// <summary>Starts a scene with seats of the given kinds and no units.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a case mix human and AI seats, where the rules differ by kind of seat.</para>
    /// <para>When to use: At the start of a case that needs a human seat.</para>
    /// <para>Expected outcome: The scene.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The kind of each seat, in seat order.</param>
    /// <param name="mapId">The map to play on.</param>
    public CombatScene(SeatKind[] kinds, string mapId = "caribbean")
    {
        (Map, MatchState state) = MercenaryFixture.StartOn(mapId, false, kinds);
        State = state with { Units = [], Control = ImmutableSortedDictionary<HexCell, Owner>.Empty, FortifiedCells = ImmutableSortedDictionary<HexCell, ImmutableSortedSet<HexCell>>.Empty };
    }

    /// <summary>Finds the nth land hex of the map in cell order.</summary>
    /// <remarks>
    /// <para>Purpose: Hexes to hold the units.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A member land hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The position, from 0.</param>
    public HexCell Land(int index) => Map.Hexes.Values.Where(hex => hex.Terrain != AgentWars.Core.Terrain.TerrainKind.Water).Select(hex => hex.Cell).Order().ElementAt(index);

    /// <summary>The owner of a seat, 1 based, or Neutral for 0.</summary>
    /// <remarks>
    /// <para>Purpose: Names the owners of a case.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat number, or 0 for Neutral.</param>
    public Owner OwnerOf(int seat) => seat == 0 ? Owner.Neutral : Owner.Of(State.Seats[seat - 1].Id);

    /// <summary>Changes the state.</summary>
    /// <remarks>
    /// <para>Purpose: A test that needs a setting or a unit changed that no other method covers.</para>
    /// <para>When to use: After the units are placed.</para>
    /// <para>Expected outcome: The state is the result of the edit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit.</param>
    public void Change(Func<MatchState, MatchState> edit) => State = edit(State);

    /// <summary>Places a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Adds a unit of a seat to the scene in creation order.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat number, or 0 for Neutral.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="cell">The hex.</param>
    public MatchUnit Place(int seat, UnitType type, HexCell cell)
    {
        int number = State.Units.Length + 1;
        SideCode side = State.Seats[Math.Max(seat, 1) - 1].Code;
        MatchUnit unit = MercenaryFixture.Unit(State, OwnerOf(seat), side, type, cell, number);
        State = State with { Units = [.. State.Units, unit] };
        return unit;
    }

    /// <summary>Puts a unit aboard a carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Sets up cargo for the tests.</para>
    /// <para>When to use: After both units are placed in the same hex.</para>
    /// <para>Expected outcome: The passenger's carrier is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="passenger">The passenger.</param>
    /// <param name="carrier">The carrier.</param>
    public void SetCarrier(UnitId passenger, UnitId carrier) =>
        State = State with { Units = [.. State.Units.Select(unit => unit.Id == passenger ? unit with { Carrier = carrier } : unit)] };

    /// <summary>Fortifies a hex for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: A hex controlled by the seat with the given number of fortified tactical cells.</para>
    /// <para>When to use: By the siege cases.</para>
    /// <para>Expected outcome: The state holds the control and the cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="seat">The controlling seat.</param>
    /// <param name="count">The number of fortified cells.</param>
    public void Fortify(HexCell cell, int seat, int count) =>
        State = State with
        {
            Control = State.Control.SetItem(cell, OwnerOf(seat)),
            FortifiedCells = State.FortifiedCells.SetItem(cell, [.. HexGrid.Children(cell, Map.Profile.Resolutions.Tactical).Order().Take(count)]),
        };

    /// <summary>Makes the ledger over a scripted source.</summary>
    /// <remarks>
    /// <para>Purpose: Dice from the given draws in order. A draw of 0 is a face of 1 and a draw of 0.99 is a face of 20.</para>
    /// <para>When to use: Once the units are placed.</para>
    /// <para>Expected outcome: The ledger and its source.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="draws">The numbers the stream gives.</param>
    public (CombatLedger Ledger, ScriptedRandomSource Source) Ledger(params double[] draws)
    {
        var source = new ScriptedRandomSource(draws);
        return (new CombatLedger(Map, State, source), source);
    }
}
