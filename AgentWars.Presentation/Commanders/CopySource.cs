namespace AgentWars.Presentation.Commanders;

/// <summary>Where a copied commander comes from.</summary>
/// <remarks>
/// <para>Purpose: The copy button copies from the last game for the first AI row, and from the AI row above for the others.</para>
/// <para>When to use: In <see cref="CopyButton"/>.</para>
/// <para>Expected outcome: One of two values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum CopySource
{
    /// <summary>The commanders of the last started game.</summary>
    PreviousGame,

    /// <summary>The AI row above this one.</summary>
    PreviousOpponent,
}
