namespace AgentWars.Presentation.Panels;

/// <summary>One of the tabs under the minimap's overview.</summary>
/// <remarks>
/// <para>Purpose: Names the five tabs of the reference's map-mode row, left to right.</para>
/// <para>When to use: With <see cref="MinimapTabs"/>.</para>
/// <para>Expected outcome: Five values in the order that the row shows them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum MinimapTab
{
    /// <summary>Shows each hex's weather icon.</summary>
    Weather,

    /// <summary>Shows each hex's tech tier icon.</summary>
    Tech,

    /// <summary>Shows the borders that mark who controls each hex.</summary>
    Control,

    /// <summary>Shows production on every hex.</summary>
    Production,

    /// <summary>Opens the terrain legend.</summary>
    Legend,
}
