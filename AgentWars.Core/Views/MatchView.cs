using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Views;

/// <summary>Everything one seat may know about a match.</summary>
/// <remarks>
/// <para>Purpose: The only thing a client receives. Each member is listed on purpose, so no part of the match state, the seed, or another seat's private data can reach a client by accident.</para>
/// <para>When to use: Built by <see cref="MatchViewProjection.For"/> for one seat and sent to that seat's client or commander.</para>
/// <para>Expected outcome: Public facts, the seat's own units, orders, queues, credits, hires and last report, and what its fog lets it see. With fog off a view holds every unit, controller and fortified count and no intel.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat the view is for.</param>
/// <param name="MapId">The map being played.</param>
/// <param name="TurnNumber">The current turn.</param>
/// <param name="Phase">The phase of the turn.</param>
/// <param name="Settings">The match settings, which say whether fog is on and whether the match has a turn limit.</param>
/// <param name="Seats">Every seat, in seat order.</param>
/// <param name="Result">The result, or null while the match goes on.</param>
/// <param name="CityCounts">Each seat's count of city hexes in a match with a turn limit and in every match that has ended, or null in any other match.</param>
/// <param name="Own">The seat's private data.</param>
/// <param name="Controllers">The current controller of each hex that the seat knows, home-region hexes included. A hex that nobody controls has no entry, and neither has a hex that the seat may not know.</param>
/// <param name="Fortifications">The current fortified count of each fortified hex that the seat knows.</param>
/// <param name="OtherUnits">The units of other owners that the seat can see now, or every one with fog off.</param>
/// <param name="HexSightings">The hexes the seat has explored, with fog on. Empty with fog off.</param>
/// <param name="UnitSightings">The sightings of other owners' units, with fog on. Empty with fog off.</param>
public sealed record MatchView(
    SeatId Seat,
    string MapId,
    int TurnNumber,
    MatchPhase Phase,
    MatchSettings Settings,
    ImmutableArray<SeatSummary> Seats,
    MatchResult? Result,
    ImmutableArray<SeatCityCount>? CityCounts,
    OwnView Own,
    ImmutableArray<HexControl> Controllers,
    ImmutableArray<HexFortification> Fortifications,
    ImmutableArray<SeenUnit> OtherUnits,
    ImmutableArray<HexSighting> HexSightings,
    ImmutableArray<UnitIntel> UnitSightings)
{
    /// <summary>Gets the hexes whose current counts differ from the printed ones, where the seat knows them.</summary>
    /// <remarks>
    /// <para>Purpose: A seat knows the current counts of every hex it has explored, as it knows the controller and the fortifications.</para>
    /// <para>When to use: By the client's drawing of damage.</para>
    /// <para>Expected outcome: Rows in hex order, empty until something is damaged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexDamage> Damage { get; init; } = [];

    /// <summary>What a human seat may know of its diplomacy.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player whom they may write to, what drafts they hold, and which agreements an AI has recorded with them. The messages are sent apart, because this view is sent again after every edit.</para>
    /// <para>When to use: Read by the client of a human seat.</para>
    /// <para>Expected outcome: <see cref="SeatDiplomacy.None"/> for the view of an AI seat, of an observer and of every side, and for a view that is built directly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatDiplomacy Diplomacy { get; init; } = SeatDiplomacy.None;

    /// <summary>The battle in progress, with its sides for everyone and its hex only for a seat that sees it, or null.</summary>
    public ActiveBattle? ActiveBattle { get; init; }
}

/// <summary>The public facts about one seat.</summary>
/// <remarks>
/// <para>Purpose: Every seat knows who is in the match, under what code and from which home, and who is out.</para>
/// <para>When to use: In <see cref="MatchView.Seats"/>.</para>
/// <para>Expected outcome: No credits, orders or intel.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The seat.</param>
/// <param name="Kind">Human or AI. A seat that the stand-in plays for a person who has dropped shows as human, so that no client changes its symbols, its name or its controls.</param>
/// <param name="Code">The side code that prefixes the seat's unit IDs.</param>
/// <param name="HomeId">The ID of the seat's home region.</param>
/// <param name="Nickname">The seat's nickname, or null.</param>
/// <param name="Knockout">How and when the seat went out, or null while it is in.</param>
/// <param name="Place">The seat's final place, or null while it is in.</param>
public sealed record SeatSummary(SeatId Id, SeatKind Kind, SideCode Code, string HomeId, string? Nickname, SeatKnockout? Knockout, int? Place)
{
    /// <summary>The doctrine of an AI seat, shown to every client once the match has ended.</summary>
    /// <remarks>
    /// <para>Purpose: A random choice stays hidden while the match runs. At the end the result screen names what the seat drew.</para>
    /// <para>When to use: By the end-of-match standings.</para>
    /// <para>Expected outcome: Null while the match runs, for a human seat, and for a view that does not know it. The seat's choice and drawn doctrine for an AI seat after the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatDoctrine? RevealedDoctrine { get; init; }

    /// <summary>Whether the stand-in commander plays the seat for a person who has dropped.</summary>
    /// <remarks>
    /// <para>Purpose: The seat still shows as human. This mark lets a client say that the stand-in plays it now.</para>
    /// <para>When to use: By the players list and the seat's tag.</para>
    /// <para>Expected outcome: False for every seat the stand-in does not play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsStandIn { get; init; }
}

/// <summary>One seat's count of city hexes.</summary>
/// <remarks>
/// <para>Purpose: A match with a turn limit is decided by city hexes, and the reference shows the counts to its human under fog too.</para>
/// <para>When to use: In <see cref="MatchView.CityCounts"/>.</para>
/// <para>Expected outcome: The count of the hexes with a city that the seat controls.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="CityHexes">The count.</param>
public sealed record SeatCityCount(SeatId Seat, int CityHexes);

/// <summary>The private data of the viewing seat.</summary>
/// <remarks>
/// <para>Purpose: Groups what only the seat itself may see, so it is clear which parts of a view are private.</para>
/// <para>When to use: As <see cref="MatchView.Own"/>.</para>
/// <para>Expected outcome: Only the seat's own values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Units">The seat's units.</param>
/// <param name="StandingOrders">The seat's standing orders.</param>
/// <param name="Queues">The build queues and stored points of the hexes the seat controls.</param>
/// <param name="Credits">The seat's credits.</param>
/// <param name="HireOrders">The seat's hire orders.</param>
/// <param name="LastTurn">What the last resolved turn did to the seat, or null before the first.</param>
public sealed record OwnView(
    ImmutableArray<OwnUnit> Units,
    ImmutableArray<StandingOrder> StandingOrders,
    ImmutableArray<HexBuildPlan> Queues,
    int Credits,
    ImmutableArray<HireOrder> HireOrders,
    TurnReport? LastTurn)
{
    /// <summary>Tells whether the seat has fought a tactical battle this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client show no battle marker for a seat that has had its one battle of the turn.</para>
    /// <para>When to use: Read in a planning view.</para>
    /// <para>Expected outcome: True from the end of the seat's first battle until the turn resolves. A seat that never fights has it false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool FoughtThisTurn { get; init; }
}

/// <summary>One of the viewing seat's units.</summary>
/// <remarks>
/// <para>Purpose: A unit with what the seat's own screen needs, with its birth hex and the code of its origin flag.</para>
/// <para>When to use: In <see cref="OwnView.Units"/>.</para>
/// <para>Expected outcome: The unit's ID, hex, display number, the turn it was formed and whether it is a mercenary.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The unit.</param>
/// <param name="Cell">Its hex.</param>
/// <param name="DisplayOrder">Its display number.</param>
/// <param name="FormedTurn">The turn it was formed.</param>
/// <param name="IsMercenary">Whether it is a mercenary.</param>
/// <param name="Carrier">The unit that carries it, or null.</param>
public sealed record OwnUnit(UnitId Id, HexCell Cell, int DisplayOrder, int FormedTurn, bool IsMercenary, UnitId? Carrier = null)
{
    /// <summary>What the unit has done.</summary>
    /// <remarks>
    /// <para>Purpose: The client shows it in the unit tip and applies the rank benefits to its own units.</para>
    /// <para>When to use: Only for this seat's own units. Another side's record goes out only as a birth record, when the viewer may read it.</para>
    /// <para>Expected outcome: The record, or null for a missile and for a view from before records.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ServiceRecord? Service { get; init; }

    /// <summary>The hex that the unit was born in.</summary>
    /// <remarks>
    /// <para>Purpose: The range rules in bad weather read the weather tags of the birth hex, so the client needs it to check an order.</para>
    /// <para>When to use: Only for this seat's own units. An enemy's birth hex is never sent, because it would tell a player more than the flag does.</para>
    /// <para>Expected outcome: <c>unit.Origin.StrategicCell</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? BirthCell { get; init; }

    /// <summary>The words that name the place the unit was born in.</summary>
    /// <remarks>
    /// <para>Purpose: The Bonuses tip shows it after Origin.</para>
    /// <para>When to use: When a unit's tip is described.</para>
    /// <para>Expected outcome: The reference's label, such as "Texas, United States", or null when the unit has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? BirthPlace { get; init; }

    /// <summary>The terrain of the unit's birth hex.</summary>
    /// <remarks>
    /// <para>Purpose: The Bonuses tip shows it after Terrain.</para>
    /// <para>When to use: When a unit's tip is described.</para>
    /// <para>Expected outcome: The kind, or null when the unit has no origin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Terrain.TerrainKind? BirthTerrain { get; init; }

    /// <summary>The code of the flag that the unit shows.</summary>
    /// <remarks>
    /// <para>Purpose: The client cannot work out the flag from the birth hex, because the birth area is picked inside the hex with the match seed.</para>
    /// <para>When to use: By the stack callout and the selection panel.</para>
    /// <para>Expected outcome: The subdivision code or else the country code of the birth area, or null when it has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? OriginCode { get; init; }

    /// <summary>The steps that the unit has lost.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the seat see which units are damaged.</para>
    /// <para>When to use: Through the hit counts of the match, to show a unit's strength.</para>
    /// <para>Expected outcome: 0 for a whole unit, and always 0 when step losses are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int StepsLost { get; init; }
}

/// <summary>The current counts of a damaged hex.</summary>
/// <remarks>
/// <para>Purpose: Shows what a seat knows of damage, which follows the rule for fortifications.</para>
/// <para>When to use: In <see cref="MatchView.Damage"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Infrastructure">Its current urban cells, airports and seaports.</param>
public sealed record HexDamage(HexCell Cell, Maps.HexInfrastructure Infrastructure);

/// <summary>A unit of another owner that the seat can see.</summary>
/// <remarks>
/// <para>Purpose: Shows what a unit of someone else is and where, and nothing about its history.</para>
/// <para>When to use: In <see cref="MatchView.OtherUnits"/>.</para>
/// <para>Expected outcome: ID, owner, hex, display number and the code of its origin flag. The type is in the ID.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The unit.</param>
/// <param name="Owner">Its owner, which may be Neutral.</param>
/// <param name="Cell">Its hex.</param>
/// <param name="DisplayOrder">Its display number.</param>
public sealed record SeenUnit(UnitId Id, Owner Owner, HexCell Cell, int DisplayOrder)
{
    /// <summary>The code of the flag that the unit shows.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client show the origin flag of every unit it sees.</para>
    /// <para>When to use: By the stack callout and the selection panel.</para>
    /// <para>Expected outcome: The subdivision code or else the country code of the birth area. It is never the birth hex, the birth terrain or the area name: a birth hex would tell a player more than the flag does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? OriginCode { get; init; }

    /// <summary>The steps that the unit has lost.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the seat see which units are damaged.</para>
    /// <para>When to use: Through the hit counts of the match, to show a unit's strength.</para>
    /// <para>Expected outcome: 0 for a whole unit, and always 0 when step losses are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int StepsLost { get; init; }
}

/// <summary>The controller of one hex.</summary>
/// <remarks>
/// <para>Purpose: One row of <see cref="MatchView.Controllers"/>.</para>
/// <para>When to use: In a view.</para>
/// <para>Expected outcome: The owner as of now.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Owner">The controller.</param>
public sealed record HexControl(HexCell Cell, Owner Owner);

/// <summary>The fortified count of one hex.</summary>
/// <remarks>
/// <para>Purpose: One row of <see cref="MatchView.Fortifications"/>.</para>
/// <para>When to use: In a view.</para>
/// <para>Expected outcome: The count of fortified cells as of now, at least 1.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Count">The fortified cells in it.</param>
public sealed record HexFortification(HexCell Cell, int Count);

/// <summary>What the seat remembers of one explored hex.</summary>
/// <remarks>
/// <para>Purpose: One row of <see cref="MatchView.HexSightings"/>.</para>
/// <para>When to use: In a view with fog on.</para>
/// <para>Expected outcome: Whether the hex is in sight now and when it was last seen.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="IsVisible">Whether it is in sight now.</param>
/// <param name="LastSeenTurn">The turn it was last in sight.</param>
public sealed record HexSighting(HexCell Cell, bool IsVisible, int LastSeenTurn);

/// <summary>The queue and stored points of one hex.</summary>
/// <remarks>
/// <para>Purpose: One row of <see cref="OwnView.Queues"/>.</para>
/// <para>When to use: In the seat's own view.</para>
/// <para>Expected outcome: The queue in order, the points and the keep-building item.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Queue">The entries.</param>
/// <param name="StoredPoints">The points stored toward the next item.</param>
/// <param name="KeepBuilding">The item that repeats, or null.</param>
public sealed record HexBuildPlan(HexCell Cell, ImmutableArray<Production.QueueEntry> Queue, int StoredPoints, Production.QueueItem? KeepBuilding);
