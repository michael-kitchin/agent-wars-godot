using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Views;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Build;

/// <summary>Checks which hexes have a build marker.</summary>
/// <remarks>
/// <para>Purpose: The reference shows a marker on each explored hex that the seat controls and that has production, once the map is zoomed in.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Markers show for the seat s own hexes only, never for an observer, and never while hidden.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BuildMarkersTests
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
    public BuildMarkersTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes the context and the board of seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: Every test needs them.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The context and the board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fog">Whether fog of war is on.</param>
    private (HexTooltipContext Context, MapBoard Board) Start(bool fog)
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, fog, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchView view = OpeningMatch.ViewOf(map, state, 1);
        MatchState planned = PlanningState.From(map, view);
        return (new HexTooltipContext(map, planned, new SeatId(1), HexCodes.For(map)), MapBoard.Create(map, view, new SeatId(1)));
    }

    /// <summary>The markers appear one zoom level closer than the opening view.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows them two half-steps past its default zoom, which is a factor of two.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: True at half the opening distance and closer, false at the opening distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MarkersShowOnlyFromHalfTheOpeningDistance()
    {
        Assert.False(BuildMarkers.ZoomShown(100.0, 100.0));
        Assert.False(BuildMarkers.ZoomShown(51.0, 100.0));
        Assert.True(BuildMarkers.ZoomShown(50.0, 100.0));
        Assert.True(BuildMarkers.ZoomShown(20.0, 100.0));
    }

    /// <summary>Markers sit on the seat s own hexes that produce.</summary>
    /// <remarks>
    /// <para>Purpose: Another side s hex has no marker.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each marker is controlled by seat 1, explored and urban, and has the build tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryMarkerIsAnOwnExploredHexWithProduction()
    {
        (HexTooltipContext context, MapBoard board) = Start(false);
        ImmutableArray<BuildMarker> markers = BuildMarkers.Of(context, board, new HashSet<HexCell>(), false, new HashSet<HexCell>());
        Assert.NotEmpty(markers);
        Assert.All(markers, marker =>
        {
         Assert.Equal(Owner.Of(new SeatId(1)), context.State.Control[marker.Cell]);
         Assert.True(context.State.Infrastructure[marker.Cell].UrbanCells > 0);
         Assert.Equal("Build Units", marker.Tip);
         Assert.StartsWith(BuildPopupTexts.ProductionSign, marker.Text, StringComparison.Ordinal);
        });
    }

    /// <summary>Markers hide while dice chips show or the zoom is too far.</summary>
    /// <remarks>
    /// <para>Purpose: The reference hides the layer in those cases.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HiddenMarkersAreNone()
    {
        (HexTooltipContext context, MapBoard board) = Start(false);
        Assert.Empty(BuildMarkers.Of(context, board, new HashSet<HexCell>(), true, new HashSet<HexCell>()));
    }

    /// <summary>An observer or a knocked-out seat has no markers.</summary>
    /// <remarks>
    /// <para>Purpose: Only a seat that can still play builds.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An empty list for both.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ObserversAndKnockedOutSeatsHaveNoMarkers()
    {
        (HexTooltipContext context, MapBoard board) = Start(false);
        Assert.Empty(BuildMarkers.Of(context with { Viewer = null }, board, new HashSet<HexCell>(), false, new HashSet<HexCell>()));
        MatchState out1 = context.State with { Seats = [.. context.State.Seats.Select(seat => seat.Id == new SeatId(1) ? seat with { Knockout = new AgentWars.Core.Outcomes.SeatKnockout(1, null, []) } : seat)] };
        Assert.Empty(BuildMarkers.Of(context with { State = out1 }, board, new HashSet<HexCell>(), false, new HashSet<HexCell>()));
    }

    /// <summary>A hex in the build selection reads as selected.</summary>
    /// <remarks>
    /// <para>Purpose: The reference gives the open popup s hex a brighter button.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only the chosen hex is selected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSelectedHexIsMarkedSelected()
    {
        (HexTooltipContext context, MapBoard board) = Start(false);
        HexCell chosen = BuildMarkers.Of(context, board, new HashSet<HexCell>(), false, new HashSet<HexCell>())[0].Cell;
        ImmutableArray<BuildMarker> markers = BuildMarkers.Of(context, board, new HashSet<HexCell> { chosen }, false, new HashSet<HexCell>());
        Assert.Equal(chosen, Assert.Single(markers, marker => marker.Selected).Cell);
    }

    /// <summary>Under fog a hex the seat has not explored has no marker.</summary>
    /// <remarks>
    /// <para>Purpose: The reference marks explored hexes only.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every marker is explored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnexploredHexesHaveNoMarker()
    {
        (HexTooltipContext context, MapBoard board) = Start(true);
        Assert.All(BuildMarkers.Of(context, board, new HashSet<HexCell>(), false, new HashSet<HexCell>()), marker => Assert.True(context.IsExplored(marker.Cell)));
        Assert.All(context.State.Control.Where(pair => pair.Value == Owner.Of(new SeatId(1)) && !context.IsExplored(pair.Key)), pair => Assert.False(BuildMarkers.IsBuildHex(context, pair.Key)));
    }
}
