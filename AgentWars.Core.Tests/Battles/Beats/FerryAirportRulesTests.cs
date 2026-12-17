using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Movement;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>The airport rules of a ferry flight in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's tests, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FerryAirportRulesTests
{
    /// <summary>A battle with one air sub-unit on an origin cell and a destination beside it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>airFerryBattle</c>.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A battle with airports and rubble as asked, and its cells, the origin, the destination and the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="originAirport">Whether the origin has an airport.</param>
    /// <param name="destinationAirport">Whether the destination has an airport.</param>
    /// <param name="originRubble">Whether the origin is rubble.</param>
    /// <param name="destinationRubble">Whether the destination is rubble.</param>
    private static Ferry Scene(bool originAirport, bool destinationAirport, bool originRubble = false, bool destinationRubble = false)
    {
        HexCell origin = BattleHexFixtures.Cell(22.02, 24);
        HexCell destination = BattleHexFixtures.FirstNeighbor(origin);
        Owner human = Owner.Of(new SeatId(1));
        SubUnit air = BattleWorld.Sub(human, UnitType.Air, 1, origin);
        Battle bare = BattleFixtures.Bare(air);
        Battle battle = bare with
        {
            Airports = [.. new[] { originAirport ? origin : (HexCell?)null, destinationAirport ? destination : (HexCell?)null }.OfType<HexCell>()],
            Rubble = [.. new[] { originRubble ? origin : (HexCell?)null, destinationRubble ? destination : (HexCell?)null }.OfType<HexCell>()],
        };
        return new Ferry(battle, [.. HexGrid.Disk(origin, 1)], origin, destination, air.Id, human);
    }

    /// <summary>A ferry battle with its facts.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the helper within the argument limit.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Battle">The battle.</param>
    /// <param name="Cells">The cells of the battle.</param>
    /// <param name="Origin">The origin cell.</param>
    /// <param name="Destination">The destination cell.</param>
    /// <param name="Unit">The air sub-unit.</param>
    /// <param name="Human">The side of the unit.</param>
    private sealed record Ferry(Battle Battle, ImmutableArray<HexCell> Cells, HexCell Origin, HexCell Destination, SubUnitId Unit, Owner Human);

    /// <summary>An airport is not intact when its flag is omitted, it is rubble or it is missing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirportHelpersAreFalseForOmittedRubbleOrMissingFlags()
    {
        Ferry scene = Scene(true, true, destinationRubble: true);

        Assert.True(FerryAirportRules.HasIntactAirport(scene.Battle, scene.Origin));
        Assert.False(FerryAirportRules.HasIntactAirport(scene.Battle, scene.Destination));
        Assert.Equal("Destination airport is not intact", FerryAirportRules.RejectionReason(scene.Battle, scene.Origin, scene.Destination, scene.Human));
    }

    /// <summary>A group ferry rejects a destination without an intact airport.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GroupFerryRejectsADestinationWithoutAnIntactAirport()
    {
        Ferry scene = Scene(true, false);
        BattleCheck result = FerryAirportRules.ValidateGroup(scene.Battle, scene.Cells, [scene.Unit], scene.Destination, scene.Human);

        Assert.False(result.IsValid);
        Assert.Contains("Destination airport is not intact", result.Reason, StringComparison.Ordinal);
    }

    /// <summary>A group ferry accepts an intact airport destination in the footprint.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GroupFerryAcceptsAnIntactAirportDestinationInTheFootprint()
    {
        Ferry scene = Scene(true, true);

        Assert.True(FerryAirportRules.ValidateGroup(scene.Battle, scene.Cells, [scene.Unit], scene.Destination, scene.Human).IsValid);
    }

    /// <summary>A group ferry rejects when the origin cell has no intact airport.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GroupFerryRejectsWhenTheOriginHasNoIntactAirport()
    {
        Ferry scene = Scene(false, true);
        BattleCheck result = FerryAirportRules.ValidateGroup(scene.Battle, scene.Cells, [scene.Unit], scene.Destination, scene.Human);

        Assert.False(result.IsValid);
        Assert.Contains("Origin airport is not intact", result.Reason, StringComparison.Ordinal);
    }

    /// <summary>The legal ferry destinations list the other intact airport cells in the footprint.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LegalFerryDestinationsListOtherIntactAirportCells()
    {
        Ferry scene = Scene(true, true);

        Assert.Equal([scene.Destination], FerryAirportRules.LegalDestinations(scene.Battle, scene.Cells, scene.Origin, scene.Human));
    }

    /// <summary>The legal ferry destinations are empty when the origin has no intact airport.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LegalFerryDestinationsAreEmptyWhenTheOriginHasNoIntactAirport()
    {
        Ferry scene = Scene(false, true);

        Assert.Empty(FerryAirportRules.LegalDestinations(scene.Battle, scene.Cells, scene.Origin, scene.Human));
    }

    /// <summary>The ferry outcome is destroy when the destination is illegal and the origin is rubble.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FerryOutcomeIsDestroyWhenTheDestinationIsIllegalAndTheOriginIsRubble()
    {
        Ferry scene = Scene(true, false, originRubble: true);

        Assert.Equal(FerryOutcome.Destroy, FerryAirportRules.ApplyOutcome(scene.Battle, scene.Cells, scene.Origin, scene.Destination, scene.Human));
    }

    /// <summary>The ferry outcome is move when the destination is intact even if the origin is now rubble.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FerryOutcomeIsMoveWhenTheDestinationIsIntactEvenIfTheOriginIsRubble()
    {
        Ferry scene = Scene(true, true, originRubble: true);

        Assert.Equal(FerryOutcome.Move, FerryAirportRules.ApplyOutcome(scene.Battle, scene.Cells, scene.Origin, scene.Destination, scene.Human));
    }

    /// <summary>The ferry outcome is stay when the destination has no airport and the origin is intact, and also when the destination is rubble.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FerryOutcomeIsStayWhenTheDestinationHasNoAirportAndTheOriginIsIntact()
    {
        Ferry noAirport = Scene(true, false);
        Ferry rubble = Scene(true, true, destinationRubble: true);

        Assert.Equal(FerryOutcome.Stay, FerryAirportRules.ApplyOutcome(noAirport.Battle, noAirport.Cells, noAirport.Origin, noAirport.Destination, noAirport.Human));
        Assert.Equal(FerryOutcome.Stay, FerryAirportRules.ApplyOutcome(rubble.Battle, rubble.Cells, rubble.Origin, rubble.Destination, rubble.Human));
    }

    /// <summary>A destination fortified by another side is refused before the airports are read.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning, so the port keeps the reference's answer.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFortifiedDestinationIsRefusedFirst()
    {
        Ferry scene = Scene(true, true);
        Battle fortified = scene.Battle with { FortificationOwners = scene.Battle.FortificationOwners.Add(scene.Destination, Owner.Of(new SeatId(2))) };

        Assert.Equal(FerryAirportRules.FortifiedCellBlocked, FerryAirportRules.RejectionReason(fortified, scene.Origin, scene.Destination, scene.Human));
        Assert.Empty(FerryAirportRules.LegalDestinations(fortified, scene.Cells, scene.Origin, scene.Human));
    }
}
