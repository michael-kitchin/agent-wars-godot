using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Mercenaries;

/// <summary>Tests prices, the payroll and the seat text.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's mercenary rules and payroll tests that need no ships or cargo.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PayrollTests
{
    /// <summary>Upkeep is a quarter of the global price, rounded up.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the upkeep case, and shows that the tech bonus doubles it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each type's upkeep.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UpkeepIsAQuarterOfTheGlobalPriceRoundedUp()
    {
        foreach (UnitType type in new[] { UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air })
        {
            int cost = BuildRules.UnitCost(MapCatalog.Global.Rules, PlainSettings.Off, type);
            Assert.Equal((int)Math.Ceiling(cost / 4.0), MercenaryPrices.Upkeep(PlainSettings.Off, type, false));
            Assert.Equal((int)Math.Ceiling(cost * 2 / 4.0), MercenaryPrices.Upkeep(PlainSettings.Off, type, true));
        }

        Assert.False(MercenaryPrices.IsHireable(UnitType.Missile));
    }

    /// <summary>A rehire costs two upkeeps and a raise one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fee case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Fees of 3 and 6 for an upkeep of 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARehireCostsTwoUpkeepsAndARaiseOne()
    {
        Assert.Equal(3, MercenaryPrices.Fee(HireKind.Raise, 3));
        Assert.Equal(6, MercenaryPrices.Fee(HireKind.Rehire, 3));
    }

    /// <summary>Raise capacity is twice the urban cells and zero on the neutral border.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the capacity case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 8, 0 and 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RaiseCapacityIsTwiceTheUrbanCells()
    {
        Assert.Equal(8, MercenaryPrices.RaiseCapacity(PlainSettings.Off, 4, false));
        Assert.Equal(0, MercenaryPrices.RaiseCapacity(PlainSettings.Off, 4, true));
        Assert.Equal(0, MercenaryPrices.RaiseCapacity(PlainSettings.Off, -2, false));
    }

    /// <summary>Enough credits desert nobody.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of a seat that can pay.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No deserters and the rest of the credits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EnoughCreditsDesertNobody()
    {
        PayrollResult result = Payroll.Settle([Walker(1, 3), Walker(2, 3)], 6, 1, new SeededRandomSources());

        Assert.Empty(result.Deserters);
        Assert.Equal(0, result.CreditsAfter);
    }

    /// <summary>Only the expensive walker deserts when the cheap ones still fit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that draws a group and gives back the ones that fit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The 25 credit walker deserts for twelve seeds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheWalkerThatCostsTwentyFiveDeserts()
    {
        for (uint seed = 1; seed <= 12; seed++)
        {
            PayrollResult result = Payroll.Settle([Walker(25, 25), Walker(3, 3), Walker(4, 3)], 10, seed, new SeededRandomSources());

            Assert.Equal([Walker(25, 25).Id], result.Deserters);
        }
    }

    /// <summary>The same seed deserts the same units, and a different order of input does not matter.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the determinism case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal results.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSameSeedDesertsTheSameUnits()
    {
        PayrollUnit[] units = [Walker(1, 5), Walker(2, 9), Walker(3, 4), Walker(4, 7)];
        PayrollResult first = Payroll.Settle(units, 8, 11, new SeededRandomSources());
        PayrollResult second = Payroll.Settle([.. units.Reverse()], 8, 11, new SeededRandomSources());

        Assert.Equal(first.Deserters, second.Deserters);
        Assert.Equal(first.CreditsAfter, second.CreditsAfter);
        int[] items = [1, 2, 3, 4, 5];
        Assert.Equal(Payroll.Shuffle(items, 11, new SeededRandomSources()), Payroll.Shuffle(items, 11, new SeededRandomSources()));
    }

    /// <summary>The reference names the first human, then the AI seats, and then more humans.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the seat text of the desertion seed.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: human, opponent, opponent2, human2, opponent3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SeatTextFollowsTheReferenceNames()
    {
        (_, Core.State.MatchState state) = Support.MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);

        Assert.Equal(["human", "opponent", "opponent2"], state.Seats.Select(seat => ReferenceSeatText.Of(state.Seats, seat.Id)));
        Assert.Equal("human2", ReferenceSeatText.Of([.. state.Seats.Select(seat => seat with { Kind = SeatKind.Human })], new SeatId(2)));
    }

    /// <summary>Makes a walker with an upkeep.</summary>
    /// <remarks>
    /// <para>Purpose: A fixture of one mercenary.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A payroll unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static PayrollUnit Walker(int number, int upkeep) => new(new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Infantry, number), upkeep);
}
