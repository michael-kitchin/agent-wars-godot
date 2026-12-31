using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>The Service section of the unit tip, in the spec's words.</summary>
[Collection(LoadedMapsGroup.Name)]
public sealed class ServiceSectionTests(MapFixture maps)
{
    private const char Joint = '\u00A0';

    /// <summary>The facts of a unit born in a hex with a city name.</summary>
    private ServiceFacts Facts(UnitType type, ServiceRecord record, string mapId = "western_europe", int turns = 0, bool stepLosses = true, bool mercenary = false)
    {
        GameMap map = maps.Map(mapId);
        MatchState state = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai);
        return new ServiceFacts
        {
            Map = map,
            Settings = state.Settings with { StepLosses = stepLosses, Bonuses = MatchBonuses.Default with { Weather = BonusLevel.High } },
            Type = type,
            Record = record,
            Owner = Owner.Of(new SeatId(1)),
            TurnsServed = turns,
            BirthCell = Cities(map)[0],
            IsMercenary = mercenary,
        };
    }

    /// <summary>Some strategic hexes of a map that have a city name.</summary>
    private static HexCell[] Cities(GameMap map) => [.. map.Hexes.Keys.Order().Where(cell => CityHexNames.NameOf(map, cell) is not null).Take(5)];

    /// <summary>The section as plain lines.</summary>
    private static string[] Lines(ServiceFacts facts) => [.. ServiceSection.Lines(facts).Select(line => string.Concat(line.Select(run => run.Text)))];

    /// <summary>The words of a part, held together.</summary>
    private static string Held(string text) => text.Replace(' ', Joint);

    /// <summary>A new unit shows its rank only, and a missile nothing.</summary>
    [Fact]
    public void ANewUnitShowsItsRankOnlyAndAMissileNothing()
    {
        Assert.Equal(["Service:", "Rank: Green"], Lines(Facts(UnitType.Infantry, ServiceRecord.Empty)));
        Assert.Empty(Lines(Facts(UnitType.Missile, new ServiceRecord { Kills = 3 })));
    }

    /// <summary>The rank row names the rank and the time served in the map's turns.</summary>
    [Theory]
    [InlineData("global", 0, 1, "Rank: Green · 1\u00A0month")]
    [InlineData("western_europe", 1, 1, "Rank: Green · 1\u00A0week")]
    [InlineData("western_europe", 2, 3, "Rank: Seasoned · 3\u00A0weeks")]
    [InlineData("global", 5, 8, "Rank: Veteran · 8\u00A0months")]
    [InlineData("global", 10, 0, "Rank: Old\u00A0Guard")]
    public void TheRankRowNamesRankAndTime(string mapId, int fights, int turns, string expected) =>
        Assert.Equal(expected, Lines(Facts(UnitType.Infantry, new ServiceRecord { FightsUnderFire = fights }, mapId, turns))[1]);

    /// <summary>A count of one is singular and no row shows a zero.</summary>
    [Fact]
    public void CountsAreSingularAndZerosAreLeftOut()
    {
        Assert.Equal("Record: 1\u00A0kill", Lines(Facts(UnitType.Armor, new ServiceRecord { Kills = 1 }))[2]);
        Assert.Equal("Record: 2\u00A0fights, 1\u00A0hit\u00A0taken", Lines(Facts(UnitType.Armor, new ServiceRecord { Fights = 2, HitsTaken = 1 }))[2]);
        Assert.Equal("Sealift: 1\u00A0unit\u00A0landed", Lines(Facts(UnitType.Naval, new ServiceRecord { UnitsLanded = 1 }))[2]);
        Assert.Equal("Drops: 2", Lines(Facts(UnitType.Infantry, new ServiceRecord { Drops = 2 }))[2]);
        Assert.Equal("Sorties: 4", Lines(Facts(UnitType.Air, new ServiceRecord { Sorties = 4 }))[2]);
        Assert.Equal("Sorties: 4, 1\u00A0city\u00A0cell\u00A0destroyed", Lines(Facts(UnitType.Air, new ServiceRecord { Sorties = 4, CityCellsDestroyed = 1 }))[2]);
        Assert.Equal(2, Lines(Facts(UnitType.Naval, new ServiceRecord { Farthest = 3, Drops = 1, Sorties = 1 })).Length);
    }

    /// <summary>Farthest names the birth place, and honors name the newest three and count the rest.</summary>
    [Fact]
    public void FarthestAndHonorsNamePlaces()
    {
        GameMap map = maps.Map("western_europe");
        HexCell[] cities = Cities(map);
        string Named(int index) => Held(CityHexNames.NameOf(map, cities[index])!);

        string[] lines = Lines(Facts(UnitType.Infantry, new ServiceRecord { Farthest = 1, Honors = [.. cities] }));

        Assert.Equal($"Farthest: {Held("1 hex from ")}{Named(0)}", lines[2]);
        Assert.Equal($"Honors: {Named(0)}, {Named(1)}, {Named(2)}{Joint}+2", lines[3]);
    }

    /// <summary>A raised mercenary that served two sides says so, and one hired back by its first side does not.</summary>
    [Fact]
    public void HiredSaysHowAndHowManySides()
    {
        ServiceFacts two = Facts(UnitType.Infantry, new ServiceRecord { Hire = HireOrigin.Raised, FormerSeats = [new SeatId(2)] }, mercenary: true);
        string place = CityHexNames.NameOf(two.Map, two.BirthCell)!;

        Assert.Equal($"Hired: {Held("Raised at " + place)}, {Held("served 2 sides")}", Lines(two)[2]);
        Assert.Equal($"Hired: {Held("Hired from Neutral")}", Lines(Facts(UnitType.Infantry, new ServiceRecord { Hire = HireOrigin.HiredFromNeutral, FormerSeats = [new SeatId(1)] }))[2]);
        Assert.Equal("Hired: Mercenary", Lines(Facts(UnitType.Infantry, ServiceRecord.Empty, mercenary: true))[2]);
    }

    /// <summary>Rank gives its benefit rows only with step losses on, and no weather row to aircraft.</summary>
    [Fact]
    public void BenefitsShowOnlyWhereTheyHold()
    {
        var old = new ServiceRecord { FightsUnderFire = 10, HitsTaken = 2 };
        var veteran = new ServiceRecord { FightsUnderFire = 5 };

        Assert.Equal($"Benefit: {Held("No weather losses")}, half-price{Joint}repair", Lines(Facts(UnitType.Infantry, old))[2]);
        Assert.Equal($"Benefit: Half-price{Joint}repair", Lines(Facts(UnitType.Air, old))[2]);
        Assert.Equal(2, Lines(Facts(UnitType.Naval, veteran)).Length);
        Assert.Equal(["Service:", $"Rank: {Held("Old Guard")}"], Lines(Facts(UnitType.Infantry, old, stepLosses: false)));
    }

    /// <summary>The unit tip ends with the section for an own unit, and an enemy unit has none until its record may be read.</summary>
    [Fact]
    public void TheTipShowsTheSectionOnlyWithARecord()
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai);
        MatchView view = OpeningMatch.ViewOf(map, state, 1);
        UnitId mine = view.Own.Units.First(unit => unit.Id.Type == UnitType.Infantry).Id;
        UnitId enemy = view.OtherUnits.First(unit => unit.Owner != Owner.Neutral && unit.Id.Type == UnitType.Infantry).Id;
        ImmutableArray<UnitBirth> during = UnitBirths.Of(map, state, view, new Dictionary<UnitId, MatchUnit>(), new SeatId(1));
        ImmutableArray<UnitBirth> ended = UnitBirths.Of(map, state, view, new Dictionary<UnitId, MatchUnit>(), new SeatId(1), true);
        string Text(ImmutableArray<UnitBirth> births, UnitId unit) => new UnitBonusTips(map, view, births).For(unit)!.PlainText();

        Assert.Contains("Service:", Text(during, mine), StringComparison.Ordinal);
        Assert.DoesNotContain("Service:", Text(during, enemy), StringComparison.Ordinal);
        Assert.Contains("Service:", Text(ended, enemy), StringComparison.Ordinal);
    }
}
