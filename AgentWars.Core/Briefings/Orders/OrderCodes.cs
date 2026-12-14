using AgentWars.Core.Geometry;

namespace AgentWars.Core.Briefings.Orders;

/// <summary>Writes the code of a hex for an order table.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>h3ToBriefingHexDisplay</c>: a hex that has no code on this map shows as a dash instead of failing the prompt.</para>
/// <para>When to use: By the standing order and campaign order tables.</para>
/// <para>Expected outcome: A static method.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OrderCodes
{
    /// <summary>Gives the code of a hex, or a dash.</summary>
    /// <remarks>
    /// <para>Purpose: The code lookup throws for a hex the map does not hold.</para>
    /// <para>When to use: By the order tables.</para>
    /// <para>Expected outcome: Two characters, or a dash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="codes">The map's codes.</param>
    /// <param name="cell">The hex.</param>
    public static string Of(MapCodes codes, HexCell cell)
    {
        try
        {
            return codes.Code(cell);
        }
        catch (InvalidOperationException)
        {
            return "—";
        }
    }
}
