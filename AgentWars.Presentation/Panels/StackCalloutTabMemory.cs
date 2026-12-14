using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Panels;

/// <summary>Remembers the tab that a hex's callout was last left on.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>nextStackCalloutTab</c>: a callout opens on the tab chosen last for the same hex, and on Select for any other hex.</para>
/// <para>When to use: The client keeps one for its life, so the choice survives a callout that closes and opens again.</para>
/// <para>Expected outcome: One hex is remembered at a time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StackCalloutTabMemory
{
    /// <summary>The hex that the last choice was made in.</summary>
    private HexCell? _cell;

    /// <summary>The tab chosen there.</summary>
    private StackCalloutTab _tab = StackCalloutTab.Select;

    /// <summary>Gives the tab that a hex's callout opens on.</summary>
    /// <remarks>
    /// <para>Purpose: The remembered tab for the same hex, else Select.</para>
    /// <para>When to use: When a callout with a Transport tab opens or is built again.</para>
    /// <para>Expected outcome: A tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex of the callout.</param>
    public StackCalloutTab For(HexCell cell) => _cell == cell ? _tab : StackCalloutTab.Select;

    /// <summary>Remembers a choice.</summary>
    /// <remarks>
    /// <para>Purpose: A click on a tab is kept for the hex.</para>
    /// <para>When to use: When a tab is pressed.</para>
    /// <para>Expected outcome: The hex and tab replace the earlier ones.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex of the callout.</param>
    /// <param name="tab">The tab.</param>
    public void Remember(HexCell cell, StackCalloutTab tab)
    {
        _cell = cell;
        _tab = tab;
    }
}
