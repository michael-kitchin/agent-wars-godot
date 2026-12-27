namespace AgentWars.Presentation.Map;

/// <summary>The sample weather that <c>weather=</c> paints on the map proof.</summary>
/// <remarks>
/// <para>Purpose: The proof has no match and so no weather of its own, and pictures of the effects need some.</para>
/// <para>When to use: With <see cref="ProofWeatherField"/>.</para>
/// <para>Expected outcome: One of four samples.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ProofWeather
{
    /// <summary>Rain on every hex.</summary>
    Rain,

    /// <summary>Snow on every hex.</summary>
    Snow,

    /// <summary>Heat on every hex.</summary>
    Heat,

    /// <summary>Rain, snow, heat and mild hexes around the look.</summary>
    Mixed,
}
