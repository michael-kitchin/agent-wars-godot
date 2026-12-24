using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Build;

/// <summary>What the Build tab's own controls have chosen: the filter and the selected cards.</summary>
/// <remarks>
/// <para>Purpose: Decides what each press does, so the rules are tested without Godot.</para>
/// <para>When to use: The tab's host keeps one for the match and replaces it with each step's state.</para>
/// <para>Expected outcome: Immutable. The selection holds only build hexes, in click order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Filter">The chosen filter.</param>
/// <param name="Selected">The selected build hexes, in click order.</param>
public sealed record BuildTabState(BuildTabFilter Filter, ImmutableArray<HexCell> Selected)
{
    /// <summary>The state at the start: every build hex, nothing selected.</summary>
    /// <remarks>
    /// <para>Purpose: A starting value.</para>
    /// <para>When to use: When the host is made.</para>
    /// <para>Expected outcome: The All filter and no selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static BuildTabState Start { get; } = new(BuildTabFilter.All, []);

    /// <summary>Whether two or more hexes are selected.</summary>
    /// <remarks>
    /// <para>Purpose: Enables the "Edit selected together" button.</para>
    /// <para>When to use: When the footer is drawn and when the button is pressed.</para>
    /// <para>Expected outcome: True for two or more selected hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanEditTogether => Selected.Length >= 2;

    /// <summary>The note on the right of the footer.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches Shift-click and counts the selection.</para>
    /// <para>When to use: When the footer is drawn.</para>
    /// <para>Expected outcome: "Shift-click rows to select" under two cards, otherwise "{n} selected".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string FooterNote => Selected.Length < 2 ? "Shift-click rows to select" : string.Create(CultureInfo.InvariantCulture, $"{Selected.Length} selected");

    /// <summary>Chooses a filter.</summary>
    /// <remarks>
    /// <para>Purpose: One filter is chosen at a time.</para>
    /// <para>When to use: When a filter button is pressed.</para>
    /// <para>Expected outcome: The state with the filter and the same selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="filter">The filter.</param>
    public BuildTabState Choose(BuildTabFilter filter) => this with { Filter = filter };

    /// <summary>Applies a press on a card.</summary>
    /// <remarks>
    /// <para>Purpose: A plain press opens the hex and makes it the whole selection, so its card is outlined as a shift-click outlines it, or clears the selection on a hire-only hex. Shift on a build hex toggles it in the selection, and does nothing on a hire-only hex. The Keep pill sends the Keep building edit when it can, and never opens or selects.</para>
    /// <para>When to use: When the tab raises a press.</para>
    /// <para>Expected outcome: The new state, with a hex to open or an edit to send, or neither.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="press">The press.</param>
    /// <param name="model">The model the card was drawn from.</param>
    /// <param name="playing">Whether a turn plays back.</param>
    public BuildTabStep Press(BuildTabPress press, BuildTabModel model, bool playing)
    {
        ArgumentNullException.ThrowIfNull(press);
        ArgumentNullException.ThrowIfNull(model);
        BuildTabRow? row = model.Rows.FirstOrDefault(candidate => candidate.Cell == press.Cell);
        if (row is null)
        {
            return new BuildTabStep(this, null, null);
        }

        if (press.Kind == BuildTabPressKind.Keep)
        {
            return new BuildTabStep(this, null, row.KeepEnabled && !playing ? new KeepBuildingEdit(row.Cell, !row.KeepBuilding) : null);
        }

        if (!press.Shift)
        {
            return new BuildTabStep(this with { Selected = row.IsBuildHex ? [row.Cell] : [] }, row.Cell, null);
        }

        if (!row.IsBuildHex)
        {
            return new BuildTabStep(this, null, null);
        }

        ImmutableArray<HexCell> selected = Selected.Contains(row.Cell) ? [.. Selected.Where(cell => cell != row.Cell)] : [.. Selected, row.Cell];
        return new BuildTabStep(this with { Selected = selected }, null, null);
    }

    /// <summary>Takes the selected hexes for editing together.</summary>
    /// <remarks>
    /// <para>Purpose: The popup owns the selection once it opens, so the tab's own is cleared.</para>
    /// <para>When to use: When "Edit selected together" is pressed and <see cref="CanEditTogether"/> holds.</para>
    /// <para>Expected outcome: The selected hexes in click order, and a state with none selected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (ImmutableArray<HexCell> Hexes, BuildTabState State) Together() => (Selected, this with { Selected = [] });

    /// <summary>Drops selected hexes that are no longer build hexes.</summary>
    /// <remarks>
    /// <para>Purpose: A lost hex leaves the selection when a new view arrives.</para>
    /// <para>When to use: When a model is made.</para>
    /// <para>Expected outcome: The state itself when nothing is lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The new model.</param>
    public BuildTabState Keeping(BuildTabModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        HashSet<HexCell> builds = [.. model.Rows.Where(row => row.IsBuildHex).Select(row => row.Cell)];
        ImmutableArray<HexCell> kept = [.. Selected.Where(builds.Contains)];
        return kept.Length == Selected.Length ? this : this with { Selected = kept };
    }
}

/// <summary>The result of a press on a Build tab card.</summary>
/// <remarks>
/// <para>Purpose: The new state, and at most one thing to do.</para>
/// <para>When to use: Returned by <see cref="BuildTabState.Press"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state after the press.</param>
/// <param name="Open">The hex whose popup to open after the camera glides there, or null.</param>
/// <param name="Edit">The edit to send to the host, or null.</param>
public sealed record BuildTabStep(BuildTabState State, HexCell? Open, SeatEdit? Edit);
