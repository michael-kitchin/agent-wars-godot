namespace AgentWars.Core.Outcomes;

/// <summary>How far a seat has lost its home.</summary>
/// <remarks>
/// <para>Purpose: Holds the lost and total urban cells, the cells needed, the lost and total hexes, and whether the every hex rule applied.</para>
/// <para>When to use: In the home loss check.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record HomeLossProgress
{
    /// <summary>The urban cells that are lost.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the original urban cells in home hexes that another seat or Neutral controls.</para>
    /// <para>When to use: After <see cref="HomeLoss.Loss"/>.</para>
    /// <para>Expected outcome: 0 to the total.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int LostUrbanCells { get; init; }

    /// <summary>The urban cells of the home.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the original urban cells, whatever bombing has left.</para>
    /// <para>When to use: After <see cref="HomeLoss.Loss"/>.</para>
    /// <para>Expected outcome: 0 or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int TotalUrbanCells { get; init; }

    /// <summary>The lost cells at which the home counts as lost.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how close the seat is to losing its home.</para>
    /// <para>When to use: After <see cref="HomeLoss.Loss"/>.</para>
    /// <para>Expected outcome: The share of the total, rounded up, or 0 under the every hex rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int NeededUrbanCells { get; init; }

    /// <summary>The home hexes that are lost.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the hexes that another seat or Neutral controls.</para>
    /// <para>When to use: After <see cref="HomeLoss.Loss"/>.</para>
    /// <para>Expected outcome: 0 to the number of hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int LostHexes { get; init; }

    /// <summary>The hexes of the home.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the number to lose under the every hex rule.</para>
    /// <para>When to use: After <see cref="HomeLoss.Loss"/>.</para>
    /// <para>Expected outcome: 0 or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int TotalHexes { get; init; }

    /// <summary>Whether the home is lost only when every hex is.</summary>
    /// <remarks>
    /// <para>Purpose: Applies when there is no share, or when the home had no urban cells.</para>
    /// <para>When to use: After <see cref="HomeLoss.Loss"/>.</para>
    /// <para>Expected outcome: True under the every hex rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool EveryHexRule { get; init; }

    /// <summary>Whether the home counts as lost.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the seat qualifies for a knockout.</para>
    /// <para>When to use: After <see cref="HomeLoss.Loss"/>.</para>
    /// <para>Expected outcome: True when enough is lost. Never true for an empty home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HomeLost { get; init; }
}
