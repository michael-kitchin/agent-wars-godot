using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>One row of <c>productionOrders</c> after it is read.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>ProductionOrder</c> of <c>productionOrders.ts</c>: a build queue, a mercenary raise, a rehire or a dismissal.</para>
/// <para>When to use: Read from <see cref="ParsedReply.Production"/>.</para>
/// <para>Expected outcome: One of the nested records.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public abstract record ProductionEntry
{
    /// <summary>Sets the build queue of a hex.</summary>
    /// <param name="Hex">The cell of the hex.</param>
    /// <param name="Item">The item name: a unit type, <c>fortification</c> or <c>credits</c>.</param>
    /// <param name="Count">The count from 1 to 99.</param>
    public sealed record BuildOrder(HexCell Hex, string Item, int Count) : ProductionEntry;

    /// <summary>Raises mercenaries in a hex.</summary>
    /// <param name="Hex">The cell of the hex.</param>
    /// <param name="Type">The unit type.</param>
    /// <param name="Count">The count from 1 to 99.</param>
    public sealed record RaiseMercenaries(HexCell Hex, UnitType Type, int Count) : ProductionEntry;

    /// <summary>Rehires a neutral mercenary.</summary>
    /// <param name="Unit">The unit ID as written.</param>
    public sealed record Rehire(string Unit) : ProductionEntry;

    /// <summary>Dismisses a mercenary.</summary>
    /// <param name="Unit">The unit ID as written.</param>
    public sealed record Dismiss(string Unit) : ProductionEntry;
}
