using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;

namespace AgentWars.Core.Mercenaries;

/// <summary>Prices and limits of mercenaries.</summary>
/// <remarks>
/// <para>Purpose: Upkeep and fees use the global map's unit costs on every map, as the reference does. Capacity and minimum city cells use the map being played.</para>
/// <para>When to use: By payroll, hire orders and the hire rules.</para>
/// <para>Expected outcome: The same upkeep numbers on every map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MercenaryPrices
{
    /// <summary>The divisor that turns a price into one turn of upkeep.</summary>
    /// <remarks>
    /// <para>Purpose: Makes upkeep a quarter of the price, rounded up.</para>
    /// <para>When to use: By <see cref="Upkeep"/>.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int UpkeepDivisor = 4;

    /// <summary>The rehire fee in turns of upkeep.</summary>
    /// <remarks>
    /// <para>Purpose: A raise costs one turn of upkeep and a rehire costs two.</para>
    /// <para>When to use: By <see cref="Fee"/>.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int RehireMultiplier = 2;

    /// <summary>The smallest count that a raise order may hold.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds the count of a hire order.</para>
    /// <para>When to use: By hire orders.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MinCount = 1;

    /// <summary>The largest count that a raise order may hold.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds the count of a hire order.</para>
    /// <para>When to use: By hire orders.</para>
    /// <para>Expected outcome: 99.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxCount = 99;

    /// <summary>Tells whether a unit type may be raised or rehired.</summary>
    /// <remarks>
    /// <para>Purpose: Missiles are never hired.</para>
    /// <para>When to use: Before pricing or ordering a unit.</para>
    /// <para>Expected outcome: True for infantry, armor, naval and air.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static bool IsHireable(UnitType type) => type is UnitType.Infantry or UnitType.Armor or UnitType.Naval or UnitType.Air;

    /// <summary>Gives the global price that upkeep is based on.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the cost from the global map's rules, whatever map is played.</para>
    /// <para>When to use: By <see cref="Upkeep"/>.</para>
    /// <para>Expected outcome: The unit's global cost.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> when the type cannot be hired.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="type">The unit type.</param>
    public static int ReferenceCost(MatchSettings settings, UnitType type)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(IsHireable(type), false);
        return BuildRules.UnitCost(MapCatalog.Global.Rules, settings, type);
    }

    /// <summary>Gives one turn of upkeep.</summary>
    /// <remarks>
    /// <para>Purpose: A quarter of the global cost, rounded up. An advanced unit pays twice when the tech bonus is on.</para>
    /// <para>When to use: By payroll and by the fee.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> when the type cannot be hired.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="advanced">Whether the unit counts as advanced under the tech bonus.</param>
    public static int Upkeep(MatchSettings settings, UnitType type, bool advanced)
    {
        GameLog.Trace("Pricing the upkeep of {0}", type);
        int cost = ReferenceCost(settings, type) * (advanced ? 2 : 1);
        return (cost + UpkeepDivisor - 1) / UpkeepDivisor;
    }

    /// <summary>Gives the fee of a hire order for one unit.</summary>
    /// <remarks>
    /// <para>Purpose: One upkeep for a raise, two for a rehire.</para>
    /// <para>When to use: When an order is placed.</para>
    /// <para>Expected outcome: The fee.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind of order.</param>
    /// <param name="upkeep">One turn of upkeep.</param>
    public static int Fee(HireKind kind, int upkeep) => kind == HireKind.Rehire ? upkeep * RehireMultiplier : upkeep;

    /// <summary>Gives the units' worth of production that a hex can raise in a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Twice the urban cells, three times with step losses, and nothing on the neutral border.</para>
    /// <para>When to use: By the hire rules.</para>
    /// <para>Expected outcome: A non-negative number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="urbanCells">The hex's urban cells now.</param>
    /// <param name="neutralBorder">Whether the hex is on the neutral border.</param>
    public static int RaiseCapacity(MatchSettings settings, int urbanCells, bool neutralBorder) => neutralBorder ? 0 : Math.Max(0, urbanCells) * StrengthPrices.RaiseCapacityMultiplier(settings);
}
