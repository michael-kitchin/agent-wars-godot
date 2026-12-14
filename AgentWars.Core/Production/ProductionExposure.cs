namespace AgentWars.Core.Production;

/// <summary>The exposure of production cities.</summary>
/// <remarks>
/// <para>Purpose: Holds the numbers that the prompt text quotes.</para>
/// <para>When to use: Read by the prompt builders and, once ported, by the campaign and operation rules.</para>
/// <para>Expected outcome: Constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class ProductionExposure
{
    /// <summary>The hexes within which an enemy unit makes a city exposed</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int ExposedRadius = 4;
}
