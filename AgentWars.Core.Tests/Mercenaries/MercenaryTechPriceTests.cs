using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Mercenaries;

/// <summary>Checks that an advanced mercenary costs twice as much when the tech bonus is on.</summary>
/// <remarks>
/// <para>Purpose: Guards which hex decides the tech of a raise, a rehire and the payroll.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: A raise follows the hex where it is hired, and a rehire and the upkeep follow the unit's birth hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MercenaryTechPriceTests
{
    /// <summary>The first seat.</summary>
    /// <remarks>
    /// <para>Purpose: The seat that hires.</para>
    /// <para>When to use: In every case below.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId One = new(1);

    /// <summary>Makes a map and a state with an advanced hex and a basic hex, and the tech bonus at a level.</summary>
    /// <remarks>
    /// <para>Purpose: The printed urban count of the advanced hex is raised to the map's minimum.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The map, the state, the advanced hex and a basic hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The tech bonus level.</param>
    private static (GameMap Map, MatchState State, HexCell Advanced, HexCell Basic) Start(BonusLevel level)
    {
        (GameMap map, MatchState opening) = MercenaryFixture.Start(false, SeatKind.Human, SeatKind.Ai);
        HexCell advanced = MercenaryFixture.OpenHex(map, opening);
        HexCell basic = map.Hexes.Values.First(hex => hex.Role == HexRole.MemberLand && hex.Cell != advanced).Cell;
        int urban = map.Profile.Rules.AdvancedMinUrbanCells;
        StrategicHex raised = map.Hexes[advanced] with { Infrastructure = new HexInfrastructure(urban, 0, 0) };
        GameMap changed = map with { Hexes = map.Hexes.SetItem(advanced, raised) };
        MatchState state = opening with
        {
            Settings = opening.Settings with { Bonuses = MatchBonuses.Off with { Tech = level } },
            Infrastructure = opening.Infrastructure.SetItem(advanced, new HexInfrastructure(urban, 0, 0)),
        };
        return (changed, MercenaryFixture.WithCredits(state, One, 1000), advanced, basic);
    }

    /// <summary>A raise in an advanced hex costs twice as much at low, and the same when the bonus is off.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the raise price.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Double upkeep and fee in the advanced hex only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARaiseFollowsTheTechOfItsOwnHex()
    {
        (GameMap map, MatchState state, HexCell advanced, _) = Start(BonusLevel.Low);
        RaiseOption doubled = Assert.Single(HireRules.Evaluate(map, state, One, advanced, null)!.RaiseOptions, option => option.Type == UnitType.Infantry);
        Assert.Equal(MercenaryPrices.Upkeep(PlainSettings.Off, UnitType.Infantry, true), doubled.Upkeep);
        Assert.Equal(MercenaryPrices.Fee(HireKind.Raise, doubled.Upkeep), doubled.Fee);
        (GameMap offMap, MatchState offState, HexCell offHex, _) = Start(BonusLevel.Off);
        RaiseOption plain = Assert.Single(HireRules.Evaluate(offMap, offState, One, offHex, null)!.RaiseOptions, option => option.Type == UnitType.Infantry);
        Assert.Equal(MercenaryPrices.Upkeep(PlainSettings.Off, UnitType.Infantry, false), plain.Upkeep);
    }

    /// <summary>A rehire follows the birth hex of the unit and not the hex it stands in.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the rehire price.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A basic hex with a unit born in the advanced hex gives the doubled fee.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARehireFollowsTheBirthHexOfTheUnit()
    {
        (GameMap map, MatchState state, HexCell advanced, HexCell basic) = Start(BonusLevel.High);
        MatchUnit born = MercenaryFixture.Unit(state, Owner.Neutral, state.Seats[0].Code, UnitType.Infantry, basic, 70);
        born = born with { Origin = born.Origin with { StrategicCell = advanced } };
        MatchState withUnit = state with { Units = state.Units.Add(born) };
        RehireCandidate candidate = Assert.Single(HireRules.Evaluate(map, withUnit, One, basic, null)!.Rehires);
        Assert.Equal(MercenaryPrices.Upkeep(PlainSettings.Off, UnitType.Infantry, true), candidate.Upkeep);
        Assert.Equal(MercenaryPrices.Fee(HireKind.Rehire, candidate.Upkeep), candidate.Fee);
    }

    /// <summary>The payroll charges the advanced upkeep of a unit born in an advanced hex.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the default price of <see cref="Payroll.Run"/>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The seat pays double for the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PayrollChargesTheAdvancedUpkeep()
    {
        (GameMap map, MatchState state, HexCell advanced, HexCell basic) = Start(BonusLevel.Low);
        MatchUnit born = MercenaryFixture.Unit(state, Owner.Of(One), state.Seats[0].Code, UnitType.Infantry, basic, 70, true);
        born = born with { Origin = born.Origin with { StrategicCell = advanced } };
        MatchState withUnit = state with { Units = state.Units.Add(born) };
        (MatchState paid, _) = Payroll.Run(map, withUnit, new SeededRandomSources());
        Assert.Equal(1000 - MercenaryPrices.Upkeep(PlainSettings.Off, UnitType.Infantry, true), paid.Seats[0].Credits);
    }
}
