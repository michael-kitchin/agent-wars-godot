namespace AgentWars.Core.Terrain;

/// <summary>What the cover rules need to know about a hex or a cell.</summary>
/// <remarks>
/// <para>Purpose: Counterpart of the reference's <c>TerrainCoverPlace</c>. Each field adds one source of cover, and the largest value in each column wins.</para>
/// <para>When to use: Build one for the target of a shot and pass it to <see cref="TerrainCoverRules"/>. Leave a flag unset when it does not apply, such as the urban flags on the strategic map.</para>
/// <para>Expected outcome: A value with every field optional.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record TerrainCoverPlace
{
    /// <summary>The place's own stored terrain kind.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the terrain source of cover.</para>
    /// <para>When to use: Set it from the stored or effective kind of the target.</para>
    /// <para>Expected outcome: Null or empty text counts as land with no cover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? TerrainKind { get; init; }

    /// <summary>Whether the cell is an intact urban cell.</summary>
    /// <remarks>
    /// <para>Purpose: Urban cells give cover of 2 and 1.</para>
    /// <para>When to use: In battles.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsUrban { get; init; }

    /// <summary>Whether the cell is rubble.</summary>
    /// <remarks>
    /// <para>Purpose: Rubble gives the same cover as urban cells.</para>
    /// <para>When to use: In battles.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsRubble { get; init; }

    /// <summary>Whether the hex is rugged.</summary>
    /// <remarks>
    /// <para>Purpose: A rugged hex gives cover of 2 against ground and naval fire.</para>
    /// <para>When to use: On the strategic map.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsRugged { get; init; }

    /// <summary>Whether the hex is a city hex.</summary>
    /// <remarks>
    /// <para>Purpose: A city hex gives cover of 2 against ground and naval fire and 1 against air strikes.</para>
    /// <para>When to use: On the strategic map.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsCity { get; init; }
}
