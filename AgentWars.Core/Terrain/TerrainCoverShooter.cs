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
    Surface,

    /// <summary>An air strike.</summary>
    Air,
}
