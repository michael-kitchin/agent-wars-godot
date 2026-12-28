using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Tests.Build;

/// <summary>Checks which hexes have a build panel and what it shows.</summary>
/// <remarks>
/// <para>Purpose: One panel replaces the marker and the label of a hex, in every mode.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: As each test says.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BuildPanelsTests
{
    /// <summary>A held hex that builds.</summary>
    private static readonly HexCell Held = HexCell.Parse("831f98fffffffff");

    /// <summary>Another side's hex.</summary>
    private static readonly HexCell Other = HexCell.Parse("831f99fffffffff");

    /// <summary>A hex that only hires.</summary>
    private static readonly HexCell HireOnly = HexCell.Parse("831f9dfffffffff");

    /// <summary>Makes a hex's overlay with a label.</summary>
    private static HexOverlay Label(HexCell cell, string number) =>
        new(cell, [], null, new ProductionLabel(ProductionLabels.Sign + number, false, false), false);

    /// <summary>Makes a marker.</summary>
    private static BuildMarker Marker(HexCell cell, string number, bool selected = false, bool hire = false) =>
        new(cell, ProductionLabels.Sign + number, "tip", selected, hire);

    /// <summary>A marker and a label of one hex make one offered panel.</summary>
    /// <remarks>
    /// <para>Purpose: No hex has two panels, and another side's hex shows a black one.</para>
    /// <para>When to use: Run after a change to the panels.</para>
    /// <para>Expected outcome: One panel for each hex, offered only with a marker, and the text without the hammer sign.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarkerWinsOverTheLabelOfItsHex()
    {
        ImmutableArray<BuildPanel> panels = BuildPanels.Of([Label(Held, "14"), Label(Other, "3 / ?t")], [Marker(Held, "14 / 2t", selected: true)]);
        Assert.Equal(
            [new BuildPanel(Held, "14 / 2t", true, true, false, "tip"), new BuildPanel(Other, "3 / ?t", false, false, false, null)],
            panels);
    }

    /// <summary>A hex that only hires has an offered hire panel.</summary>
    /// <remarks>
    /// <para>Purpose: A hire marker needs no label.</para>
    /// <para>When to use: Run after a change to the panels.</para>
    /// <para>Expected outcome: An offered hire panel with the same white-modulated icon as a build panel and a near-black figure on a half-lightened face, and a cream figure for the others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHireOnlyHexHasAHirePanel()
    {
        BuildPanel hire = Assert.Single(BuildPanels.Of([], [Marker(HireOnly, "9", hire: true)]));
        Assert.True(hire.Offered);
        Assert.True(hire.IsHire);
        Assert.Equal(new RgbColor(0xFF, 0xFF, 0xFF), BuildPanels.IconColor(hire));
        Assert.Equal(PieceColors.OffFill, BuildPanels.TextColor(hire));
        Assert.Equal(new RgbColor(0xFF, 0xFF, 0xFF), BuildPanels.IconColor(hire with { IsHire = false }));
        Assert.Equal(PieceColors.Cream, BuildPanels.TextColor(hire with { IsHire = false }));
        Assert.Equal(0.5f, BuildPanels.HireLighten);
    }

    /// <summary>With no markers, as for a watcher or a recording, every label makes a black panel.</summary>
    /// <remarks>
    /// <para>Purpose: No mode loses its production figures.</para>
    /// <para>When to use: Run after a change to the panels.</para>
    /// <para>Expected outcome: One panel that offers nothing for each label, and none for an overlay without one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LabelsAloneMakePanelsThatOfferNothing()
    {
        var bare = new HexOverlay(HireOnly, [], "AB", null, false);
        ImmutableArray<BuildPanel> panels = BuildPanels.Of([Label(Held, "14"), Label(Other, "3"), bare], []);
        Assert.Equal([Held, Other], panels.Select(panel => panel.Cell));
        Assert.All(panels, panel => Assert.False(panel.Offered));
    }
}
