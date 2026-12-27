namespace AgentWars.Presentation.Surface;

/// <summary>How built up or overgrown a hex of a terrain stands.</summary>
/// <remarks>
/// <para>Purpose: A forest, a desert or a city rises toward its middle, so its models come in three levels.</para>
/// <para>When to use: Worked out by <see cref="HintLevels"/> and turned into sizes by <see cref="HintKinds.StepOf"/>.</para>
/// <para>Expected outcome: One level for each hex or cell.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum HintLevel
{
    /// <summary>An edge, a line or a lone hex.</summary>
    Low,

    /// <summary>Three or more neighbors of the same kind.</summary>
    Medium,

    /// <summary>Three or more neighbors that are medium.</summary>
    High,
}
