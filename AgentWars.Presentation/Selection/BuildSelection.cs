using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Selection;

/// <summary>The build hexes that are selected and the popup that shows them.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>processBuildEntryClick</c>. A plain click selects one hex and opens its popup, and a second plain click on it closes the popup. Shift toggles a hex in the selection, but only while every selected hex and the clicked one are build hexes. One hex left returns to the single popup, two or more use the multi-hex popup, and none closes.</para>
/// <para>When to use: The client keeps one for the match and feeds it every marker click and every close.</para>
/// <para>Expected outcome: Each click gives a <see cref="BuildStep"/> and updates <see cref="Hexes"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BuildSelection
{
    /// <summary>The selected hexes in the order they were chosen.</summary>
    public ImmutableArray<HexCell> Hexes { get; private set; } = [];

    /// <summary>The hex that the open single-hex popup shows, or null.</summary>
    public HexCell? PopupHex { get; private set; }

    /// <summary>Applies a click on a marker.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the step from the click, the selection and the popup.</para>
    /// <para>When to use: When a marker is pressed.</para>
    /// <para>Expected outcome: The step to carry out. A step to show a popup sets <see cref="PopupHex"/> to the hex it shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex of the marker.</param>
    /// <param name="shift">Whether Shift was held.</param>
    /// <param name="popupOpen">Whether a build popup is open.</param>
    /// <param name="isBuildHex">Whether a hex is a build hex.</param>
    public BuildStep Click(HexCell cell, bool shift, bool popupOpen, Func<HexCell, bool> isBuildHex)
    {
        ArgumentNullException.ThrowIfNull(isBuildHex);
        bool multi = shift && isBuildHex(cell) && Hexes.All(isBuildHex);
        if (!multi)
        {
            if (Hexes.Length == 1 && Hexes[0] == cell && popupOpen && PopupHex == cell)
            {
                Clear();
                return new BuildStep(BuildStepKind.Close, null, [], null, null);
            }

            Hexes = [cell];
            PopupHex = cell;
            return new BuildStep(BuildStepKind.OneHex, cell, Hexes, null, null);
        }

        if (Hexes.Contains(cell))
        {
            Hexes = [.. Hexes.Where(selected => selected != cell)];
            if (Hexes.IsEmpty)
            {
                Clear();
                return new BuildStep(BuildStepKind.Close, null, [], null, null);
            }

            HexCell anchor = Hexes[^1];
            PopupHex = anchor;
            return new BuildStep(Hexes.Length == 1 ? BuildStepKind.OneHex : BuildStepKind.ManyHexes, anchor, Hexes, null, null);
        }

        int prior = Hexes.Length;
        HexCell? seed = prior == 1 ? Hexes[0] : null;
        Hexes = [.. Hexes, cell];
        PopupHex = cell;
        if (prior == 0)
        {
            return new BuildStep(BuildStepKind.OneHex, cell, Hexes, null, null);
        }

        return new BuildStep(BuildStepKind.ManyHexes, cell, Hexes, seed, prior == 1 ? null : cell);
    }

    /// <summary>Selects the given hexes at once.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a list, such as the Build tab, open the popup for one hex or the multi-hex popup for several without clicking markers.</para>
    /// <para>When to use: When something other than a marker click picks the hexes.</para>
    /// <para>Expected outcome: None closes, one opens the single popup, and two or more open the multi-hex popup anchored and seeded on the first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hexes">The hexes, in the order to keep. Repeats are dropped.</param>
    public BuildStep Choose(ImmutableArray<HexCell> hexes)
    {
        ImmutableArray<HexCell> distinct = [.. hexes.Distinct()];
        if (distinct.IsEmpty)
        {
            Clear();
            return new BuildStep(BuildStepKind.Close, null, [], null, null);
        }

        Hexes = distinct;
        PopupHex = distinct[0];
        return distinct.Length == 1
            ? new BuildStep(BuildStepKind.OneHex, distinct[0], distinct, null, null)
            : new BuildStep(BuildStepKind.ManyHexes, distinct[0], distinct, distinct[0], null);
    }

    /// <summary>Clears the selection and the popup hex.</summary>
    /// <remarks>
    /// <para>Purpose: Every way of closing the popup empties the selection, as <c>hideBuildPopup</c> does.</para>
    /// <para>When to use: When the popup closes for any reason.</para>
    /// <para>Expected outcome: No hex is selected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear()
    {
        Hexes = [];
        PopupHex = null;
    }

    /// <summary>Drops the hexes that the seat lost.</summary>
    /// <remarks>
    /// <para>Purpose: A lost hex leaves the selection. One hex left returns to the single popup, anchored on the last one chosen, and none closes the popup.</para>
    /// <para>When to use: When a new view arrives.</para>
    /// <para>Expected outcome: Null when every selected hex is still a build hex, otherwise the step that follows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="isBuildHex">Whether a hex is still a build hex.</param>
    public BuildStep? Prune(Func<HexCell, bool> isBuildHex)
    {
        ArgumentNullException.ThrowIfNull(isBuildHex);
        ImmutableArray<HexCell> kept = [.. Hexes.Where(isBuildHex)];
        if (kept.Length == Hexes.Length)
        {
            return null;
        }

        Hexes = kept;
        if (kept.IsEmpty)
        {
            Clear();
            return new BuildStep(BuildStepKind.Close, null, [], null, null);
        }

        HexCell anchor = kept[^1];
        PopupHex = anchor;
        return new BuildStep(kept.Length == 1 ? BuildStepKind.OneHex : BuildStepKind.ManyHexes, anchor, kept, null, null);
    }
}
