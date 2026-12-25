using System.Collections.Immutable;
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

    /// <summary>Whether Edit Selected can be pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The owner asked for the button to be off when nothing is selected, and when the filter lists no hexes.</para>
    /// <para>When to use: When the footer is drawn and when the button is pressed.</para>
    /// <para>Expected outcome: True when one or more hexes are selected and the filter lists a row.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the model is null.</para>
    /// </remarks>
    /// <param name="model">The tab's model.</param>
    public bool CanEditSelected(BuildTabModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return !Selected.IsEmpty && !model.Shown(Filter).IsEmpty;
    }

    /// <summary>Whether Select All has anything to select.</summary>
    /// <remarks>
    /// <para>Purpose: Only a build hex can be selected, as with Shift-click, so a filter that lists none, or only hire-only hexes, leaves the button off.</para>
    /// <para>When to use: When the footer is drawn and when the button is pressed.</para>
    /// <para>Expected outcome: True when the filter lists a build hex.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the model is null.</para>
    /// </remarks>
    /// <param name="model">The tab's model.</param>
    public bool CanSelectAll(BuildTabModel model)
    {
        return SelectAllCount(model) > 0;
    }

    /// <summary>Counts the hexes that Select All would select.</summary>
    /// <remarks>
    /// <para>Purpose: The button's label says how many, and its enabled state comes from the same count.</para>
    /// <para>When to use: When the footer is drawn.</para>
    /// <para>Expected outcome: The build hex rows that the filter lists.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the model is null.</para>
    /// </remarks>
    /// <param name="model">The tab's model.</param>
    public int SelectAllCount(BuildTabModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Shown(Filter).Count(row => row.IsBuildHex);
    }

    /// <summary>The hexes that Edit Selected would edit.</summary>
    /// <remarks>
    /// <para>Purpose: The button's label says how many.</para>
    /// <para>When to use: When the footer is drawn.</para>
    /// <para>Expected outcome: The count of selected hexes, which <see cref="TakeSelected"/> hands over.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int EditSelectedCount => Selected.Length;

    /// <summary>Selects every build hex that the filter lists.</summary>
    /// <remarks>
    /// <para>Purpose: Select All in the footer, so Edit Selected can then edit them together.</para>
    /// <para>When to use: When Select All is pressed.</para>
    /// <para>Expected outcome: The listed build hexes, in the list's order, as the whole selection. Hexes that the filter hides leave the selection.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the model is null.</para>
    /// </remarks>
    /// <param name="model">The tab's model.</param>
    public BuildTabState SelectAll(BuildTabModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return this with { Selected = [.. model.Shown(Filter).Where(row => row.IsBuildHex).Select(row => row.Cell)] };
    }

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

    /// <summary>Takes the selected hexes for editing.</summary>
    /// <remarks>
    /// <para>Purpose: The popup owns the selection once it opens, so the tab's own is cleared.</para>
    /// <para>When to use: When Edit Selected is pressed and <see cref="CanEditSelected"/> holds.</para>
    /// <para>Expected outcome: The selected hexes in click order, and a state with none selected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (ImmutableArray<HexCell> Hexes, BuildTabState State) TakeSelected() => (Selected, this with { Selected = [] });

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
