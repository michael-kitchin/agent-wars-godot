using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Board;

/// <summary>The sizes and colors of the street grid and paved tint of a city.</summary>
/// <remarks>
/// <para>Purpose: The one place for these numbers, which the street geometry and the client's shader both read. Every map palette uses the same colors.</para>
/// <para>When to use: When the grid is built and when its material is made.</para>
/// <para>Expected outcome: Constants. Shares are of the map's cell spacing unless said otherwise.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StreetSizes
{
    /// <summary>How much coarser than the first street grid the streets are, and how much wider a battle's blocks are.</summary>
    /// <remarks>
    /// <para>Purpose: The buildings are wider on a coarser grid. It is the most that keeps the count of blocks of a whole map within about 15% of the count on the first grid.</para>
    /// <para>When to use: By <see cref="WorldSpacingShare"/>, <see cref="BattleSpacingShare"/> and the battle's block widths.</para>
    /// <para>Expected outcome: 1.08.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double Coarsening = 1.08;

    /// <summary>The line spacing as a share of the cell spacing, on the world map.</summary>
    public const double WorldSpacingShare = 0.5 * Coarsening;

    /// <summary>The line spacing as a share of a battle cell's spacing.</summary>
    public const double BattleSpacingShare = 0.2 * Coarsening;

    /// <summary>The line width as a share of the line spacing, which is 0.045 of the world map's cell spacing.</summary>
    public const double LineShare = 0.09;

    /// <summary>The most of a street square's side that a block's side may take. It stays under one less <see cref="LineShare"/>, so a block never reaches the line on either side.</summary>
    public const double BlockFit = 0.9;

    /// <summary>The height of the overlay above the ground as a share of the cell spacing.</summary>
    public const double LiftShare = 0.0726;

    /// <summary>The line spacing on screen, in pixels, from which the lines show in full.</summary>
    public const double FullPixels = 6.0;

    /// <summary>The line spacing on screen, in pixels, at which the lines are gone.</summary>
    public const double GonePixels = 3.0;

    /// <summary>The opacity of the lines.</summary>
    public const double LineOpacity = 0.85;

    /// <summary>The opacity of the paved tint.</summary>
    public const double TintOpacity = 0.32;

    /// <summary>Gets the color of the lines, a dark charcoal.</summary>
    public static RgbColor LineColor { get; } = RgbColor.FromHex("3A3C40");

    /// <summary>Gets the color of the paved tint, a pale wash.</summary>
    public static RgbColor TintColor { get; } = RgbColor.FromHex("D9D3C6");
}
