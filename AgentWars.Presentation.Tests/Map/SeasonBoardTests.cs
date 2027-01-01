using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the place in the year that a board carries.</summary>
/// <remarks>
/// <para>Purpose: The light must follow the date that the top bar shows, on a map of months and on one of weeks.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class SeasonBoardTests
{
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The fixture.</param>
    public SeasonBoardTests(MapFixture maps) => _maps = maps;

    /// <summary>A board's share of the year is that of its view's date, from the match's start month.</summary>
    [Theory]
    [InlineData("global", 3, 6, null)]
    [InlineData("western_europe", 3, 4, 15)]
    public void ABoardCarriesItsDate(string mapId, int turn, int month, int? day)
    {
        GameMap map = _maps.Map(mapId);
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        view = view with { TurnNumber = turn, Settings = view.Settings with { Bonuses = view.Settings.Bonuses with { StartMonth = 5 } } };

        MapBoard board = MapBoard.Create(map, view, new SeatId(1));

        Assert.Equal(SeasonLight.YearShare(new GameDate(1, month, day)), board.YearShare, 12);
    }
}
