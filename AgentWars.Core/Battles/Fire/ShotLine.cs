using AgentWars.Core.Geometry;

namespace AgentWars.Core.Battles.Fire;

/// <summary>How a line of fire is drawn in the playback.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>RangedResolutionShotLineStyle</c>.</para>
/// <para>When to use: On every <see cref="ShotLine"/>.</para>
/// <para>Expected outcome: Ranged for a ground shot, AirStrike for a line that only air units could fire.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ShotLineStyle
{
    /// <summary>A shot from a ground or naval unit.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the ordinary connector.</para>
    /// <para>When to use: For direct fire and for return fire that a ground unit could give.</para>
    /// <para>Expected outcome: Wins when a repeated line has both styles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ranged,

    /// <summary>A shot that only an air unit could fire.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the air connector.</para>
    /// <para>When to use: For return fire from air units alone.</para>
    /// <para>Expected outcome: Loses to <see cref="Ranged"/> on a repeated line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AirStrike,
}

/// <summary>A connector between two cells that the playback draws for a ranged exchange.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>RangedResolutionShotLine</c>.</para>
/// <para>When to use: In the result of the ranged phase of a beat.</para>
/// <para>Expected outcome: A value that compares by its cells and style.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The cell the line starts on.</param>
/// <param name="To">The cell the line ends on.</param>
/// <param name="Style">How the line is drawn.</param>
public readonly record struct ShotLine(HexCell From, HexCell To, ShotLineStyle Style);
