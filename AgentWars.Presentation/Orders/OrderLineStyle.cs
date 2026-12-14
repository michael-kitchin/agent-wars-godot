namespace AgentWars.Presentation.Orders;

/// <summary>How a line of an order is drawn.</summary>
/// <remarks>
/// <para>Purpose: Names the strokes of the map overlays document, so the layer in the client needs no rule to choose between them.</para>
/// <para>When to use: On every <see cref="OrderLineSpec"/>.</para>
/// <para>Expected outcome: One value for each stroke.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum OrderLineStyle
{
    /// <summary>The seat's color with a white casing, solid: the part of a march that this turn covers, or a ferry.</summary>
    /// <remarks>
    /// <para>Purpose: Movement that happens this turn.</para>
    /// <para>When to use: Read by the order layer.</para>
    /// <para>Expected outcome: A solid line in the seat's color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MovementSolid,

    /// <summary>The seat's color with a white casing, dashed: the part of a march beyond this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Movement that comes in later turns.</para>
    /// <para>When to use: Read by the order layer.</para>
    /// <para>Expected outcome: A dashed line in the seat's color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MovementDashed,

    /// <summary>Crimson and solid: a ranged attack.</summary>
    /// <remarks>
    /// <para>Purpose: A direct attack from one hex on another.</para>
    /// <para>When to use: Read by the order layer.</para>
    /// <para>Expected outcome: A solid crimson line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AttackSolid,

    /// <summary>Crimson and dashed: an air strike or an air drop.</summary>
    /// <remarks>
    /// <para>Purpose: Attack lines differ by dash pattern, so they never rely on color alone.</para>
    /// <para>When to use: Read by the order layer.</para>
    /// <para>Expected outcome: A dashed crimson line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AttackDashed,

    /// <summary>Crimson and dotted: a missile launch.</summary>
    /// <remarks>
    /// <para>Purpose: Attack lines differ by dash pattern, so they never rely on color alone.</para>
    /// <para>When to use: Read by the order layer.</para>
    /// <para>Expected outcome: A dotted crimson line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AttackDotted,
}
