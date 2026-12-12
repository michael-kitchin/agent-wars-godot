namespace AgentWars.Core.Terrain;

/// <summary>Which column of cover applies to a shooter.</summary>
/// <remarks>
/// <para>Purpose: Cover has one value against ground and naval fire and one against air strikes.</para>
/// <para>When to use: When asking <see cref="TerrainCoverRules.CoverFor"/> for one value.</para>
/// <para>Expected outcome: Two values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum TerrainCoverShooter
{
    /// <summary>Ground and naval fire, which every unit type but air uses.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>surface</c>. Fire along the ground or sea is blocked by more terrain than a strike from above.</para>
    /// <para>When to use: For a shot by any unit that is not an air unit.</para>
    /// <para>Expected outcome: Reads <see cref="TerrainCoverPair.Surface"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Surface,

    /// <summary>An air strike.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>air</c>. A strike from above meets less cover.</para>
    /// <para>When to use: For a shot by an air unit.</para>
    /// <para>Expected outcome: Reads <see cref="TerrainCoverPair.Air"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Air,
}
