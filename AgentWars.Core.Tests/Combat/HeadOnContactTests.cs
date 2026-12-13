using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Checks which side holds its hex when two groups cross in opposite directions.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's head-on contact, initiative and strategic contact tests, with seat owners and hexes of a real map.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Opposed trades are contacts, other trades are not, and the drawn hex is reproducible.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HeadOnContactTests
{
    /// <summary>The first side's seat 1 owner.</summary>
    /// <remarks>
    /// <para>Purpose: One of the movers' owners.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Owner One = Owner.Of(new SeatId(1));

    /// <summary>The second side's owner.</summary>
    /// <remarks>
    /// <para>Purpose: The other movers' owner.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Owner Two = Owner.Of(new SeatId(2));

    /// <summary>The third seat's owner.</summary>
    /// <remarks>
    /// <para>Purpose: A third party of the ring case.</para>
    /// <para>When to use: By the ring case.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Owner Three = Owner.Of(new SeatId(3));

    /// <summary>Makes an infantry unit ID of an AI side.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the cases.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: An ID whose text sorts by its number as text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The unit's number.</param>
    private static UnitId Id(int number) => new(new SideCode(SeatKind.Ai, 1), UnitType.Infantry, number);

    /// <summary>Gives a state and three distinct hexes of its map in text order.</summary>
    /// <remarks>
    /// <para>Purpose: The hexes to trade and a state whose seed and turn name the streams.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The state and three hexes, lowest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (MatchState State, HexCell X, HexCell Y, HexCell Z) Setup()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell[] cells = [.. fixture.Map.Hexes.Keys.Order().Take(3)];
        return (fixture.State, cells[0], cells[1], cells[2]);
    }

    /// <summary>Opposed movers that trade hexes meet in the drawn hex, and the holders lose their move.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case and the rule of the held hex from the draw.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One contact. The hex below one half of the draw is the low hex, and the units that stand there are cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpposedMoversThatTradeCellsMeetInTheDrawnCell()
    {
        (MatchState state, HexCell x, HexCell y, _) = Setup();
        var sources = new RememberingRandomSources(new SeededRandomSources());
        (var contacts, HashSet<UnitId> cancelled) = HeadOnContact.Resolve(state, [new HeadOnMover(Id(1), One, x, y), new HeadOnMover(Id(2), Two, y, x)], sources);
        HeadOnRecord contact = Assert.Single(contacts);
        Assert.Equal(contact.Roll < 0.5 ? x : y, contact.Held);
        UnitId holder = contact.Held == x ? Id(1) : Id(2);
        UnitId enterer = contact.Held == x ? Id(2) : Id(1);
        Assert.Equal([holder], contact.Holding);
        Assert.Equal([enterer], contact.Entering);
        Assert.Equal([holder], cancelled);
        (RandomSequence stream, List<double> values) = Assert.Single(sources.Streams);
        Assert.Equal(RandomPurpose.HeadOnContact, stream.Purpose);
        Assert.Equal(contact.Seed, stream.Seed);
        Assert.Equal([contact.Roll], values);
    }

    /// <summary>Every mover between the two hexes joins the contact, and the lists are in text order of unit IDs.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case, with IDs whose number order differs from their text order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One draw, and the entering units sorted as text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryMoverBetweenTheTwoCellsJoinsTheContact()
    {
        (MatchState state, HexCell x, HexCell y, _) = Setup();
        var sources = new RememberingRandomSources(new SeededRandomSources());
        (var contacts, HashSet<UnitId> cancelled) = HeadOnContact.Resolve(state, [new HeadOnMover(Id(10), One, x, y), new HeadOnMover(Id(2), One, x, y), new HeadOnMover(Id(3), Two, y, x)], sources);
        HeadOnRecord contact = Assert.Single(contacts);
        Assert.Single(sources.Streams);
        if (contact.Held == x)
        {
            Assert.Equal([Id(10), Id(2)], contact.Holding);
            Assert.Equal([Id(3)], contact.Entering);
        }
        else
        {
            Assert.Equal([Id(3)], contact.Holding);
            Assert.Equal([Id(10), Id(2)], contact.Entering);
        }

        Assert.Equal(contact.Holding.Length, cancelled.Count);
    }

    /// <summary>A trade between two units of one owner, and a ring of three hexes, are no contacts.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No contact, no cancelled unit and no stream opened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SameOwnerTradesAndRingsAreNotContacts()
    {
        (MatchState state, HexCell x, HexCell y, HexCell z) = Setup();
        var sources = new RememberingRandomSources(new SeededRandomSources());
        (var same, HashSet<UnitId> sameCancelled) = HeadOnContact.Resolve(state, [new HeadOnMover(Id(1), One, x, y), new HeadOnMover(Id(2), One, y, x)], sources);
        (var ring, HashSet<UnitId> ringCancelled) = HeadOnContact.Resolve(state, [new HeadOnMover(Id(1), One, x, y), new HeadOnMover(Id(2), Two, y, z), new HeadOnMover(Id(3), Three, z, x)], sources);
        Assert.Empty(same);
        Assert.Empty(sameCancelled);
        Assert.Empty(ring);
        Assert.Empty(ringCancelled);
        Assert.Empty(sources.Streams);
    }

    /// <summary>The drawn hex is the same however the pair is listed, and different pairs reach both hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two initiative cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same hex for both directions and for a second run, and both low and high among many pairs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHeldCellIsReproducibleAndBothCellsAreReached()
    {
        (MatchState state, HexCell x, HexCell y, _) = Setup();
        HexCell Held(HexCell from, HexCell to) =>
            Assert.Single(HeadOnContact.Resolve(state, [new HeadOnMover(Id(1), One, from, to), new HeadOnMover(Id(2), Two, to, from)], new SeededRandomSources()).Contacts).Held;
        Assert.Equal(Held(x, y), Held(y, x));
        Assert.Equal(Held(x, y), Held(x, y));
        HexCell[] cells = [.. OrderFixture.Start(false).Map.Hexes.Keys.Order().Take(65)];
        List<bool> lows = [.. Enumerable.Range(0, 64).Select(index => Held(cells[index], cells[index + 1]) == cells[index])];
        Assert.Contains(true, lows);
        Assert.Contains(false, lows);
    }

    /// <summary>An order of a unit that is gone makes no contact.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of a unit destroyed before movement, through the movement step.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No contact, the survivor moves, and no head-on stream is opened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitThatIsGoneMakesNoContact()
    {
        OrderFixture start = OrderFixture.Start(false);
        HexCell next = start.Map.Hexes.Keys.Order().First(cell => cell != start.Base && HexRange.IsWithin(start.Base, cell, 1));
        (OrderFixture fixture, MatchUnit mine) = start.WithOwn(start.Base, UnitType.Infantry, 71);
        var sources = new RememberingRandomSources(new SeededRandomSources());
        var ledger = new CombatLedger(fixture.Map, fixture.State, new ScriptedRandomSource(0.5));
        TurnMovement.Resolve(ledger, [new UnitMove(mine.Id, next), new UnitMove(Id(99), start.Base)], [], sources);
        Assert.Empty(ledger.HeadOnContacts);
        Assert.Empty(sources.Streams);
        Assert.Equal(next, ledger.State.Units.First(unit => unit.Id == mine.Id).Cell);
    }

    /// <summary>Two units that trade hexes both end in the drawn hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the strategic case through the movement step. The holder stays and the other enters.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both units stand in the held hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnitsThatTradeHexesMeetInTheDrawnHex()
    {
        OrderFixture start = OrderFixture.Start(false);
        HexCell next = start.Map.Hexes.Keys.Order().First(cell => cell != start.Base && HexRange.IsWithin(start.Base, cell, 1));
        (OrderFixture withOne, MatchUnit mine) = start.WithOwn(start.Base, UnitType.Infantry, 71);
        MatchUnit theirs = MercenaryFixture.Unit(withOne.State, Owner.Of(new SeatId(2)), withOne.State.Seats[1].Code, UnitType.Infantry, next, 72);
        MatchState state = withOne.State with { Units = [.. withOne.State.Units, theirs] };
        var ledger = new CombatLedger(withOne.Map, state, new ScriptedRandomSource(0.5));
        TurnMovement.Resolve(ledger, [new UnitMove(mine.Id, next), new UnitMove(theirs.Id, start.Base)], [], new SeededRandomSources());
        HeadOnRecord contact = Assert.Single(ledger.HeadOnContacts);
        Assert.All([mine.Id, theirs.Id], id => Assert.Equal(contact.Held, ledger.State.Units.First(unit => unit.Id == id).Cell));
    }
}
