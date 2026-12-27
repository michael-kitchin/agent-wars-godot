using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Battles.Entry;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests which hexes carry a battle marker.</summary>
/// <remarks>
/// <para>Purpose: One test for each condition. The cases are those of the host's <c>PlanningBattleTests</c> for <c>PlanningEntry</c>: off, not human, already fought, unknown hex, not contested, and another human unless every battle is allowed. The host project does not reference this one, so the cases are repeated here by name.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleMarkersTests
{
    private static readonly HexCell Here = HexCell.TryParse("831f9dfffffffff")!.Value;

    private static readonly SeatId Me = new(1);

    private static readonly SeatId Other = new(2);

    private sealed class FakeBoard(ImmutableArray<UnitPile> piles, bool observing) : IUnitBoard
    {
        public SeatId? Viewer => Me;

        public bool IsObserving => observing;

        public ImmutableArray<UnitPile> Piles => piles;

        public ImmutableArray<LastSeenGroup> LastSeen => [];

        public UnitPile? PileAt(HexCell cell) => piles.FirstOrDefault(pile => pile.Cell == cell);

        public bool IsMirrored(Owner owner) => false;
    }

    private static BoardUnit Unit(Owner owner, int number) => new(new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Infantry, number), owner, Here, 0);

    private static BattleMarkerFacts Facts(Owner[] owners, bool observing = false) => new()
    {
        Player = Me,
        Planning = true,
        Allowed = HumanBattles.HumanAgainstAi,
        Board = new FakeBoard([new UnitPile(Here, [.. owners.Select((owner, index) => Unit(owner, index + 1))])], observing),
        IsKnown = _ => true,
        IsHuman = owner => owner == Owner.Of(Other),
    };

    private static readonly Owner[] AgainstNeutral = [Owner.Of(Me), Owner.Neutral];

    /// <summary>A contested hex with the player and a side that is not human has a marker.</summary>
    [Fact]
    public void AContestedHexHasAMarker()
    {
        Assert.Equal([Here], BattleMarkers.Of(Facts(AgainstNeutral)));
    }

    /// <summary>No marker when battles with humans are off.</summary>
    [Fact]
    public void BattlesOffGiveNoMarker() => Assert.Empty(BattleMarkers.Of(Facts(AgainstNeutral) with { Allowed = HumanBattles.Off }));

    /// <summary>No marker outside planning, after a battle this turn, or while the world is blocked.</summary>
    [Fact]
    public void NoMarkerOutsidePlanningAfterABattleOrWhileBlocked()
    {
        Assert.Empty(BattleMarkers.Of(Facts(AgainstNeutral) with { Planning = false }));
        Assert.Empty(BattleMarkers.Of(Facts(AgainstNeutral) with { Fought = true }));
        Assert.Empty(BattleMarkers.Of(Facts(AgainstNeutral) with { Blocked = true }));
    }

    /// <summary>No marker for an observer or a hex that is not known.</summary>
    [Fact]
    public void NoMarkerForAnObserverOrAnUnknownHex()
    {
        Assert.Empty(BattleMarkers.Of(Facts(AgainstNeutral) with { Player = null }));
        Assert.Empty(BattleMarkers.Of(Facts(AgainstNeutral, observing: true)));
        Assert.Empty(BattleMarkers.Of(Facts(AgainstNeutral) with { IsKnown = _ => false }));
    }

    /// <summary>No marker unless exactly two owners are there and the player is one of them.</summary>
    [Fact]
    public void NoMarkerUnlessExactlyTwoOwnersWithThePlayer()
    {
        Assert.Empty(BattleMarkers.Of(Facts([Owner.Of(Me)])));
        Assert.Empty(BattleMarkers.Of(Facts([Owner.Of(Me), Owner.Of(Other), Owner.Neutral])));
        Assert.Empty(BattleMarkers.Of(Facts([Owner.Of(Other), Owner.Neutral])));
    }

    /// <summary>Another human side gives a marker only when the match allows every battle.</summary>
    [Fact]
    public void AnotherHumanGivesAMarkerOnlyWhenEveryBattleIsAllowed()
    {
        Owner[] twoHumans = [Owner.Of(Me), Owner.Of(Other)];

        Assert.Empty(BattleMarkers.Of(Facts(twoHumans)));
        Assert.Equal([Here], BattleMarkers.Of(Facts(twoHumans) with { Allowed = HumanBattles.Every }));
    }

    /// <summary>The battle markers appear one zoom level closer than the opening view.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows them two half-steps past its default zoom, which is a factor of two.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: True at half the opening distance and closer, false at the opening distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BattleMarkersShowOnlyFromHalfTheOpeningDistance()
    {
        Assert.False(BattleMarkers.ZoomShown(100.0, 100.0));
        Assert.False(BattleMarkers.ZoomShown(51.0, 100.0));
        Assert.True(BattleMarkers.ZoomShown(50.0, 100.0));
        Assert.True(BattleMarkers.ZoomShown(20.0, 100.0));
    }
}
