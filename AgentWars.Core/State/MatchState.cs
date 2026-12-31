using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Relations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.Service;
using AgentWars.Core.Statistics;
using AgentWars.Core.Units;

namespace AgentWars.Core.State;

/// <summary>The state of a match.</summary>
/// <remarks>
/// <para>Purpose: Holds the map ID, seed, settings, seats and units, and the turn, phase, control, infrastructure and result. Only the host changes it. A hex that nobody controls has no entry in <see cref="Control"/>, and that is not the same as Neutral control.</para>
/// <para>When to use: Make one with <c>MatchSetup.Create</c> and change it only through the turn lifecycle and the rules.</para>
/// <para>Expected outcome: An immutable record, replaced by each edit and each turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MapId">The ID of the map.</param>
/// <param name="Seed">The match seed.</param>
/// <param name="Settings">The match settings.</param>
/// <param name="Seats">The seats in seat order.</param>
/// <param name="Units">The units, seat 1's first.</param>
public sealed record MatchState(string MapId, uint Seed, MatchSettings Settings, ImmutableArray<MatchSeat> Seats, ImmutableArray<MatchUnit> Units)
{
    /// <summary>The current turn.</summary>
    /// <remarks>
    /// <para>Purpose: Starts at 1 and goes up when a turn finishes.</para>
    /// <para>When to use: By the lifecycle and the outcome rules.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int TurnNumber { get; init; } = 1;

    /// <summary>Where the match is in its turn.</summary>
    /// <remarks>
    /// <para>Purpose: Starts in planning.</para>
    /// <para>When to use: By the lifecycle.</para>
    /// <para>Expected outcome: The phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchPhase Phase { get; init; } = MatchPhase.Planning;

    /// <summary>Who controls each hex.</summary>
    /// <remarks>
    /// <para>Purpose: A hex that nobody controls has no entry, and a Neutral entry means the units of a knocked-out side hold it.</para>
    /// <para>When to use: By the outcome rules.</para>
    /// <para>Expected outcome: A sorted map from hex to owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<HexCell, Owner> Control { get; init; } = ImmutableSortedDictionary<HexCell, Owner>.Empty;

    /// <summary>What each hex has now.</summary>
    /// <remarks>
    /// <para>Purpose: Starts as a copy of the map's infrastructure and falls when cities are destroyed.</para>
    /// <para>When to use: By the city hex count and the home rules.</para>
    /// <para>Expected outcome: A sorted map from hex to counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<HexCell, HexInfrastructure> Infrastructure { get; init; } = ImmutableSortedDictionary<HexCell, HexInfrastructure>.Empty;

    /// <summary>What each hex has in production.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the build queue, stored points and kept item of each hex that has any. A hex with none of them has no entry.</para>
    /// <para>When to use: By the production rules and by the edits that change a queue.</para>
    /// <para>Expected outcome: A sorted map from hex to production. Change it only through WithProduction.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<HexCell, HexProduction> Production { get; init; } = ImmutableSortedDictionary<HexCell, HexProduction>.Empty;

    /// <summary>The fortified tactical cells of each hex.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which urban cells have been fortified, because the count alone cannot say which cells a battle will find fortified.</para>
    /// <para>When to use: By the fortification rules.</para>
    /// <para>Expected outcome: A sorted map from strategic hex to its fortified tactical cells. A hex with none has no entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<HexCell, ImmutableSortedSet<HexCell>> FortifiedCells { get; init; } = ImmutableSortedDictionary<HexCell, ImmutableSortedSet<HexCell>>.Empty;

    /// <summary>The tactical cells that were damaged and the features each still has.</summary>
    /// <remarks>
    /// <para>Purpose: A cell in this dictionary is rubble. A city cell whose airport was destroyed is rubble and still counts as urban.</para>
    /// <para>When to use: By the damage, fortification and cover rules.</para>
    /// <para>Expected outcome: A sorted map. A cell that was never hit has no entry, and its features are the map's own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<HexCell, TacticalFeatures> Rubble { get; init; } = ImmutableSortedDictionary<HexCell, TacticalFeatures>.Empty;

    /// <summary>The standing orders of all seats.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what each unit does from turn to turn.</para>
    /// <para>When to use: By the order rules, once at the end of each turn.</para>
    /// <para>Expected outcome: A map from unit to order, sorted by unit ID. Code that needs the reference's text order sorts for itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<UnitId, StandingOrder> StandingOrders { get; init; } = ImmutableSortedDictionary<UnitId, StandingOrder>.Empty;

    /// <summary>Stores the production of one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the hex's entry, and removes it when the production has nothing to remember, so that no empty entries pile up.</para>
    /// <para>When to use: Every time production changes. Never write to Production in any other way.</para>
    /// <para>Expected outcome: A state with the hex changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The strategic hex.</param>
    /// <param name="production">What the hex has in production now.</param>
    public MatchState WithProduction(HexCell cell, HexProduction production) =>
        this with { Production = production.IsEmpty ? Production.Remove(cell) : Production.SetItem(cell, production) };

    /// <summary>Tells whether an owner is a seat of kind Human.</summary>
    /// <remarks>
    /// <para>Purpose: The few rules that differ by kind of seat ask this one question, so the kinds of seat are read in one place.</para>
    /// <para>When to use: Only where the reference's human and AI rules differ. Never to decide what a seat may see or may be told.</para>
    /// <para>Expected outcome: True for a seat of kind Human, false for an AI seat, for Neutral and for an owner with no seat in the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    public bool IsHuman(Owner owner) => owner.Seat is { } seat && Seats.Any(candidate => candidate.Id == seat && candidate.Kind == SeatKind.Human);

    /// <summary>Tells whether an owner is a seat that belongs to a person.</summary>
    /// <remarks>
    /// <para>Purpose: Answers "whose seat is it?" where <see cref="IsHuman"/> answers "who gives the orders?". A seat that the stand-in plays for a person who has dropped counts here, and it does not count in <see cref="IsHuman"/>, so that its orders follow the rules for AI sides while its battles follow the options for humans.</para>
    /// <para>When to use: For the shape of a battle and the offers of the battle options, and wherever a rule counts the people of the match.</para>
    /// <para>Expected outcome: True for a seat of kind Human and for a stand-in seat. False for any other AI seat, for Neutral and for an owner with no seat in the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    public bool CountsAsHuman(Owner owner) => owner.Seat is { } seat && Seats.Any(candidate => candidate.Id == seat && candidate.CountsAsHuman);

    /// <summary>Changes one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the seat with the result of the change and keeps the seat order.</para>
    /// <para>When to use: Whenever a rule changes a single seat, such as its credits or hire orders.</para>
    /// <para>Expected outcome: A state with the changed seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat to change.</param>
    /// <param name="change">Gives the changed seat.</param>
    public MatchState WithSeat(SeatId seat, Func<MatchSeat, MatchSeat> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        return this with { Seats = [.. Seats.Select(candidate => candidate.Id == seat ? change(candidate) : candidate)] };
    }

    /// <summary>What the sides said to each other, and their stances and agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the messages, drafts and stances of the match. It is deliberately outside <see cref="MatchSeat.Memory"/>, because a consultation that ends puts back its whole copy of that memory and would undo what others stored meanwhile.</para>
    /// <para>When to use: Change it only through the rules of <c>AgentWars.Core.Diplomacy</c>. A prompt reads it only through <see cref="CommanderDiplomacy"/>.</para>
    /// <para>Expected outcome: <see cref="MatchDiplomacy.Empty"/> until someone speaks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchDiplomacy Diplomacy { get; init; } = MatchDiplomacy.Empty;

    /// <summary>The history of agreements, stances and postures, turn by turn.</summary>
    /// <remarks>
    /// <para>Purpose: The match keeps only the latest state of each, but the charts draw them turn by turn. It sits beside <see cref="Diplomacy"/> and not in it, so nothing that reads for an AI side comes across it.</para>
    /// <para>When to use: Change it only through <see cref="Relations.RelationsRecorder"/>. Never put it in a prompt or in a view.</para>
    /// <para>Expected outcome: <see cref="Relations.RelationsHistory.Empty"/> until something is recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RelationsHistory Relations { get; init; } = RelationsHistory.Empty;

    /// <summary>The numbers of every side, turn by turn.</summary>
    /// <remarks>
    /// <para>Purpose: The line charts draw every turn, and the match keeps only the latest state. It sits beside <see cref="Relations"/>, which holds the stances and postures that the relationship charts read.</para>
    /// <para>When to use: Change it only through <see cref="Statistics.StatisticsRecorder"/>. Never put it in a prompt or in a view.</para>
    /// <para>Expected outcome: <see cref="Statistics.StatisticsHistory.Empty"/> until the host records the opening turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StatisticsHistory Statistics { get; init; } = StatisticsHistory.Empty;

    /// <summary>The result of an ended match.</summary>
    /// <remarks>
    /// <para>Purpose: Set when the match ends.</para>
    /// <para>When to use: By the lifecycle.</para>
    /// <para>Expected outcome: Null while the match goes on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchResult? Result { get; init; }

    /// <summary>The battle that is being fought, if one is.</summary>
    /// <remarks>
    /// <para>Purpose: The port's replacement for the reference's active tactical battle, which it keeps in memory and a database row.</para>
    /// <para>When to use: By the host's battle runner, the views and the match file.</para>
    /// <para>Expected outcome: Null when no battle runs. The strategic phase stays Planning while one does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Battle? Battle { get; init; }

    /// <summary>The cargo assignments that the strategic map held when the battle started.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's transport baseline. A battle changes who rides on whom, and the end of the battle puts the assignments back.</para>
    /// <para>When to use: When a battle starts and ends.</para>
    /// <para>Expected outcome: Null when no battle runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TransportLink>? TransportBaseline { get; init; }

    /// <summary>The callbacks of the AI parties, put away while they fight.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's callback stash.</para>
    /// <para>When to use: When a battle starts and ends.</para>
    /// <para>Expected outcome: Null when no battle runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CallbackStash? CallbackStash { get; init; }

    /// <summary>The humans who have fought a battle in this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Each human may fight at most one battle in a turn, whichever way it started.</para>
    /// <para>When to use: When a battle is offered or requested.</para>
    /// <para>Expected outcome: Empty at the start of a turn, and cleared when a turn resolves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedSet<SeatId> FoughtThisTurn { get; init; } = [];

    /// <summary>The number of battles that have started in this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each battle of a turn its own id.</para>
    /// <para>When to use: When a battle starts.</para>
    /// <para>Expected outcome: 0 at the start of a turn, and cleared when a turn resolves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int BattlesThisTurn { get; init; }

    /// <summary>The hex each unit stood in before its latest move.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's strategic previous-hex memory. It decides the side from which a unit enters a battle. A unit's entry is written when its hex changes, in a march, an air ferry or cargo that follows its carrier, and stays until the unit moves again.</para>
    /// <para>When to use: When a battle is placed, and when the match file is written.</para>
    /// <para>Expected outcome: Empty at the start of a match. Entries of units that no longer exist stay, as in the reference. It is never sent to a view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<UnitId, HexCell> PreviousHexes { get; init; } = ImmutableSortedDictionary<UnitId, HexCell>.Empty;

    /// <summary>The battles that were chosen and not yet fought, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a loaded match fight the battles that were waiting behind the open one.</para>
    /// <para>When to use: Written by the host's keeper just before a write, and read by a load.</para>
    /// <para>Expected outcome: Empty when no battle waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> ChosenBattles { get; init; } = [];

    /// <summary>The AI sides' plans for a turn that opened with a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a load that finds a battle open at the start of a turn keep the plans that were made while it was open.</para>
    /// <para>When to use: Written by the host's keeper just before a write, and read and cleared by a load. Never shown to a client.</para>
    /// <para>Expected outcome: Null in a match that is being played, and in a file of any other turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TurnPlans? TurnPlans { get; init; }

    /// <summary>What decides which AI sides a load asks.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a load skip the same sides as the match that was stopped, at its open turn or battle beat.</para>
    /// <para>When to use: Written by the host's keeper just before a write, and read and cleared by a load. Never shown to a client.</para>
    /// <para>Expected outcome: Null in a match that is being played, and in a file from before the key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsultBasis? ConsultBasis { get; init; }

    /// <summary>The units that each active AI seat saw at the last planning.</summary>
    /// <remarks>
    /// <para>Purpose: A sight line is a new contact only when a unit on its target is not in this list. It survives a save and a load.</para>
    /// <para>When to use: By <see cref="Sight.SightCues"/>, and when the state is stored.</para>
    /// <para>Expected outcome: Empty at the start, and cleared when the option is turned on during a match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<SeatId, ImmutableSortedSet<UnitId>> SightCueMemory { get; init; } = ImmutableSortedDictionary<SeatId, ImmutableSortedSet<UnitId>>.Empty;

    /// <summary>What each unit has done, for the units that have a record.</summary>
    /// <remarks>
    /// <para>Purpose: A unit's rank and service tip come from its record, which survives a save and a load.</para>
    /// <para>When to use: Read through <see cref="ServiceLookup.Of"/>. Only the rules write it.</para>
    /// <para>Expected outcome: A unit with no entry has <see cref="ServiceRecord.Empty"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<UnitId, ServiceRecord> ServiceRecords { get; init; } = ImmutableSortedDictionary<UnitId, ServiceRecord>.Empty;
}
