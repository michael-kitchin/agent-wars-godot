using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>What happens to an air sub-unit that is ordered to ferry.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>'move' | 'stay' | 'destroy'</c> of <c>tacticalFerryApplyOutcome</c>.</para>
/// <para>When to use: When the ferry phase of a beat is played.</para>
/// <para>Expected outcome: One value for each order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum FerryOutcome
{
    /// <summary>The unit and its cargo fly to the destination.</summary>
    /// <remarks>
    /// <para>Purpose: The destination is in the battle, has an intact airport and is not fortified against the mover.</para>
    /// <para>When to use: Read from <see cref="FerryAirportRules.ApplyOutcome"/>.</para>
    /// <para>Expected outcome: The unit moves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Move,

    /// <summary>The unit stays where it is.</summary>
    /// <remarks>
    /// <para>Purpose: The destination is not legal, but the origin airport is still intact.</para>
    /// <para>When to use: Read from <see cref="FerryAirportRules.ApplyOutcome"/>.</para>
    /// <para>Expected outcome: Nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Stay,

    /// <summary>The unit and its cargo are lost.</summary>
    /// <remarks>
    /// <para>Purpose: The destination is not legal and the origin airport is gone, so the aircraft has nowhere to land.</para>
    /// <para>When to use: Read from <see cref="FerryAirportRules.ApplyOutcome"/>.</para>
    /// <para>Expected outcome: The unit is removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Destroy,
}

/// <summary>The airport rules of a ferry flight inside a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>tacticalFerryAirportGuards.ts</c>: both ends need an intact airport, and a cell fortified by another side cannot be flown to.</para>
/// <para>When to use: When a ferry order is checked, previewed or played.</para>
/// <para>Expected outcome: Pure functions of the battle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class FerryAirportRules
{
    /// <summary>The text shown for a destination that is fortified by another side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>FORTIFIED_CELL_BLOCKED_REASON</c>.</para>
    /// <para>When to use: When a march, a ferry or a drop is refused for a fortified cell.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FortifiedCellBlocked = "Enemy fortifications block that cell. Destroy them with fire first.";

    /// <summary>The text shown when the cell to take off from has no intact airport.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's origin refusal.</para>
    /// <para>When to use: When a ferry is refused.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OriginNotIntact = "Origin airport is not intact";

    /// <summary>The text shown when the cell to land on has no intact airport.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's destination refusal.</para>
    /// <para>When to use: When a ferry is refused.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string DestinationNotIntact = "Destination airport is not intact";

    /// <summary>Tells whether a cell has an airport that is not rubble.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalCellHasIntactAirport</c>: rubble outranks the airport flag.</para>
    /// <para>When to use: By every ferry rule.</para>
    /// <para>Expected outcome: True for an airport cell that is not rubble.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="cell">The cell.</param>
    public static bool HasIntactAirport(Battle battle, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(battle);
        return !battle.Rubble.Contains(cell) && battle.Airports.Contains(cell);
    }

    /// <summary>Gives the reason a ferry between two cells is not allowed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalFerryAirportRejectionReason</c>, in its order: fortified destination, origin, destination.</para>
    /// <para>When to use: When a ferry order is checked.</para>
    /// <para>Expected outcome: The reason, or null when the ferry is allowed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="origin">The cell the unit is on.</param>
    /// <param name="destination">The cell it is ordered to.</param>
    /// <param name="mover">The side that orders it.</param>
    public static string? RejectionReason(Battle battle, HexCell origin, HexCell destination, Owner mover)
    {
        ArgumentNullException.ThrowIfNull(battle);
        GameLog.Trace("Checking the airports of a ferry for {0}", mover);
        if (MarchSet.BlockedByFortification(battle, destination, mover))
        {
            return FortifiedCellBlocked;
        }

        if (!HasIntactAirport(battle, origin))
        {
            return OriginNotIntact;
        }

        return HasIntactAirport(battle, destination) ? null : DestinationNotIntact;
    }

    /// <summary>Decides what a ferry order does when it is played.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalFerryApplyOutcome</c>: a legal destination moves the unit, a lost origin destroys it and anything else leaves it.</para>
    /// <para>When to use: When the ferry phase is played.</para>
    /// <para>Expected outcome: One outcome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="cells">The cells of the battle area.</param>
    /// <param name="origin">The cell the unit is on.</param>
    /// <param name="destination">The cell it is ordered to.</param>
    /// <param name="mover">The side that orders it.</param>
    public static FerryOutcome ApplyOutcome(Battle battle, IReadOnlyCollection<HexCell> cells, HexCell origin, HexCell destination, Owner mover)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(cells);
        bool legal = cells.Contains(destination) && HasIntactAirport(battle, destination) && !MarchSet.BlockedByFortification(battle, destination, mover);
        if (legal)
        {
            return FerryOutcome.Move;
        }

        return HasIntactAirport(battle, origin) ? FerryOutcome.Stay : FerryOutcome.Destroy;
    }

    /// <summary>Lists the cells an air unit may ferry to.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>collectTacticalLegalFerryDestinationHexes</c>: every other cell of the battle with an intact airport that is not fortified against the mover.</para>
    /// <para>When to use: When a human picks a destination, or a tool lists them.</para>
    /// <para>Expected outcome: The cells in the battle's order. Empty when the origin has no intact airport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="cells">The cells of the battle area.</param>
    /// <param name="origin">The cell the unit is on.</param>
    /// <param name="mover">The side that orders it.</param>
    public static ImmutableArray<HexCell> LegalDestinations(Battle battle, IEnumerable<HexCell> cells, HexCell origin, Owner mover)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(cells);
        if (!HasIntactAirport(battle, origin))
        {
            return [];
        }

        return [.. cells.Where(cell => cell != origin && HasIntactAirport(battle, cell) && !MarchSet.BlockedByFortification(battle, cell, mover))];
    }

    /// <summary>Checks a ferry order of one or more units to one cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>validateTacticalGroupFerryTarget</c>: the destination must be in the battle, and every unit must belong to the side, be an air unit and pass the airport rules. The first failure wins, and names the unit.</para>
    /// <para>When to use: When a seat orders a ferry.</para>
    /// <para>Expected outcome: A valid check, or the refusal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="cells">The cells of the battle area.</param>
    /// <param name="units">The units ordered.</param>
    /// <param name="destination">The cell they are ordered to.</param>
    /// <param name="attacker">The side that orders them.</param>
    public static BattleCheck ValidateGroup(Battle battle, IReadOnlyCollection<HexCell> cells, IEnumerable<SubUnitId> units, HexCell destination, Owner attacker)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(units);
        if (!cells.Contains(destination))
        {
            return BattleCheck.Invalid("Destination is outside the tactical battle.");
        }

        foreach (SubUnitId id in units)
        {
            string label = BattleLabels.Of(id);
            SubUnit? unit = battle.SubUnits.FirstOrDefault(candidate => candidate.Id == id);
            if (unit is null || unit.Owner != attacker)
            {
                return BattleCheck.Invalid($"{label}: Unit not in tactical battle.");
            }

            if (unit.Type != UnitType.Air)
            {
                return BattleCheck.Invalid($"{label}: Only air units can ferry.");
            }

            if (RejectionReason(battle, unit.Cell, destination, attacker) is { } reason)
            {
                return BattleCheck.Invalid($"{label}: {reason}");
            }
        }

        return BattleCheck.Valid;
    }
}
