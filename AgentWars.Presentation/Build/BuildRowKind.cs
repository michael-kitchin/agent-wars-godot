namespace AgentWars.Presentation.Build;

/// <summary>What a Build tab row is doing.</summary>
/// <remarks>
/// <para>Purpose: Sorts a row into the filters that count it.</para>
/// <para>When to use: By <see cref="BuildTabRow"/>.</para>
/// <para>Expected outcome: Building, Paused and Idle are build hexes, and HireOnly is a hex that only offers hires.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BuildRowKind
{
    /// <summary>Has a queue or Keep building on, and is not paused.</summary>
    Building,

    /// <summary>Its queue is paused.</summary>
    Paused,

    /// <summary>Nothing is queued and Keep building is off.</summary>
    Idle,

    /// <summary>Not a build hex, but mercenaries can be hired there.</summary>
    HireOnly,
}
