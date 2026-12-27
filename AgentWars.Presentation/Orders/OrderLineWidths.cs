using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Orders;

/// <summary>The widths of an order line and its arrowhead, in world units.</summary>
/// <remarks>
/// <para>Purpose: Attack lines (ranged attacks, air strikes, air drops and missile strikes) are a quarter wider than movement lines, in planning and in playback, so both widths have one home.</para>
/// <para>When to use: By the order and playback layers, through <see cref="For(OrderLineStyle)"/> and <see cref="For(PlaybackLineKind)"/>.</para>
/// <para>Expected outcome: <see cref="Movement"/> or <see cref="Attack"/>. A hex is 10 world units across.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="CoreHalf">Half the width of the colored line.</param>
/// <param name="CasingHalf">Half the width of the white casing under it.</param>
/// <param name="ArrowLength">The length of the arrowhead.</param>
/// <param name="ArrowHalf">Half the width of the arrowhead.</param>
public readonly record struct OrderLineWidths(double CoreHalf, double CasingHalf, double ArrowLength, double ArrowHalf)
{
    /// <summary>The widths of a march, a ferry, the reach outline and the X of an unreachable hex.</summary>
    /// <remarks>
    /// <para>Purpose: The line is 0.045 of a hex, so that the lines hide little of a busy map.</para>
    /// <para>When to use: For every line that is not an attack.</para>
    /// <para>Expected outcome: The casing shows 0.175 on each side of the line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static OrderLineWidths Movement { get; } = new(0.225, 0.4, 1.65, 0.9);

    /// <summary>The widths of a ranged attack, an air strike, an air drop and a missile strike.</summary>
    /// <remarks>
    /// <para>Purpose: A quarter wider than <see cref="Movement"/> in every number, the arrowhead included.</para>
    /// <para>When to use: For the attack strokes and every playback line.</para>
    /// <para>Expected outcome: A line 0.05625 of a hex wide.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static OrderLineWidths Attack { get; } = new(0.28125, 0.5, 2.0625, 1.125);

    /// <summary>Gives the widths of a planning stroke.</summary>
    /// <remarks>
    /// <para>Purpose: The three attack strokes are wider. Air drops use the dashed attack stroke, so they widen with air strikes.</para>
    /// <para>When to use: When a line of an order is drawn.</para>
    /// <para>Expected outcome: <see cref="Attack"/> for an attack stroke, otherwise <see cref="Movement"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="style">The stroke.</param>
    public static OrderLineWidths For(OrderLineStyle style) =>
        style is OrderLineStyle.AttackSolid or OrderLineStyle.AttackDashed or OrderLineStyle.AttackDotted ? Attack : Movement;

    /// <summary>Gives the widths of a playback line.</summary>
    /// <remarks>
    /// <para>Purpose: A launch, a flight out, its return and a shot are all attack lines.</para>
    /// <para>When to use: When a playback line is built.</para>
    /// <para>Expected outcome: <see cref="Attack"/> for every kind there is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    public static OrderLineWidths For(PlaybackLineKind kind) =>
        kind is PlaybackLineKind.Launch or PlaybackLineKind.Outbound or PlaybackLineKind.Return or PlaybackLineKind.Shot ? Attack : Movement;
}
