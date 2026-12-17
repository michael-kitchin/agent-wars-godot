namespace AgentWars.Presentation.Map;

/// <summary>The kind of pattern that a ground material draws.</summary>
/// <remarks>
/// <para>Purpose: Each pattern is a straight function of reads of the ground's noise: it may stretch, turn and scale the picture's coordinates and add reads, but never bend the value, so the pattern's average stays one half at far views. The numbers are the shader's pattern codes.</para>
/// <para>When to use: By <see cref="TerrainMaterial"/> and the shader.</para>
/// <para>Expected outcome: The values below.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum GroundPattern
{
    /// <summary>One read of the noise.</summary>
    Mottle = 0,

    /// <summary>The noise stretched four to one, east to west.</summary>
    Streaks = 1,

    /// <summary>Two reads at different scales, like low fields.</summary>
    Patches = 2,

    /// <summary>A mottle that is up to 10 percent darker on steep slopes.</summary>
    Rock = 3,

    /// <summary>Soft, large patches.</summary>
    Snow = 4,
}
