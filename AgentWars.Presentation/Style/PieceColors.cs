using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Style;

/// <summary>The colors that pieces and build panels share.</summary>
/// <remarks>
/// <para>Purpose: Cream replaces pure white on pieces and panels, and a panel that opens nothing is black.</para>
/// <para>When to use: Wherever a piece or a panel is colored.</para>
/// <para>Expected outcome: One value for each use.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PieceColors
{
    /// <summary>Rings, symbols, digits, marker characters and panel text.</summary>
    public static readonly RgbColor Cream = new(0xEF, 0xE6, 0xCF);

    /// <summary>The face of a panel that opens nothing.</summary>
    public static readonly RgbColor OffFill = new(0x14, 0x14, 0x14);

    /// <summary>The thin border round a panel's face.</summary>
    public static readonly RgbColor Border = new(0x0B, 0x0F, 0x12);

    /// <summary>The two posts under a panel.</summary>
    public static readonly RgbColor Post = new(0x2B, 0x2F, 0x33);
}
