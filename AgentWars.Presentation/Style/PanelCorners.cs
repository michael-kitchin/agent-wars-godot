namespace AgentWars.Presentation.Style;

/// <summary>Which corners of a panel are rounded.</summary>
/// <remarks>
/// <para>Purpose: A panel that stands free rounds all four, and one that lies against an edge or another box rounds only its free ones.</para>
/// <para>When to use: When a panel's box is made.</para>
/// <para>Expected outcome: Each flag set rounds that corner by <see cref="ChromeMetrics.PanelRadius"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Flags]
public enum PanelCorners
{
    /// <summary>Every corner is square.</summary>
    None = 0,

    /// <summary>The top left corner.</summary>
    TopLeft = 1,

    /// <summary>The top right corner.</summary>
    TopRight = 2,

    /// <summary>The bottom right corner.</summary>
    BottomRight = 4,

    /// <summary>The bottom left corner.</summary>
    BottomLeft = 8,

    /// <summary>All four corners.</summary>
    All = TopLeft | TopRight | BottomRight | BottomLeft,
}
