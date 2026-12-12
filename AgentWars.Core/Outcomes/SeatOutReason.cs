namespace AgentWars.Core.Outcomes;

/// <summary>Why a seat was knocked out.</summary>
/// <remarks>
/// <para>Purpose: Holds the three knockout tests.</para>
/// <para>When to use: In a seat's knockout.</para>
/// <para>Expected outcome: One or more reasons.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum SeatOutReason
{
    /// <summary>The seat lost its home.</summary>
    /// <remarks>
    /// <para>Purpose: The home loss rule fired.</para>
    /// <para>When to use: When enough of the home's cities are held by others.</para>
    /// <para>Expected outcome: Listed first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    HomeControl,

    /// <summary>The seat holds no city hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The city hex rule fired.</para>
    /// <para>When to use: When it has no controlled hex with an urban cell.</para>
    /// <para>Expected outcome: Listed second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoCityHexes,

    /// <summary>The seat's home has no urban cells left.</summary>
    /// <remarks>
    /// <para>Purpose: The destroyed cities rule fired.</para>
    /// <para>When to use: When bombing removed every urban cell.</para>
    /// <para>Expected outcome: Listed third.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    HomeCitiesDestroyed,
}
