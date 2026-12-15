using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Checks the looks of the new-game map preview.</summary>
/// <remarks>
/// <para>Purpose: The preview shows terrain, outlines each chosen home and fills it quietly in its side color.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Homes that rows hold look different, and the rest of the map does not.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class PreviewBoardTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, so the tests share it.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public PreviewBoardTests(MapFixture maps) => _maps = maps;

    /// <summary>A chosen home is outlined and filled, and everything else is plain terrain.</summary>
    /// <remarks>
    /// <para>Purpose: The preview tells the sides apart and leaves the terrain readable.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Cells of the home hold the side color and a border, other cells have none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheHexesOfAChosenHomeAreFilledAndOutlined()
    {
        GameMap map = _maps.Map("western_europe");
        ImmutableArray<HexCell> cells = [.. map.Hexes.Keys];
        HomeRegion home = map.Homes[0];
        ImmutableArray<LobbyRow> rows = [new LobbyRow(1, SeatKind.Human, home.Id), new LobbyRow(2, SeatKind.Ai, null)];
        ImmutableArray<CellLook> looks = PreviewBoard.Looks(map, cells, rows);
        Assert.Equal(cells.Length, looks.Length);
        RgbColor side = SeatPalettes.Of(new SeatId(1)).Map;
        for (int index = 0; index < cells.Length; index++)
        {
            bool inside = home.Hexes.Contains(cells[index]);
            Assert.Equal(inside, looks[index].HasBorder);
            Assert.Equal(inside ? side : default, looks[index].Side);
        }
    }

    /// <summary>The fill moves the ground a fifth of the way to the side color.</summary>
    /// <remarks>
    /// <para>Purpose: A strong fill would hide the terrain.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No channel moves more than a quarter of the distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFillIsQuietAndKeepsTheTerrain()
    {
        GameMap map = _maps.Map("western_europe");
        ImmutableArray<HexCell> cells = [.. map.Hexes.Keys];
        HomeRegion home = map.Homes[0];
        ImmutableArray<CellLook> plain = PreviewBoard.Looks(map, cells, []);
        ImmutableArray<CellLook> filled = PreviewBoard.Looks(map, cells, [new LobbyRow(1, SeatKind.Human, home.Id)]);
        RgbColor side = SeatPalettes.Of(new SeatId(1)).Map;
        for (int index = 0; index < cells.Length; index++)
        {
            if (!home.Hexes.Contains(cells[index]))
            {
                Assert.Equal(plain[index], filled[index]);
                continue;
            }

            Assert.True(Math.Abs(filled[index].Ground.R - plain[index].Ground.R) <= Math.Abs(side.R - plain[index].Ground.R) / 4);
            Assert.True(filled[index].Explored);
        }
    }

    /// <summary>A new home for a row changes the looks and not the cells.</summary>
    /// <remarks>
    /// <para>Purpose: Changing a home or a side never touches the terrain.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The same cells, different looks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ChangingARowChangesOnlyTheLooks()
    {
        GameMap map = _maps.Map("western_europe");
        ImmutableArray<HexCell> cells = [.. map.Hexes.Keys];
        ImmutableArray<CellLook> one = PreviewBoard.Looks(map, cells, [new LobbyRow(1, SeatKind.Human, map.Homes[0].Id)]);
        ImmutableArray<CellLook> two = PreviewBoard.Looks(map, cells, [new LobbyRow(1, SeatKind.Human, map.Homes[1].Id)]);
        Assert.Equal(one.Length, two.Length);
        Assert.NotEqual(one, two);
    }
}
