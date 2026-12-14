using System.Globalization;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Combat;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>The checks a model's move and ranged rows pass before the host sees them.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>validateAiOrder</c> and <c>validateAiRangedOrder</c>. They word some refusals differently from the checks the host runs, and the model reads these words in its next prompt, so they stay as the reference has them.</para>
/// <para>When to use: By <see cref="ReplyOrders"/>, once for each move and ranged row.</para>
/// <para>Expected outcome: Null when the row is fine, else the reason.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class AiOrderChecks
{
    /// <summary>The refusal text for a move to the hex the unit already holds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's word for a move whose destination equals the unit's hex. <see cref="ReplyOrders"/> also uses it, so the word lives in one place.</para>
    /// <para>When to use: When a move row names the unit's own hex.</para>
    /// <para>Expected outcome: The text <c>already arrived</c>, which the model reads in its next prompt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AlreadyArrived = "already arrived";

    /// <summary>The refusal text for an order that names another side's unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's exact wording, which the model reads back in its next prompt.</para>
    /// <para>When to use: When a move or ranged row names a unit the ordering seat does not own.</para>
    /// <para>Expected outcome: The sentence that a commander can order only its own side's units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotOwn = "A commander can order only its own side's units";

    /// <summary>The refusal text for a move row that names a missile.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's exact wording. A missile flies only in a strike, so a move order for one is always refused.</para>
    /// <para>When to use: When a move row names a unit of the missile type.</para>
    /// <para>Expected outcome: The sentence that missiles cannot move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MissileCannotMove = "Missiles cannot move.";

    /// <summary>The refusal text for a move whose distance cannot be measured or reached.</summary>
    /// <remarks>
    /// <para>Purpose: The reference measures a move with the straight grid distance only. When that has no answer it gives this word, and <see cref="ReplyOrders"/> compares against it to treat an unreachable standing-order step as a hold.</para>
    /// <para>When to use: When the grid distance between the unit and the destination is unknown and the one-turn list does not hold the destination.</para>
    /// <para>Expected outcome: The text <c>Invalid distance</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string InvalidDistance = "Invalid distance";

    /// <summary>Gets the name a unit text goes by in a reason.</summary>
    /// <remarks>
    /// <para>Purpose: The reference names a unit by its display label, and a text that is no unit by itself.</para>
    /// <para>When to use: In every reason that names a unit.</para>
    /// <para>Expected outcome: The label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match as the consultation sees it.</param>
    /// <param name="unit">The unit text.</param>
    public static string Label(MatchState state, string unit) =>
        state.Units.FirstOrDefault(candidate => string.Equals(candidate.Id.ToString(), unit, StringComparison.Ordinal)) is { } found ? UnitLabels.Of(found.Id, found.DisplayOrder) : unit;

    /// <summary>Checks one move row.</summary>
    /// <remarks>
    /// <para>Purpose: Words refusals as the reference does. A unit aboard a ship is checked as if it had landed, because a move order from the ship's hex is the way to land it.</para>
    /// <para>When to use: For each move after the rows are applied.</para>
    /// <para>Expected outcome: Null when valid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match as the consultation sees it.</param>
    /// <param name="seat">The ordering seat.</param>
    /// <param name="unitText">The unit as written.</param>
    /// <param name="to">The destination.</param>
    public static string? Move(GameMap map, MatchState state, SeatId seat, string unitText, HexCell to)
    {
        MatchUnit? unit = state.Units.FirstOrDefault(candidate => string.Equals(candidate.Id.ToString(), unitText, StringComparison.Ordinal));
        if (unit is null)
        {
            return $"Unit not found: {Label(state, unitText)}";
        }

        if (unit.Owner != Owner.Of(seat))
        {
            return NotOwn;
        }

        if (unit.Type == UnitType.Missile)
        {
            return MissileCannotMove;
        }

        if (unit.Cell == to)
        {
            return AlreadyArrived;
        }

        if (!map.Hexes.ContainsKey(to))
        {
            return MoveRules.DestinationOffMap;
        }

        MatchState probe = unit.Carrier is null ? state : state with { Units = [.. state.Units.Select(candidate => candidate.Id == unit.Id ? candidate with { Carrier = null } : candidate)] };
        int? span = HexLines.Distance(unit.Cell, to);
        if (unit.Type == UnitType.Air)
        {
            int reach = MovementPace.Of(map, state).RangeOf(unit);
            return span is not { } known ? InvalidDistance : known > reach ? string.Create(CultureInfo.InvariantCulture, $"air can move at most {reach} hex(es)") : null;
        }

        string? refusal = MoveRules.Check(map, probe, seat, new UnitMove(unit.Id, to));
        if (string.Equals(refusal, MoveRules.NavalSeaportEgress, StringComparison.Ordinal))
        {
            // The reference's check for AI rows has one text for every ship that cannot reach the hex. Only the check for a human's order names the seaport.
            refusal = MoveRules.NavalDestination;
        }

        if (span is null)
        {
            // The reference measures with the straight grid distance only. When that has no answer, it accepts a destination its one-turn list holds, and refuses the rest.
            return refusal is null ? null : InvalidDistance;
        }

        return refusal;
    }

    /// <summary>Checks one ranged row against what the commander can see.</summary>
    /// <remarks>
    /// <para>Purpose: A target hex needs an enemy the commander can see, or a fortification it knows of.</para>
    /// <para>When to use: For each merged ranged attack.</para>
    /// <para>Expected outcome: Null when valid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view at the start of the consultation.</param>
    /// <param name="state">The match as the consultation sees it.</param>
    /// <param name="seat">The ordering seat.</param>
    /// <param name="unitText">The unit as written.</param>
    /// <param name="target">The target hex.</param>
    public static string? Ranged(CommanderView view, MatchState state, SeatId seat, string unitText, HexCell target)
    {
        MatchUnit? unit = state.Units.FirstOrDefault(candidate => string.Equals(candidate.Id.ToString(), unitText, StringComparison.Ordinal));
        if (unit is null)
        {
            return $"Unit not found: {Label(state, unitText)}";
        }

        if (unit.Owner != Owner.Of(seat))
        {
            return NotOwn;
        }

        int range = CombatValues.WeaponRange(unit.Type);
        string type = unit.Type.ToString().ToLowerInvariant();
        if (range < 1)
        {
            return $"{type} has no ranged attack";
        }

        if (!view.Map.Hexes.ContainsKey(target))
        {
            return "Target not on map";
        }

        int? span = HexLines.Distance(unit.Cell, target);
        if (span is { } known && known > range)
        {
            return "Target out of range";
        }

        if (span is null && !HexRange.IsWithin(unit.Cell, target, range))
        {
            return InvalidDistance;
        }

        bool enemy = view.Units.Any(other => other.Cell == target && other.Owner != unit.Owner);
        return enemy || OrderTargets.EnemyFortified(state, view.Perspective, unit.Owner, target) ? null : "Target hex has no enemy";
    }
}
