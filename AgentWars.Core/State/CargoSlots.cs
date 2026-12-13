using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Units;

namespace AgentWars.Core.State;

/// <summary>The slot limits of ships and air units and the order that cargo sits in.</summary>
/// <remarks>
/// <para>Purpose: Ports the carrier cargo rules of the reference: a ship has 4 slots and an air unit 2, infantry takes 1 and armor 2, and an air unit carries infantry only.</para>
/// <para>When to use: By cargo slot edits, boarding orders, and the client's slot screen.</para>
/// <para>Expected outcome: Pure functions of unit types and IDs.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CargoSlots
{
    /// <summary>The slots of a ship.</summary>
    /// <remarks>
    /// <para>Purpose: Names the limit of a naval carrier.</para>
    /// <para>When to use: By the rules in this class.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int ShipSlots = 4;

    /// <summary>The slots of an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Names the limit of an air carrier.</para>
    /// <para>When to use: By the rules in this class.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int AirSlots = 2;

    /// <summary>The slots that infantry takes.</summary>
    /// <remarks>
    /// <para>Purpose: Names the cost of infantry.</para>
    /// <para>When to use: By <see cref="CostOf"/> and the refusal text.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int InfantryCost = 1;

    /// <summary>The slots that armor takes.</summary>
    /// <remarks>
    /// <para>Purpose: Names the cost of armor.</para>
    /// <para>When to use: By <see cref="CostOf"/> and <see cref="Layout"/>.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int ArmorCost = 2;

    /// <summary>The refusal for a unit that has no cargo slots.</summary>
    /// <remarks>
    /// <para>Purpose: Gives one text to every refusal about a carrier that cannot carry.</para>
    /// <para>When to use: When a boarding names a unit that is not a ship or an air unit.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CannotCarry = "That unit cannot carry land units.";

    /// <summary>Gives the number of cargo slots of a carrier type.</summary>
    /// <remarks>
    /// <para>Purpose: Sizes the slot list of a carrier.</para>
    /// <para>When to use: When laying out or checking cargo.</para>
    /// <para>Expected outcome: 4 for a ship, 2 for an air unit and 0 for any other type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="carrier">The carrier's type.</param>
    public static int CountOf(UnitType carrier) => carrier switch
    {
        UnitType.Naval => ShipSlots,
        UnitType.Air => AirSlots,
        _ => 0,
    };

    /// <summary>Tells whether a carrier type may carry a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: A ship carries infantry and armor, an air unit carries infantry, and nothing else carries.</para>
    /// <para>When to use: When a boarding or a slot edit names a unit.</para>
    /// <para>Expected outcome: True when the unit may ride.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="carrier">The carrier's type.</param>
    /// <param name="unit">The passenger's type.</param>
    public static bool Carries(UnitType carrier, UnitType unit) => carrier switch
    {
        UnitType.Naval => unit is UnitType.Infantry or UnitType.Armor,
        UnitType.Air => unit == UnitType.Infantry,
        _ => false,
    };

    /// <summary>Tells whether a cargo fits in a carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Sums the slot costs and compares them with the slots of the carrier.</para>
    /// <para>When to use: Before a unit boards.</para>
    /// <para>Expected outcome: True when the total cost is at most the slot count.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null cargo.</para>
    /// </remarks>
    /// <param name="carrier">The carrier's type.</param>
    /// <param name="cargo">The types of every passenger, the new one included.</param>
    public static bool Fits(UnitType carrier, IEnumerable<UnitType> cargo)
    {
        ArgumentNullException.ThrowIfNull(cargo);
        return cargo.Sum(CostOf) <= CountOf(carrier);
    }

    /// <summary>Counts the slots that a load of land units takes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>cargoSlotsUsed</c>. Infantry takes one slot and armor two.</para>
    /// <para>When to use: When lift planning counts the ships a force needs.</para>
    /// <para>Expected outcome: The total, with 0 for a type that takes no slot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cargo">The unit types.</param>
    public static int SlotsUsed(IEnumerable<UnitType> cargo)
    {
        ArgumentNullException.ThrowIfNull(cargo);
        return cargo.Sum(CostOf);
    }

    /// <summary>Gives the refusal for a carrier with no room.</summary>
    /// <remarks>
    /// <para>Purpose: Explains the slot limits of the carrier type.</para>
    /// <para>When to use: When <see cref="Fits"/> is false.</para>
    /// <para>Expected outcome: The reference's text for a ship or an air unit, and <see cref="CannotCarry"/> for any other type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="carrier">The carrier's type.</param>
    public static string FullReason(UnitType carrier) => carrier switch
    {
        UnitType.Naval => string.Create(CultureInfo.InvariantCulture, $"That naval unit has no room for it. A naval unit has {ShipSlots} cargo slots: infantry takes {InfantryCost} and armor {ArmorCost}."),
        UnitType.Air => string.Create(CultureInfo.InvariantCulture, $"That air unit has no room for it. An air unit carries up to {AirSlots / InfantryCost} infantry."),
        _ => CannotCarry,
    };

    /// <summary>Puts cargo into slots.</summary>
    /// <remarks>
    /// <para>Purpose: Armor goes first, then infantry, each in text order, and what does not fit is left out. Armor fills two slots.</para>
    /// <para>When to use: To show a carrier's slots, and to find the slot of an edit.</para>
    /// <para>Expected outcome: One entry for each slot of the carrier.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null cargo.</para>
    /// </remarks>
    /// <param name="carrier">The carrier's type.</param>
    /// <param name="cargo">The IDs of the passengers.</param>
    public static ImmutableArray<CargoSlot> Layout(UnitType carrier, IEnumerable<UnitId> cargo)
    {
        ArgumentNullException.ThrowIfNull(cargo);
        var slots = new CargoSlot[CountOf(carrier)];
        int next = 0;
        foreach (UnitId unit in cargo.Where(unit => Carries(carrier, unit.Type)).OrderBy(unit => unit.Type == UnitType.Armor ? 0 : 1).ThenBy(unit => unit.ToString(), StringComparer.Ordinal))
        {
            int cost = CostOf(unit.Type);
            if (next + cost > slots.Length)
            {
                continue;
            }

            slots[next] = new CargoSlot(unit, null);
            if (cost == ArmorCost)
            {
                slots[next + 1] = new CargoSlot(null, unit);
            }

            next += cost;
        }

        return [.. slots];
    }

    /// <summary>Gives the slots that a unit type takes.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry takes 1, armor 2, and nothing else rides.</para>
    /// <para>When to use: By <see cref="Fits"/> and <see cref="Layout"/>.</para>
    /// <para>Expected outcome: The cost, or 0 for a type that cannot ride.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The passenger's type.</param>
    private static int CostOf(UnitType unit) => unit switch
    {
        UnitType.Infantry => InfantryCost,
        UnitType.Armor => ArmorCost,
        _ => 0,
    };
}
