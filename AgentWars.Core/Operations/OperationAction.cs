using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>One change that a step of an operation asks for.</summary>
/// <remarks>
/// <para>Purpose: Ports the <c>OperationAction</c> union of the reference: a march or defend with its hex, an embark with its carrier, or an order or boarding change with neither.</para>
/// <para>When to use: Returned in <see cref="OperationStep.Actions"/> and applied in order by <see cref="OperationActions"/>.</para>
/// <para>Expected outcome: A record with the unit and, by kind, a hex or a carrier.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">What to do.</param>
/// <param name="Unit">The unit the action is for.</param>
/// <param name="Hex">The march destination or the defended hex, for those two kinds.</param>
/// <param name="Carrier">The carrier, for an embark.</param>
public sealed record OperationAction(OperationActionKind Kind, UnitId Unit, HexCell? Hex = null, UnitId? Carrier = null)
{
    /// <summary>Makes a march action.</summary>
    /// <remarks>
    /// <para>Purpose: Shorter than the constructor.</para>
    /// <para>When to use: By the step rules.</para>
    /// <para>Expected outcome: An action of kind march.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="to">The destination.</param>
    public static OperationAction March(UnitId unit, HexCell to) => new(OperationActionKind.March, unit, to);

    /// <summary>Makes a defend action.</summary>
    /// <remarks>
    /// <para>Purpose: Shorter than the constructor.</para>
    /// <para>When to use: By the step rules.</para>
    /// <para>Expected outcome: An action of kind defend.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="at">The defended hex.</param>
    public static OperationAction Defend(UnitId unit, HexCell at) => new(OperationActionKind.Defend, unit, at);

    /// <summary>Makes an embark action.</summary>
    /// <remarks>
    /// <para>Purpose: Shorter than the constructor.</para>
    /// <para>When to use: By the step rules.</para>
    /// <para>Expected outcome: An action of kind embark.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="carrier">The carrier.</param>
    public static OperationAction Embark(UnitId unit, UnitId carrier) => new(OperationActionKind.Embark, unit, null, carrier);

    /// <summary>Makes an unload action.</summary>
    /// <remarks>
    /// <para>Purpose: Shorter than the constructor.</para>
    /// <para>When to use: By the step rules.</para>
    /// <para>Expected outcome: An action of kind unload.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public static OperationAction Unload(UnitId unit) => new(OperationActionKind.Unload, unit);

    /// <summary>Makes a cancel action.</summary>
    /// <remarks>
    /// <para>Purpose: Shorter than the constructor.</para>
    /// <para>When to use: By the step rules.</para>
    /// <para>Expected outcome: An action of kind cancel order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public static OperationAction Cancel(UnitId unit) => new(OperationActionKind.CancelOrder, unit);

    /// <summary>Makes a hold fire action.</summary>
    /// <remarks>
    /// <para>Purpose: Shorter than the constructor.</para>
    /// <para>When to use: By the step rules.</para>
    /// <para>Expected outcome: An action of kind hold fire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public static OperationAction HoldFire(UnitId unit) => new(OperationActionKind.HoldFire, unit);
}
