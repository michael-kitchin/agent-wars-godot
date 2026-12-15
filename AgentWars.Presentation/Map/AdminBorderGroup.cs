namespace AgentWars.Presentation.Map;

/// <summary>A group of administrative borders in the basemap's vector pack.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>AdminBorderGroupId</c>. Disputed groups look like their level.</para>
/// <para>When to use: When asking which borders a view shows, or reading the pack.</para>
/// <para>Expected outcome: Four values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AdminBorderGroup
{
    /// <summary>National borders.</summary>
    Country,

    /// <summary>Disputed national borders.</summary>
    CountryDisputed,

    /// <summary>State borders.</summary>
    State,

    /// <summary>Disputed state borders.</summary>
    StateDisputed,
}
