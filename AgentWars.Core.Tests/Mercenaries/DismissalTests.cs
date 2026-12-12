using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Mercenaries;

/// <summary>Tests dismissing a mercenary and the fire risk check.</summary>
/// <remarks>
/// <para>Purpose: Ports the dismissal and fire risk cases of the reference without cargo.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's refusals, and no refusal that depends on a hidden unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DismissalTests
{
    /// <summary>Seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: The seat that dismisses in every test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);

    /// <summary>Gives a match where seat 1 holds one mercenary on a city hex and no other city hex.</summary>
    /// <remarks>
    /// <para>Purpose: The fire risk cases need a seat that one dismissal can knock out.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The map, state, the mercenary and its hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State, MatchUnit Mercenary, HexCell Hex) Start(bool fog)
    {
        (GameMap map, MatchState opening) = MercenaryFixture.Start(fog, SeatKind.Human, SeatKind.Ai);
        HexCell hex = opening.Seats[0].Home.Hexes.First(cell => opening.Infrastructure.GetValueOrDefault(cell).UrbanCells > 0);
        MatchState state = opening with
        {
            Infrastructure = opening.Control.Where(pair => pair.Value == Owner.Of(One) && pair.Key != hex).Aggregate(opening.Infrastructure, (infrastructure, pair) => infrastructure.SetItem(pair.Key, default)),
        };
        MatchUnit mercenary = MercenaryFixture.Unit(state, Owner.Of(One), state.Seats[0].Code, UnitType.Infantry, hex, 80, true);
        return (map, state with { Units = state.Units.Add(mercenary) }, mercenary, hex);
    }

    /// <summary>Gives seat 1 a second city hex that is out of its sight.</summary>
    /// <remarks>
    /// <para>Purpose: The hidden unit case needs a hex that the seat holds but cannot see.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The state with the hex held, and the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (MatchState State, HexCell Far) WithFarCity(GameMap map, MatchState state)
    {
        HexCell far = MercenaryFixture.OpenHex(map, state);
        return (state with { Control = state.Control.SetItem(far, Owner.Of(One)), Infrastructure = state.Infrastructure.SetItem(far, new HexInfrastructure(3, 0, 0)) }, far);
    }

    /// <summary>A mercenary that is not at risk becomes Neutral with a defend order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the success case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Neutral, no longer a mercenary, a defend order on its hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADismissedMercenaryBecomesNeutralAndDefends()
    {
        (GameMap map, MatchState state, MatchUnit mercenary, _) = Start(false);
        (MatchState withCity, _) = WithFarCity(map, state);

        DismissResult result = Dismissal.Dismiss(map, withCity, One, mercenary.Id);

        Assert.Null(result.Refusal);
        MatchUnit fired = result.State.Units.Single(unit => unit.Id == mercenary.Id);
        Assert.Equal(Owner.Neutral, fired.Owner);
        Assert.False(fired.IsMercenary);
        StandingOrder order = result.State.StandingOrders[mercenary.Id];
        Assert.Equal(StandingOrderType.Defend, order.Type);
        Assert.Equal(mercenary.Cell, order.Target);
        Assert.Equal(withCity.TurnNumber, order.CreatedTurn);
    }

    /// <summary>The refusals use the reference's texts, and another seat's unit looks like a missing one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the refusal cases and the no-leak rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The texts, with one text for a missing and a foreign unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RefusalsUseTheReferencesTextsAndHideForeignUnits()
    {
        (GameMap map, MatchState state, MatchUnit mercenary, _) = Start(false);
        MatchUnit foreign = state.Units.First(unit => unit.Owner == Owner.Of(new SeatId(2)));
        MatchUnit own = state.Units.First(unit => unit.Owner == Owner.Of(One) && !unit.IsMercenary);

        Assert.Equal(Dismissal.NotPlanning, Dismissal.Dismiss(map, state with { Phase = MatchPhase.Resolving }, One, mercenary.Id).Refusal);
        Assert.Equal(Dismissal.NotActive, Dismissal.Dismiss(map, state.WithSeat(One, seat => seat with { Knockout = new AgentWars.Core.Outcomes.SeatKnockout(1, null, []) }), One, mercenary.Id).Refusal);
        Assert.Equal(Dismissal.Missing, Dismissal.Dismiss(map, state, One, foreign.Id).Refusal);
        Assert.Equal(Dismissal.Missing, Dismissal.Dismiss(map, state, One, new UnitId(state.Seats[0].Code, UnitType.Armor, 99)).Refusal);
        Assert.Equal(Dismissal.NotMercenary, Dismissal.Dismiss(map, state, One, own.Id).Refusal);
    }

    /// <summary>Firing the mercenary on the last city hex is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fire risk case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The knockout text, and no change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FiringOnTheLastCityHexIsRefused()
    {
        (GameMap map, MatchState state, MatchUnit mercenary, HexCell hex) = Start(false);

        Assert.True(FireRisk.WouldKnockOut(map, state, One, hex));
        DismissResult result = Dismissal.Dismiss(map, state, One, mercenary.Id);

        Assert.Equal(Dismissal.Knockout, result.Refusal);
        Assert.Same(state, result.State);
    }

    /// <summary>A Neutral unit that the seat cannot see changes no answer.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the rule that the check counts only Neutral units in the seat's perspective.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same answer with and without the hidden unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHiddenNeutralUnitChangesNoAnswer()
    {
        (GameMap map, MatchState state, MatchUnit mercenary, HexCell hex) = Start(true);
        (MatchState withCity, HexCell far) = WithFarCity(map, state);
        MatchUnit hidden = MercenaryFixture.Unit(withCity, Owner.Neutral, withCity.Seats[1].Code, UnitType.Infantry, far, 81);
        MatchState withHidden = withCity with { Units = withCity.Units.Add(hidden) };
        Assert.DoesNotContain(far, (IEnumerable<HexCell>)SeatPerspective.For(map, withHidden, One).Visible);

        Assert.Equal(FireRisk.WouldKnockOut(map, withCity, One, hex), FireRisk.WouldKnockOut(map, withHidden, One, hex));
        Assert.Null(Dismissal.Dismiss(map, withHidden, One, mercenary.Id).Refusal);
        Assert.Null(Dismissal.Dismiss(map, withCity, One, mercenary.Id).Refusal);
    }
}
