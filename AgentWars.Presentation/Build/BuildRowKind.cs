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
    /// <remarks>
    /// <para>Purpose: Sorts a working queue under the Building filter.</para>
    /// <para>When to use: Given to a build hex whose next item exists and is not paused.</para>
    /// <para>Expected outcome: The row counts under Building.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Building,

    /// <summary>Its queue is paused.</summary>
    /// <remarks>
    /// <para>Purpose: Sorts a stopped queue under the Paused filter.</para>
    /// <para>When to use: Given when the build popup shows a pause note.</para>
    /// <para>Expected outcome: The row counts under Paused and shows the note in amber.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Paused,

    /// <summary>Nothing is queued and Keep building is off.</summary>
    /// <remarks>
    /// <para>Purpose: Sorts an empty queue under the Idle filter.</para>
    /// <para>When to use: Given to a build hex with no queue and no kept item.</para>
    /// <para>Expected outcome: The row counts under Idle and reads Nothing queued.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Idle,

    /// <summary>Not a build hex, but mercenaries can be hired there.</summary>
    /// <remarks>
    /// <para>Purpose: Lists a place to hire that is not a build hex.</para>
    /// <para>When to use: Given to the hire-only rows.</para>
    /// <para>Expected outcome: The row shows only under Hire, with no chips, pill or bar.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    HireOnly,
}
