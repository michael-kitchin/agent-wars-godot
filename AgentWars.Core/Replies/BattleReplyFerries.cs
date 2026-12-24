using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>Checks the ferry rows of a final reply to a battle consultation.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>validateTacticalOpponentFerryOrder</c>, which reads the unit from the plan state and the airports from the projected battle, apart from the other steps of <see cref="BattleReplyOrders"/>.</para>
/// <para>When to use: By <see cref="BattleReplyOrders"/> for each ferry row of the seat's own units.</para>
/// <para>Expected outcome: The reason a ferry is refused, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BattleReplyFerries
{
    /// <summary>Says why a ferry is refused.</summary>
    /// <remarks>
    /// <para>Purpose: A computer-led air unit may ferry to a hex of the battle area that the airport rules allow from where it stands.</para>
    /// <para>When to use: After the moves of the reply were checked, so that the plan and the projection hold them.</para>
    /// <para>Expected outcome: Null when the ferry may go, otherwise the reason in the reference's words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The consultation's match state, which says which owners are human.</param>
    /// <param name="planned">The battle with the reply's valid moves applied to the plan state. Its battle area is the battle's own.</param>
    /// <param name="projected">The battle as projected after the reply's valid marches.</param>
    /// <param name="unit">The ferrying unit.</param>
    /// <param name="destination">Where it goes.</param>
    public static string? Refusal(MatchState state, BattleContext planned, BattleContext projected, SubUnitId unit, HexCell destination)
    {
        if (planned.Find(unit) is not { } air)
        {
            return $"Unit not found: {BattleLabels.Of(unit)}";
        }

        if (state.IsHuman(air.Owner) || air.Owner == Owner.Neutral)
        {
            return "Only opponent units can ferry in tactical AI flow";
        }

        if (air.Type != UnitType.Air)
        {
            return "Only air units can ferry";
        }

        return !planned.Cells.Contains(destination) ? "Destination not on tactical map" : FerryAirportRules.RejectionReason(projected.Battle, air.Cell, destination, air.Owner);
    }
}
