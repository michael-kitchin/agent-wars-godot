namespace AgentWars.Presentation.Forces;

/// <summary>How the Forces tab orders the rows inside each group.</summary>
/// <remarks>
/// <para>Purpose: Groups always stay by unit type, and this orders what is inside them.</para>
/// <para>When to use: By the Forces tab's sort button and <see cref="ForcesTabModel"/>.</para>
/// <para>Expected outcome: Type is the default.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ForcesSort
{
    /// <summary>By unit ID.</summary>
    Type,

    /// <summary>By hex code, then unit ID.</summary>
    Hex,

    /// <summary>By status kind, then unit ID.</summary>
    Status,
}
