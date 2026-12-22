using System.Collections.Immutable;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.State;

/// <summary>A seat of a match.</summary>
/// <remarks>
/// <para>Purpose: Holds the seat's kind, side code, home, doctrine and knockout state. Every seat is a peer, human or AI.</para>
/// <para>When to use: In the match state.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The seat ID.</param>
/// <param name="Kind">Whether a person or a commander plays the seat.</param>
/// <param name="Code">The side code that unit IDs and prompts use.</param>
/// <param name="Home">The home region.</param>
/// <param name="Doctrine">The doctrine of an AI seat, or null for a human seat.</param>
public sealed record MatchSeat(SeatId Id, SeatKind Kind, SideCode Code, HomeRegion Home, SeatDoctrine? Doctrine)
{
    /// <summary>The credits the seat holds.</summary>
    /// <remarks>
    /// <para>Purpose: Pays for mercenaries and is raised by credit items in the build queues.</para>
    /// <para>When to use: By the production and hire rules.</para>
    /// <para>Expected outcome: A number of credits, never negative.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Credits { get; init; }

    /// <summary>The number that the next hire order of the seat takes.</summary>
    /// <remarks>
    /// <para>Purpose: Hire numbers count for each seat and not for the match, because a gap in a shared number would tell a seat that another seat has hired.</para>
    /// <para>When to use: When the seat places a hire order.</para>
    /// <para>Expected outcome: 1 for a new seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int NextHireNumber { get; init; } = 1;

    /// <summary>The hire orders that the seat has placed this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what the end of the turn fills.</para>
    /// <para>When to use: By the hire rules.</para>
    /// <para>Expected outcome: The orders in the order that they were placed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HireOrder> HireOrders { get; init; } = [];

    /// <summary>What the seat knows of the map and of other units.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps fog of war for the seat. Only the host and this seat may read it.</para>
    /// <para>When to use: By the fog rules and by the view of the seat.</para>
    /// <para>Expected outcome: Empty when fog is off or nothing has been seen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatIntel Intel { get; init; } = SeatIntel.Empty;

    /// <summary>The unit numbers that the seat has used.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each new unit the next number of its type, so no ID is used twice.</para>
    /// <para>When to use: When the seat forms a unit.</para>
    /// <para>Expected outcome: One entry for each type that the seat has formed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<UnitType, UnitSequence> Sequences { get; init; } = ImmutableSortedDictionary<UnitType, UnitSequence>.Empty;

    /// <summary>The hexes whose build queue is paused for this seat.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers a pause so that the seat is told once.</para>
    /// <para>When to use: By the production rules.</para>
    /// <para>Expected outcome: A sorted set of hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedSet<HexCell> PausedQueues { get; init; } = [];

    /// <summary>Gives the next unit ID and display number of a type, and the seat that has used them.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the next number of the type, so the number of a lost unit is never used again.</para>
    /// <para>When to use: When the seat forms a unit, from setup, production or a hire.</para>
    /// <para>Expected outcome: The new ID, its display number and the changed seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    internal (UnitId Id, int DisplayOrder, MatchSeat Seat) NextUnit(UnitType type)
    {
        UnitSequence last = Sequences.GetValueOrDefault(type);
        var next = new UnitSequence(last.LastOrdinal + 1, last.LastDisplayOrder + 1);
        return (new UnitId(Code, type, next.LastOrdinal), next.LastDisplayOrder, this with { Sequences = Sequences.SetItem(type, next) });
    }

    /// <summary>Gives the next display number of a type without using an ID number.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that changes owner keeps its ID but takes the next display number of its new owner.</para>
    /// <para>When to use: When a rehire is filled.</para>
    /// <para>Expected outcome: The display number and the changed seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    internal (int DisplayOrder, MatchSeat Seat) NextDisplayOrder(UnitType type)
    {
        UnitSequence last = Sequences.GetValueOrDefault(type);
        var next = last with { LastDisplayOrder = last.LastDisplayOrder + 1 };
        return (next.LastDisplayOrder, this with { Sequences = Sequences.SetItem(type, next) });
    }

    /// <summary>What the last resolved turn did to the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the seat's report in the state, so a client that joins or reconnects, and a knocked-out seat, can read what happened to it.</para>
    /// <para>When to use: Set by <see cref="StrategicTurn"/> when a turn resolves, and shown in the seat's own view only.</para>
    /// <para>Expected outcome: Null until the first turn resolves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TurnReport? LastTurn { get; init; }

    /// <summary>The nickname that the player chose.</summary>
    /// <remarks>
    /// <para>Purpose: A seat with no chosen name stores none. The default text belongs to display and prompts.</para>
    /// <para>When to use: When showing the seat.</para>
    /// <para>Expected outcome: The cleaned name, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Nickname { get; init; }

    /// <summary>How the seat was knocked out.</summary>
    /// <remarks>
    /// <para>Purpose: Set when a knockout is applied.</para>
    /// <para>When to use: By <see cref="IsActive"/> and the outcome rules.</para>
    /// <para>Expected outcome: Null while the seat is active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatKnockout? Knockout { get; init; }

    /// <summary>The seat's final place.</summary>
    /// <remarks>
    /// <para>Purpose: Set when the seat is knocked out or ranked at the end.</para>
    /// <para>When to use: By the result display.</para>
    /// <para>Expected outcome: Null until then.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Place { get; init; }

    /// <summary>What the seat's commander remembers between turns.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the notes, campaign, posture, operations and marks of a model-led seat with the seat, so one save file and one projection rule cover all of it.</para>
    /// <para>When to use: Read it when a commander is consulted or a turn leaves notes behind. It never reaches a view.</para>
    /// <para>Expected outcome: <see cref="CommanderMemory.Empty"/> for a seat that no model leads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderMemory Memory { get; init; } = CommanderMemory.Empty;

    /// <summary>Whether the seat is still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: True until a knockout is stored.</para>
    /// <para>When to use: By the outcome rules.</para>
    /// <para>Expected outcome: True for a seat with no knockout.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsActive => Knockout is null;

    /// <summary>The model settings that lead the seat, without a key.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a match file name the model of an AI seat, so a load can lead it again.</para>
    /// <para>When to use: Written by the host's keeper just before a write, and read by a load. It never reaches a view.</para>
    /// <para>Expected outcome: Null for a human seat and for a scripted commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatCommander? Commander { get; init; }

    /// <summary>What the seat's commander has used.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the cost, consultation count and thinking time over a load.</para>
    /// <para>When to use: Written by the host's keeper just before a write, and read by a load.</para>
    /// <para>Expected outcome: <see cref="CommanderTally.Empty"/> for a seat that no model has led.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderTally Tally { get; init; } = CommanderTally.Empty;

    /// <summary>The beat notes of the open battle that the seat's commander keeps.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a loaded battle give a model-led party the notes of its earlier beats.</para>
    /// <para>When to use: Written by the host's keeper just before a write, and read by a load. It never reaches a view.</para>
    /// <para>Expected outcome: Empty when no battle is open or the seat took no note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<BattleBeatNote> BattleNotes { get; init; } = [];

    /// <summary>That a person held this AI seat before.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a later load return the seat to a person, with their nickname.</para>
    /// <para>When to use: Set when a human seat is handed to the AI, and cleared when it returns. It never reaches a client.</para>
    /// <para>Expected outcome: Null for a seat that no person held, or that a person holds now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public FormerPlayer? FormerPlayer { get; init; }

    /// <summary>Whether the seat wants to be offered battles.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's "Offer tactical battles" preference, which it keeps on the player's computer and the port keeps with the seat.</para>
    /// <para>When to use: When the host decides whether to show a battle offer.</para>
    /// <para>Expected outcome: True by default. A seat that turns it off still gets the pause and the probe, and its offer is answered as Ignore.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OffersBattles { get; init; } = true;

    /// <summary>Whether the stand-in commander plays this seat for a person who has dropped.</summary>
    /// <remarks>
    /// <para>Purpose: A stand-in seat has kind AI so that consultations and orders work, and this mark says that it belongs to a person.</para>
    /// <para>When to use: Set when a human seat is handed to the stand-in, and cleared when it returns.</para>
    /// <para>Expected outcome: False for every other seat. A load turns a marked seat back into a vacant human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsStandIn { get; init; }

    /// <summary>Tells whether the seat belongs to a person, whoever plays it now.</summary>
    /// <remarks>
    /// <para>Purpose: Answers "whose seat is it?" and not "who makes the orders?". A seat of kind Human is a person's, and so is a seat of kind AI that the stand-in plays for a person who has dropped.</para>
    /// <para>When to use: For reading rights, the audience of Public, the battle option for humans against AI sides, and any rule that counts the people in a match. Use <see cref="Kind"/> where the rule is about who gives the orders, such as how a draft is cleaned.</para>
    /// <para>Expected outcome: True for a seat of kind Human or for a stand-in seat. False for every other AI seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CountsAsHuman => Kind == SeatKind.Human || IsStandIn;
}
