namespace AgentWars.Core.Outcomes;

/// <summary>How much of a home one seat controls.</summary>
/// <remarks>
/// <para>Purpose: Holds the held and total urban cells, the cells needed, and whether the share is met.</para>
/// <para>When to use: In the home control count.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="HeldUrbanCells">The original urban cells in home hexes that the seat controls.</param>
/// <param name="TotalUrbanCells">The original urban cells in the home.</param>
/// <param name="NeededUrbanCells">The held cells at which the share is met, or 0 under the every hex rule.</param>
/// <param name="ControlWinMet">Whether the seat controls enough of the home.</param>
public sealed record HomeControlProgress(int HeldUrbanCells, int TotalUrbanCells, int NeededUrbanCells, bool ControlWinMet);
