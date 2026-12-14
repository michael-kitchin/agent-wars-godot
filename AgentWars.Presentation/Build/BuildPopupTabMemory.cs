using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Build;

/// <summary>Remembers which tab the popup of a hex last showed.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference: the choice belongs to the last hex that was opened, so opening another hex starts on Build again.</para>
/// <para>When to use: The build host, each time it opens the popup of a hex that can both build and hire.</para>
/// <para>Expected outcome: The remembered tab for the same hex, and Build for any other.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BuildPopupTabMemory
{
    /// <summary>The hex that the choice belongs to.</summary>
    private HexCell? _cell;

    /// <summary>The choice.</summary>
    private BuildPopupTab _tab = BuildPopupTab.Build;

    /// <summary>Gives the tab to open.</summary>
    /// <remarks>
    /// <para>Purpose: A hex other than the remembered one starts on Build, and forgets the earlier choice.</para>
    /// <para>When to use: When a popup with both tabs opens.</para>
    /// <para>Expected outcome: The tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public BuildPopupTab For(HexCell cell)
    {
        if (_cell != cell)
        {
            _cell = cell;
            _tab = BuildPopupTab.Build;
        }

        return _tab;
    }

    /// <summary>Remembers a choice.</summary>
    /// <remarks>
    /// <para>Purpose: The tab that the player picked stays when the popup is drawn again.</para>
    /// <para>When to use: When a tab is picked.</para>
    /// <para>Expected outcome: <see cref="For"/> gives the tab for this hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    /// <param name="tab">The tab.</param>
    public void Remember(HexCell cell, BuildPopupTab tab)
    {
        _cell = cell;
        _tab = tab;
    }
}
