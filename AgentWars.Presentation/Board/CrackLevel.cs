namespace AgentWars.Presentation.Board;

/// <summary>How badly the disk of a unit is cracked.</summary>
/// <remarks>
/// <para>Purpose: Draws a worn stack as worn.</para>
/// <para>When to use: On a map piece.</para>
/// <para>Expected outcome: None for a whole unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum CrackLevel
{
    /// <summary>No cracks.</summary>
    None,

    /// <summary>The unit can take one more hit.</summary>
    Light,

    /// <summary>The next hit destroys the unit.</summary>
    Heavy,
}
