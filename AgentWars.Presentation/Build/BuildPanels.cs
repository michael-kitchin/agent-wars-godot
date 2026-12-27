using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Build;

/// <summary>Decides which hexes have a build panel and what it shows.</summary>
/// <remarks>
/// <para>Purpose: A hex can have a build marker, which only a live match gives, and a production label, which every mode gives: playing, watching, a turn-history playback and a recording. A panel is made for either, so no mode loses what it showed.</para>
/// <para>When to use: When the labels or the markers change.</para>
/// <para>Expected outcome: One panel for each hex with a marker or a label. Panels show at every zoom and while dice chips show, which only stop their presses. A tactical battle has neither labels of its own nor markers, so it has no panels: its map is a different scene, and the battle's chrome hides the world's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BuildPanels
{
    /// <summary>How much lighter the face of a selected offered panel is.</summary>
    public const float SelectedLighten = 0.2f;

    /// <summary>How far the face of a hire-only panel is mixed from the side color toward white.</summary>
    public const float HireLighten = 0.5f;

    /// <summary>The color of the production sign on the panels of a hex that produces.</summary>
    private static readonly RgbColor ProductionIcon = new(0xFF, 0xFF, 0xFF);

    /// <summary>Lists the panels.</summary>
    /// <remarks>
    /// <para>Purpose: A marker wins over the label of the same hex, because it carries the press, the tip and the selection.</para>
    /// <para>When to use: When what a panel layer shows may have changed.</para>
    /// <para>Expected outcome: The panels in cell order, one for each hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="overlays">The overlays of the view on screen, whose labels make panels.</param>
    /// <param name="markers">Every build and hire marker, at every zoom. Empty for a watcher and a recording.</param>
    public static ImmutableArray<BuildPanel> Of(IEnumerable<HexOverlay> overlays, IEnumerable<BuildMarker> markers)
    {
        ArgumentNullException.ThrowIfNull(overlays);
        ArgumentNullException.ThrowIfNull(markers);
        var panels = new SortedDictionary<HexCell, BuildPanel>();
        foreach (HexOverlay overlay in overlays)
        {
            if (overlay.Label is { } label)
            {
                panels[overlay.Cell] = new BuildPanel(overlay.Cell, Number(label.Text), false, false, false, null);
            }
        }

        foreach (BuildMarker marker in markers)
        {
            panels[marker.Cell] = new BuildPanel(marker.Cell, Number(marker.Text), true, marker.Selected, marker.IsHire, marker.Tip);
        }

        return [.. panels.Values];
    }

    /// <summary>Gives the color of a panel's production icon.</summary>
    /// <remarks>
    /// <para>Purpose: The sign is white, as on the labels and markers, except on a hex that only hires, whose face is a pale side color on which the near-black ink reads for any side.</para>
    /// <para>When to use: When a panel is drawn.</para>
    /// <para>Expected outcome: The near-black panel ink for a hire panel, white for any other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="panel">The panel.</param>
    public static RgbColor IconColor(BuildPanel panel)
    {
        ArgumentNullException.ThrowIfNull(panel);
        return panel.IsHire ? PieceColors.OffFill : ProductionIcon;
    }

    /// <summary>Gives the color of a panel's figure.</summary>
    /// <remarks>
    /// <para>Purpose: Cream would almost vanish on the pale face of a hire panel.</para>
    /// <para>When to use: When a panel is drawn.</para>
    /// <para>Expected outcome: The near-black panel ink for a hire panel, cream for any other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="panel">The panel.</param>
    public static RgbColor TextColor(BuildPanel panel)
    {
        ArgumentNullException.ThrowIfNull(panel);
        return panel.IsHire ? PieceColors.OffFill : PieceColors.Cream;
    }

    /// <summary>Takes the hammer sign off a text, or keeps a text without one.</summary>
    private static string Number(string text) => ProductionLabels.AfterSign(text) ?? text;
}
