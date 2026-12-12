namespace AgentWars.Core.Outcomes;

/// <summary>How far a seat has lost its home.</summary>
/// <remarks>
/// <para>Purpose: Holds the lost and total urban cells, the cells needed, the lost and total hexes, and whether the every hex rule applied.</para>
/// <para>When to use: In the home loss check.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="LostUrbanCells">The original urban cells in home hexes that another seat or Neutral controls.</param>
/// <param name="TotalUrbanCells">The original urban cells in the home.</param>
/// <param name="NeededUrbanCells">The lost cells at which the home counts as lost, or 0 under the every hex rule.</param>
/// <param name="LostHexes">The home hexes that another seat or Neutral controls.</param>
/// <param name="TotalHexes">The hexes of the home.</param>
/// <param name="EveryHexRule">Whether the home is lost only when every hex is, because there is no share or the home had no urban cells.</param>
/// <param name="HomeLost">Whether the home counts as lost.</param>
public sealed record HomeLossProgress(int LostUrbanCells, int TotalUrbanCells, int NeededUrbanCells, int LostHexes, int TotalHexes, bool EveryHexRule, bool HomeLost);
