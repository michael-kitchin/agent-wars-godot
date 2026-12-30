using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>The colors of a crack.</summary>
/// <remarks>
/// <para>Purpose: Close to black with a pale edge, so that it reads on a dark side color.</para>
/// <para>When to use: By the client.</para>
/// <para>Expected outcome: Two colors.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CrackColors
{
    /// <summary>The line.</summary>
    public static readonly RgbColor Dark = RgbColor.FromHex("080C0E");

    /// <summary>Its edge.</summary>
    public static readonly RgbColor Pale = RgbColor.FromHex("BDB7A4");
}
