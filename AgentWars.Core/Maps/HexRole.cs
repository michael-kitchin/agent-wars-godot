namespace AgentWars.Core.Maps;

/// <summary>The role of a hex in a regional map.</summary>
/// <remarks>
/// <para>Purpose: Says how a hex belongs to its map, as the manifest states it.</para>
/// <para>When to use: Read it from <see cref="RegionHex"/> and from a loaded hex.</para>
/// <para>Expected outcome: One role for each hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum HexRole
{
    /// <summary>The global map has no roles.</summary>
    /// <remarks>
    /// <para>Purpose: Names one role.</para>
    /// <para>When to use: When a rule treats the role differently.</para>
    /// <para>Expected outcome: A fixed member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    None,

    /// <summary>Land that belongs to a home region.</summary>
    /// <remarks>
    /// <para>Purpose: Names one role.</para>
    /// <para>When to use: When a rule treats the role differently.</para>
    /// <para>Expected outcome: A fixed member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MemberLand,

    /// <summary>Sea inside the map.</summary>
    /// <remarks>
    /// <para>Purpose: Names one role.</para>
    /// <para>When to use: When a rule treats the role differently.</para>
    /// <para>Expected outcome: A fixed member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Sea,

    /// <summary>Border land that belongs to no home.</summary>
    /// <remarks>
    /// <para>Purpose: Names one role.</para>
    /// <para>When to use: When a rule treats the role differently.</para>
    /// <para>Expected outcome: A fixed member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NeutralBorder,
}
