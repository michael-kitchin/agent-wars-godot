using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>The order checks for boarding a carrier in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>validateTacticalHumanEmbarkOrder</c> and <c>validateTacticalOpponentEmbarkOrder</c>. A ship takes land units at a port or on a coast, and an air unit takes infantry on its own cell. The two paths differ only in the side they require and in its refusal text, and the kind of the seat picks the path.</para>
/// <para>When to use: When a seat orders a boarding in a battle.</para>
/// <para>Expected outcome: Pure functions of the battle and the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class EmbarkChecks
{
    /// <summary>The refusal when a human boards units that are not its own.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's human wording.</para>
    /// <para>When to use: When a boarding order is refused.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotYourUnits = "Embark orders must target your own units";

    /// <summary>The refusal when an AI boards units that are not its own.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's opponent wording.</para>
    /// <para>When to use: When a boarding order is refused.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotOpponentUnits = "Embark orders must target opponent units";

    /// <summary>Checks a boarding order of a side.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the human or the AI path from the kind of the side, then applies the shared rules in the reference's order: both units found, both owned, the carrier's kind, the land unit's kind, the same cell, not already aboard elsewhere, a port or coast for a ship, and room aboard.</para>
    /// <para>When to use: For every boarding order of every side.</para>
    /// <para>Expected outcome: A valid check, or the refusal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle with its match, cells and terrain.</param>
    /// <param name="side">The side that gave the order.</param>
    /// <param name="order">The order.</param>
    public static BattleCheck Validate(BattleContext context, Owner side, BeatEmbark order)
    {
        ArgumentNullException.ThrowIfNull(context);
        GameLog.Trace("Checking the boarding of {0} on {1}", order.Unit, order.Carrier);
        bool human = context.State.IsHuman(side);
        SubUnit? land = context.Find(order.Unit);
        if (land is null || context.Find(order.Carrier) is not { } carrier)
        {
            return BattleCheck.Invalid($"Embark units not found on tactical snapshot ({(land is null ? order.Unit.ToString() : BattleLabels.Of(order.Unit))} / {(context.Find(order.Carrier) is null ? order.Carrier.ToString() : BattleLabels.Of(order.Carrier))})");
        }

        Owner party = human ? side : land.Owner;
        bool ownedByParty = land.Owner == party && carrier.Owner == party && (human || (!context.State.IsHuman(land.Owner) && land.Owner != Owner.Neutral));
        if (!ownedByParty)
        {
            return BattleCheck.Invalid(human ? NotYourUnits : NotOpponentUnits);
        }

        IEnumerable<UnitType> Aboard() => context.Battle.SubUnits.Where(unit => unit.EmbarkedOn == order.Carrier).Select(unit => unit.Type);
        if (carrier.Type == UnitType.Air)
        {
            return AirBoarding(land, carrier, Aboard());
        }

        if (!EnterCosts.IsLand(land.Type) || land.Type == UnitType.Air || carrier.Type != UnitType.Naval)
        {
            return BattleCheck.Invalid("Embark requires infantry or armor and a naval carrier");
        }

        if (land.Cell != carrier.Cell)
        {
            return BattleCheck.Invalid("Embark requires co-located land and naval units");
        }

        if (land.EmbarkedOn == order.Carrier)
        {
            return BattleCheck.Valid;
        }

        if (land.EmbarkedOn is not null)
        {
            return BattleCheck.Invalid("Land unit already embarked on a different carrier");
        }

        if (!TransportHexes.CanBoard(context.Map, context.State, party, context.Battle.Hex))
        {
            return BattleCheck.Invalid("Embarkation requires a valid port or coastal stack");
        }

        return CargoSlots.Fits(UnitType.Naval, Aboard().Append(land.Type)) ? BattleCheck.Valid : BattleCheck.Invalid(CargoSlots.FullReason(UnitType.Naval));
    }

    /// <summary>Checks boarding an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: The air branch of the reference's check: only infantry, on the carrier's cell, not already aboard another carrier, and with room.</para>
    /// <para>When to use: By <see cref="Validate"/> only.</para>
    /// <para>Expected outcome: A valid check, or the refusal text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="land">The land sub-unit.</param>
    /// <param name="carrier">The air sub-unit.</param>
    /// <param name="aboard">The types already aboard the carrier.</param>
    private static BattleCheck AirBoarding(SubUnit land, SubUnit carrier, IEnumerable<UnitType> aboard)
    {
        if (land.Type != UnitType.Infantry)
        {
            return BattleCheck.Invalid("An air unit can carry only infantry.");
        }

        if (land.Cell != carrier.Cell)
        {
            return BattleCheck.Invalid("Embark requires co-located land and air units");
        }

        if (land.EmbarkedOn == carrier.Id)
        {
            return BattleCheck.Valid;
        }

        if (land.EmbarkedOn is not null)
        {
            return BattleCheck.Invalid("Land unit already embarked on a different carrier");
        }

        return CargoSlots.Fits(UnitType.Air, aboard.Append(land.Type)) ? BattleCheck.Valid : BattleCheck.Invalid(CargoSlots.FullReason(UnitType.Air));
    }
}
