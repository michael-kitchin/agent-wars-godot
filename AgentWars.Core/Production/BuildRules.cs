using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;

namespace AgentWars.Core.Production;

/// <summary>What a hex can build and what it costs.</summary>
/// <remarks>
/// <para>Purpose: Answers which items a hex offers from its current infrastructure, what each item costs on the map being played, and whether a hex is buildable for a seat.</para>
/// <para>When to use: By the queue edits, the production pass and the hire rules.</para>
/// <para>Expected outcome: Values that follow the reference's production rules. The cost of an item is read from the map being played, and only the credits that a Credits item pays use the global map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BuildRules
{
    /// <summary>The fewest entries of one kind that a queue line can hold.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a line from being empty.</para>
    /// <para>When to use: When a queue is set.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MinEntryCount = 1;

    /// <summary>The most that a queue line can hold.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one line from holding a huge count.</para>
    /// <para>When to use: When a queue is set.</para>
    /// <para>Expected outcome: 99.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxEntryCount = 99;

    /// <summary>The cost of a unit on a map in a match.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the cost from the rules of the map being played and adjusts it for step losses.</para>
    /// <para>When to use: By production and by the hire rules.</para>
    /// <para>Expected outcome: The cost in production points or credits.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a unit type.</para>
    /// </remarks>
    /// <param name="rules">The rules of the map.</param>
    /// <param name="settings">The options of the match.</param>
    /// <param name="type">The unit type.</param>
    public static int UnitCost(MapRules rules, MatchSettings settings, UnitType type)
    {
        ArgumentNullException.ThrowIfNull(rules);
        int cost = type switch
        {
            UnitType.Infantry => rules.InfantryCost,
            UnitType.Armor => rules.ArmorCost,
            UnitType.Naval => rules.NavalCost,
            UnitType.Air => rules.AirCost,
            UnitType.Missile => rules.MissileCost,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Not a unit type."),
        };
        return StrengthPrices.Adjusted(settings, type, cost);
    }

    /// <summary>The fewest urban cells that a hex needs to build a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the minimum from the rules of the map being played. Infantry needs one cell, and a missile needs the advanced minimum.</para>
    /// <para>When to use: By the list of available items and by the hire rules.</para>
    /// <para>Expected outcome: The minimum number of urban cells.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a unit type.</para>
    /// </remarks>
    /// <param name="rules">The rules of the map.</param>
    /// <param name="type">The unit type.</param>
    public static int MinimumUrbanCells(MapRules rules, UnitType type)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return type switch
        {
            UnitType.Infantry => 1,
            UnitType.Armor => rules.ArmorMinUrbanCells,
            UnitType.Naval => rules.NavalMinUrbanCells,
            UnitType.Air => rules.AirMinUrbanCells,
            UnitType.Missile => rules.AdvancedMinUrbanCells,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Not a unit type."),
        };
    }

    /// <summary>The cost of one queue item on a map.</summary>
    /// <remarks>
    /// <para>Purpose: A fortification and a Credits item each cost as much as infantry on the map being played. Step losses do not change their price.</para>
    /// <para>When to use: By the production pass.</para>
    /// <para>Expected outcome: The cost in production points.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a queue item.</para>
    /// </remarks>
    /// <param name="rules">The rules of the map.</param>
    /// <param name="settings">The options of the match.</param>
    /// <param name="item">The queue item.</param>
    public static int ItemCost(MapRules rules, MatchSettings settings, QueueItem item)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return UnitTypeOf(item) is { } type ? UnitCost(rules, settings, type) : rules.InfantryCost;
    }

    /// <summary>The credits that one Credits item pays.</summary>
    /// <remarks>
    /// <para>Purpose: The reference pays the infantry cost of the global map on every map, while the item itself costs the infantry cost of the map being played. The two are kept apart on purpose.</para>
    /// <para>When to use: By the production pass.</para>
    /// <para>Expected outcome: The global infantry cost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static int CreditsPerItem => MapCatalog.Global.Rules.InfantryCost;

    /// <summary>The unit type that a queue item builds.</summary>
    /// <remarks>
    /// <para>Purpose: Tells unit items from fortifications and credits.</para>
    /// <para>When to use: By the production pass.</para>
    /// <para>Expected outcome: The unit type, or null for a fortification or a Credits item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The queue item.</param>
    public static UnitType? UnitTypeOf(QueueItem item) => item switch
    {
        QueueItem.Infantry => UnitType.Infantry,
        QueueItem.Armor => UnitType.Armor,
        QueueItem.Naval => UnitType.Naval,
        QueueItem.Air => UnitType.Air,
        QueueItem.Missile => UnitType.Missile,
        _ => null,
    };

    /// <summary>The reference's name of a queue item.</summary>
    /// <remarks>
    /// <para>Purpose: Refusal texts name an item the way the reference does.</para>
    /// <para>When to use: When a text names an item.</para>
    /// <para>Expected outcome: A lower-case name such as <c>infantry</c> or <c>credits</c>.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a queue item.</para>
    /// </remarks>
    /// <param name="item">The queue item.</param>
    public static string ItemName(QueueItem item) => item switch
    {
        QueueItem.Infantry => "infantry",
        QueueItem.Armor => "armor",
        QueueItem.Naval => "naval",
        QueueItem.Air => "air",
        QueueItem.Missile => "missile",
        QueueItem.Fortification => "fortification",
        QueueItem.Credits => "credits",
        _ => throw new ArgumentOutOfRangeException(nameof(item), item, "Not a queue item."),
    };

    /// <summary>Lists what a hex can build now.</summary>
    /// <remarks>
    /// <para>Purpose: A neutral border hex and a hex with no urban cells offer nothing. Otherwise units come first in unit order, filtered by the urban cells, seaports, airports and sea access that each needs, then a fortification when a city cell is intact, then Credits.</para>
    /// <para>When to use: By the queue edits and the production pass.</para>
    /// <para>Expected outcome: The items in that order, empty when the hex builds nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="hex">The strategic hex.</param>
    public static ImmutableArray<QueueItem> AvailableItems(GameMap map, MatchState state, HexCell hex)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Listing what {0} can build", hex);
        if (!map.Hexes.TryGetValue(hex, out StrategicHex? strategic) || strategic.Role == HexRole.NeutralBorder)
        {
            return [];
        }

        HexInfrastructure infra = state.Infrastructure.GetValueOrDefault(hex);
        if (infra.UrbanCells <= 0)
        {
            return [];
        }

        int intactCityCells = Fortifications.FortifiedCount(state, hex) + Fortifications.FortifiableCells(map, state, hex).Length;
        return ItemsFor(map.Profile.Rules, infra, strategic.HasSeaAccess, intactCityCells);
    }

    /// <summary>Lists the items that a hex with the given counts can build.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the item rules between the edit check and the pruning of a queue after damage, which treats sea access as present.</para>
    /// <para>When to use: By <see cref="AvailableItems"/> and the queue pruning.</para>
    /// <para>Expected outcome: The unit items the counts allow, a fortification when an intact city cell is left, and credits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rules">The map's rules.</param>
    /// <param name="infra">The hex's current counts.</param>
    /// <param name="hasSeaAccess">Whether a ship can leave the hex's seaport.</param>
    /// <param name="intactCityCells">The fortified cells plus the cells that can still be fortified.</param>
    internal static ImmutableArray<QueueItem> ItemsFor(MapRules rules, HexInfrastructure infra, bool hasSeaAccess, int intactCityCells)
    {
        bool seaAccess = infra.Seaports > 0 && hasSeaAccess;
        ImmutableArray<QueueItem>.Builder items = ImmutableArray.CreateBuilder<QueueItem>();
        foreach (QueueItem item in new[] { QueueItem.Infantry, QueueItem.Armor, QueueItem.Naval, QueueItem.Air, QueueItem.Missile })
        {
            if (CanBuildUnit(rules, UnitTypeOf(item) ?? UnitType.Infantry, infra, seaAccess))
            {
                items.Add(item);
            }
        }

        if (intactCityCells > 0)
        {
            items.Add(QueueItem.Fortification);
        }

        items.Add(QueueItem.Credits);
        return items.ToImmutable();
    }

    /// <summary>Tells whether a hex has the infrastructure for a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the urban cells, the seaport and its sea access for a ship, and the airport for aircraft.</para>
    /// <para>When to use: By <see cref="AvailableItems"/>.</para>
    /// <para>Expected outcome: True when the unit can be built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rules">The rules of the map.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="infra">The infrastructure of the hex.</param>
    /// <param name="seaAccess">Whether the hex has a seaport and sea access.</param>
    private static bool CanBuildUnit(MapRules rules, UnitType type, HexInfrastructure infra, bool seaAccess) => type switch
    {
        _ when infra.UrbanCells < MinimumUrbanCells(rules, type) => false,
        UnitType.Naval => infra.Seaports >= 1 && seaAccess,
        UnitType.Air => infra.Airports > 0,
        _ => true,
    };

    /// <summary>Tells whether a hex has a seaport and no sea access.</summary>
    /// <remarks>
    /// <para>Purpose: Ships cannot be built at such a seaport, and a ship that was queued before stays queued.</para>
    /// <para>When to use: By the queue edits.</para>
    /// <para>Expected outcome: True when the hex has a seaport and no water or coast within one step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="hex">The strategic hex.</param>
    public static bool NavalBlockedBySeaAccess(GameMap map, MatchState state, HexCell hex)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Checking the sea access of {0}", hex);
        return state.Infrastructure.GetValueOrDefault(hex).Seaports > 0 && map.Hexes.TryGetValue(hex, out StrategicHex? strategic) && !strategic.HasSeaAccess;
    }

    /// <summary>Tells whether a hex is buildable for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: A hex is buildable when it is in the seat's home, holds one of the seat's units or has a fortified cell.</para>
    /// <para>When to use: By the production pass and the views.</para>
    /// <para>Expected outcome: True when the seat may produce on the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="hex">The strategic hex.</param>
    public static bool IsBuildable(MatchState state, SeatId seat, HexCell hex)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Checking whether {0} is buildable for {1}", hex, seat);
        MatchSeat? found = state.Seats.FirstOrDefault(candidate => candidate.Id == seat);
        return (found is not null && found.Home.Hexes.Contains(hex))
            || state.Units.Any(unit => unit.Cell == hex && unit.Owner == Owner.Of(seat))
            || Fortifications.FortifiedCount(state, hex) > 0;
    }
}
