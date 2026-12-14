using System.Text.Json.Nodes;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Briefings.Units;

/// <summary>Tells whether a standing order walks a unit away from its nearest enemy.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>standingMarchReceding.ts</c>. A march or a defend order that takes the unit farther from the nearest observed enemy needs the commander's eye.</para>
/// <para>When to use: By the unit rules, the status table and the attention flags.</para>
/// <para>Expected outcome: Pure functions of an assessment.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StandingMarchReceding
{
    /// <summary>Reports whether the order's next step ends farther from the nearest enemy.</summary>
    /// <remarks>
    /// <para>Purpose: A march judges its destination. A defend order on its way judges its next step, and an air unit's order is never judged.</para>
    /// <para>When to use: By the rules that ask whether a unit needs action.</para>
    /// <para>Expected outcome: True when the step is strictly farther than the unit is now, by the hop distance with a path fallback. False when any hex is missing or unmeasurable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="assessment">The unit's assessment.</param>
    public static bool Recedes(UnitAssessment assessment)
    {
        ArgumentNullException.ThrowIfNull(assessment);
        JsonObject? order = assessment.Order;
        if (order is null || assessment.Codes.TryCell(UnitAssessment.Text(assessment.Unit, "position")) is not { } unit
            || assessment.Codes.TryCell(UnitAssessment.Text(assessment.NearestEnemy, "position")) is not { } enemy)
        {
            return false;
        }

        string type = OrderType(order);
        if (type == "march")
        {
            return assessment.Codes.TryCell(UnitAssessment.Text(order, "destination")) is { } destination && Farther(unit, destination, enemy);
        }

        if (type != "defend" || UnitAssessment.Text(order, "status") != "en_route" || assessment.Type == "air")
        {
            return false;
        }

        return assessment.Codes.TryCell(UnitAssessment.Text(order, "nextMoveHex")) is { } step && step != unit && Farther(unit, step, enemy);
    }

    /// <summary>Reads the type of an order.</summary>
    /// <remarks>
    /// <para>Purpose: The order object names its type in <c>type</c>, and older rows in <c>orderType</c>.</para>
    /// <para>When to use: By the receding rule and the attention flags.</para>
    /// <para>Expected outcome: The type text, or an empty text for no order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="order">The order, or null.</param>
    public static string OrderType(JsonObject? order) => UnitAssessment.Text(order, "type") ?? UnitAssessment.Text(order, "orderType") ?? string.Empty;

    /// <summary>Writes the attention line for an order that recedes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>recedingOrderAttentionText</c>.</para>
    /// <para>When to use: By the attention flags.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit's ID.</param>
    /// <param name="enemy">The nearest enemy's ID.</param>
    /// <param name="orderType">The order's type.</param>
    public static string AttentionText(string unit, string enemy, string orderType) => orderType == "defend"
        ? $"{unit} defend order walks it back to its post, away from the nearest enemy ({enemy}) — override it this turn or assign defend on its current hex."
        : $"{unit} standing march recedes from the nearest enemy ({enemy}) — override it this turn.";

    /// <summary>Compares the two hop distances to the enemy.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>marchStepRecedesFromEnemy</c>.</para>
    /// <para>When to use: By <see cref="Recedes"/>.</para>
    /// <para>Expected outcome: True when the step is farther from the enemy than the unit is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit's hex.</param>
    /// <param name="step">The hex of the destination or next step.</param>
    /// <param name="enemy">The nearest enemy's hex.</param>
    private static bool Farther(HexCell unit, HexCell step, HexCell enemy) =>
        HexRange.Distance(unit, enemy) is { } here && HexRange.Distance(step, enemy) is { } there && there > here;
}
