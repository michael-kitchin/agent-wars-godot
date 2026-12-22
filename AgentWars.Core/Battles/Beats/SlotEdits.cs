using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>One change of a cargo slot in a battle.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>SealiftSlotEdit</c> for a stack on a cell of a battle.</para>
/// <para>When to use: As the request of <see cref="SlotEdits.Apply"/>.</para>
/// <para>Expected outcome: A value. A null unit empties the slot.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The cell of the stack.</param>
/// <param name="Carrier">The carrier whose slot changes.</param>
/// <param name="Slot">The slot, from 1.</param>
/// <param name="Unit">The land sub-unit to put in the slot, or null to empty it.</param>
public readonly record struct SlotEdit(HexCell Cell, SubUnitId Carrier, int Slot, SubUnitId? Unit);

/// <summary>The answer to a slot edit.</summary>
/// <remarks>
/// <para>Purpose: A slot edit changes the battle and the roster, or is refused with a reason.</para>
/// <para>When to use: As the result of <see cref="SlotEdits.Apply"/>.</para>
/// <para>Expected outcome: Either a refusal, or the new state and battle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The match state after the edit, or null when refused.</param>
/// <param name="Battle">The battle after the edit, or null when refused.</param>
/// <param name="Refusal">The reason for a refusal, or null.</param>
public sealed record SlotEditResult(MatchState? State, Battle? Battle, string? Refusal);

/// <summary>Changes the cargo of a carrier in a battle, open to every party.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>projectTacticalSealiftSlotChange</c> and the roster sync of <c>applyTacticalSealiftSlotChangeInSession</c>. A slot edit is open to every party, as the strategic slot edit is to every seat.</para>
/// <para>When to use: When a party edits a slot of a stack in a running battle.</para>
/// <para>Expected outcome: The stack of the cell is laid out again, each boarding is checked in order, and the roster follows.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SlotEdits
{
    /// <summary>The refusal for a cell outside the battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: When the edit names a cell that is not in the battle area.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OutsideTheBattle = "That stack is outside the tactical battle footprint.";

    /// <summary>The refusal for a carrier that is not in the stack.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: When the edit names a carrier that the side does not have on the cell.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CarrierNotInStack = "Selected naval unit is not in this stack.";

    /// <summary>The refusal for a debark that the hex does not allow.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text. The reference asked the strategic table about the battle's own cell, which is not a strategic hex, so a ship could never debark in a battle (fixed). The port asks about the hex of the battle, as the boarding check does.</para>
    /// <para>When to use: When a ship's slot is emptied.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string DebarkNotAvailable = "Debark is not available at this location.";

    /// <summary>The refusal for boarding with no valid port.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text. The sea-level wording never applies, because the reference reads the context of the battle cell as unsupported.</para>
    /// <para>When to use: When a ship's slot is filled and the enclosing hex has no port.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NeedsPort = "Embarkation requires a valid port.";

    /// <summary>The refusal for a land unit that is not in the stack.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: When the edit names a land unit that is not an option of the stack.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string LandNotAvailable = "Selected land unit is not available for this stack.";

    /// <summary>Applies a slot edit to the battle and the roster.</summary>
    /// <remarks>
    /// <para>Purpose: The whole of a slot edit in a session.</para>
    /// <para>When to use: When a party edits a slot of a stack.</para>
    /// <para>Expected outcome: Every land unit of the side on the cell is cleared and boarded again in carrier order, each boarding checked. The first refusal ends the edit with no change.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle and the match state.</param>
    /// <param name="side">The side that edits.</param>
    /// <param name="edit">The edit.</param>
    public static SlotEditResult Apply(BattleContext context, Owner side, SlotEdit edit)
    {
        ArgumentNullException.ThrowIfNull(context);
        GameLog.Debug("{0} edits slot {1} of {2} in battle {3}", side, edit.Slot, edit.Carrier, context.Battle.Id);
        if (!context.Area.CellSet.Contains(edit.Cell))
        {
            return Refused(OutsideTheBattle);
        }

        CellCarriers stack = CellCarriers.Of(context.Battle, side, edit.Cell);
        if (stack.Carriers.All(row => row.Carrier.Id != edit.Carrier))
        {
            return Refused(CarrierNotInStack);
        }

        UnitType carrierType = stack.Carriers.First(row => row.Carrier.Id == edit.Carrier).Carrier.Type;
        if (Check(context, side, stack, edit, carrierType) is { } problem)
        {
            return Refused(problem);
        }

        if (CargoRefusal(stack, edit, carrierType) is { } full)
        {
            return Refused(full);
        }

        return Board(context, side, edit.Cell, Cargo(stack, edit, carrierType));
    }

    /// <summary>Checks the edit against the hex and the stack.</summary>
    /// <remarks>
    /// <para>Purpose: The checks of the reference that come before the cargo is laid out again.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: A reason, or null when the edit may go on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle and the match state.</param>
    /// <param name="side">The side that edits.</param>
    /// <param name="stack">The stack.</param>
    /// <param name="edit">The edit.</param>
    /// <param name="carrierType">The type of the carrier.</param>
    private static string? Check(BattleContext context, Owner side, CellCarriers stack, SlotEdit edit, UnitType carrierType)
    {
        bool air = carrierType == UnitType.Air;
        if (edit.Unit is null)
        {
            return !air && !TransportHexes.CanUnload(context.Map, context.State, side, context.Battle.Hex) ? DebarkNotAvailable : null;
        }

        if (!air && !TransportHexes.CanBoard(context.Map, context.State, side, context.Battle.Hex))
        {
            return NeedsPort;
        }

        SubUnit? land = context.Find(edit.Unit.Value);
        UnitType? landType = stack.LandOptions.FirstOrDefault(option => option.Id == edit.Unit)?.Type ?? land?.Type;
        if (air && landType != UnitType.Infantry)
        {
            return "An air unit can carry only infantry.";
        }

        return stack.LandOptions.All(option => option.Id != edit.Unit) ? LandNotAvailable : null;
    }

    /// <summary>Lays the stack out again with the edit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>applySealiftSlotEdit</c>.</para>
    /// <para>When to use: By <see cref="Apply"/>, after the hex checks passed.</para>
    /// <para>Expected outcome: The new cargo of each carrier in slot order. Call it only when <see cref="CargoRefusal"/> found nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stack">The stack.</param>
    /// <param name="edit">The edit.</param>
    /// <param name="carrierType">The type of the carrier.</param>
    private static ImmutableArray<(SubUnit Carrier, ImmutableArray<SubUnitId> Cargo)> Cargo(CellCarriers stack, SlotEdit edit, UnitType carrierType)
    {
        Dictionary<SubUnitId, UnitType> types = stack.LandOptions.ToDictionary(option => option.Id, option => option.Type);
        Dictionary<SubUnitId, List<SubUnitId>> next = stack.Carriers.ToDictionary(row => row.Carrier.Id, row => row.Cargo.Where(id => id != edit.Unit).ToList());
        SubUnitId? replaced = Occupant(stack, edit, carrierType, types);
        List<SubUnitId> target = [.. next[edit.Carrier].Where(id => id != replaced)];
        if (edit.Unit is { } unit)
        {
            target.Add(unit);
        }

        next[edit.Carrier] = target;
        return CellCarriers.Normalize([.. stack.Carriers.Select(row => row.Carrier)], next, types);
    }

    /// <summary>Gives the reason the edit cannot lay out the cargo, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the slot, cover, carrying and capacity checks of the reference in order.</para>
    /// <para>When to use: By <see cref="Apply"/> and <see cref="Cargo"/>.</para>
    /// <para>Expected outcome: The reason of the first check that fails.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stack">The stack.</param>
    /// <param name="edit">The edit.</param>
    /// <param name="carrierType">The type of the carrier.</param>
    private static string? CargoRefusal(CellCarriers stack, SlotEdit edit, UnitType carrierType)
    {
        int slots = CargoSlots.CountOf(carrierType);
        if (edit.Slot < 1 || edit.Slot > slots)
        {
            return $"That carrier has only {slots} cargo slots.";
        }

        Dictionary<SubUnitId, UnitType> types = stack.LandOptions.ToDictionary(option => option.Id, option => option.Type);
        ImmutableArray<SubUnitId> current = stack.Carriers.First(row => row.Carrier.Id == edit.Carrier).Cargo;
        if (Positions(carrierType, current, types)[edit.Slot - 1].CoveredBy is not null)
        {
            return "That slot is filled by the armor in the slot before it.";
        }

        if (edit.Unit is { } unit && !CargoSlots.Carries(carrierType, types.GetValueOrDefault(unit)))
        {
            return "An air unit can carry only infantry.";
        }

        SubUnitId? replaced = Occupant(stack, edit, carrierType, types);
        IEnumerable<SubUnitId> kept = current.Where(id => id != edit.Unit && id != replaced);
        bool full = edit.Unit is { } added && CargoSlots.SlotsUsed(kept.Append(added).Select(id => types.GetValueOrDefault(id))) > slots;
        return full ? CargoSlots.FullReason(carrierType) : null;
    }

    /// <summary>Finds the unit that sits in the edited slot.</summary>
    /// <remarks>
    /// <para>Purpose: A new unit replaces the one in its slot.</para>
    /// <para>When to use: By the cargo checks and the new layout.</para>
    /// <para>Expected outcome: The unit that holds the slot, or null when it is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stack">The stack.</param>
    /// <param name="edit">The edit.</param>
    /// <param name="carrierType">The type of the carrier.</param>
    /// <param name="types">The types of the land options.</param>
    private static SubUnitId? Occupant(CellCarriers stack, SlotEdit edit, UnitType carrierType, Dictionary<SubUnitId, UnitType> types) =>
        Positions(carrierType, stack.Carriers.First(row => row.Carrier.Id == edit.Carrier).Cargo, types)[edit.Slot - 1].Unit;

    /// <summary>Lists the slots of a carrier with the unit in each and the unit that covers it.</summary>
    /// <remarks>
    /// <para>Purpose: Armor takes two slots, and the second one is covered.</para>
    /// <para>When to use: By the cargo checks.</para>
    /// <para>Expected outcome: One row for each slot of the carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="carrierType">The type of the carrier.</param>
    /// <param name="cargo">The cargo in slot order.</param>
    /// <param name="types">The types of the land options.</param>
    private static (SubUnitId? Unit, SubUnitId? CoveredBy)[] Positions(UnitType carrierType, ImmutableArray<SubUnitId> cargo, Dictionary<SubUnitId, UnitType> types)
    {
        var slots = new (SubUnitId? Unit, SubUnitId? CoveredBy)[CargoSlots.CountOf(carrierType)];
        int next = 0;
        foreach (SubUnitId id in CellCarriers.Layout(carrierType, cargo, types))
        {
            int cost = CargoSlots.SlotsUsed([types[id]]);
            slots[next] = (id, null);
            if (cost == 2)
            {
                slots[next + 1] = (null, id);
            }

            next += cost;
        }

        return slots;
    }

    /// <summary>Clears the stack and boards the new cargo one order at a time.</summary>
    /// <remarks>
    /// <para>Purpose: The second half of the reference's projection: clear the side's land units on the cell, then check and apply each boarding in carrier order.</para>
    /// <para>When to use: By <see cref="Apply"/> after the cargo was laid out.</para>
    /// <para>Expected outcome: The new battle and roster, or the reason of the first refused boarding.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The battle and the match state.</param>
    /// <param name="side">The side that edits.</param>
    /// <param name="cell">The cell of the stack.</param>
    /// <param name="cargo">The cargo of each carrier.</param>
    private static SlotEditResult Board(BattleContext context, Owner side, HexCell cell, ImmutableArray<(SubUnit Carrier, ImmutableArray<SubUnitId> Cargo)> cargo)
    {
        Battle acc = context.Battle with
        {
            SubUnits = [.. context.Battle.SubUnits.Select(unit => unit.Cell == cell && unit.Owner == side && unit.Type is UnitType.Infantry or UnitType.Armor ? unit with { EmbarkedOn = null } : unit)],
        };
        List<BeatEmbark> pairs = [];
        foreach ((SubUnit carrier, ImmutableArray<SubUnitId> units) in cargo.OrderBy(row => row.Carrier.Id.ToString(), ReferenceOrder.Comparer))
        {
            pairs.AddRange(units.Select(unit => new BeatEmbark(unit, carrier.Id)));
        }

        foreach (BeatEmbark pair in pairs)
        {
            // A unit that was aboard the same carrier before the edit stays aboard, because a hex that only allows unloading (a wetland) must not turn the other unit out.
            BattleCheck check = context.Find(pair.Unit)?.EmbarkedOn == pair.Carrier ? BattleCheck.Valid : EmbarkChecks.Validate(context with { Battle = acc }, side, pair);
            if (!check.IsValid)
            {
                return Refused(check.Reason ?? string.Empty);
            }

            acc = BoardingPhase.Apply(acc, [pair], side);
        }

        acc = acc with { SubUnits = EmbarkedCargo.Sync(acc.SubUnits) };
        MatchState synced = BoardingPersistence.Sync(context.State, acc, (side, cell), pairs);
        return new SlotEditResult(synced, acc, null);
    }

    /// <summary>Makes a refused answer.</summary>
    /// <remarks>
    /// <para>Purpose: One place builds the refusal.</para>
    /// <para>When to use: By every refusal of <see cref="Apply"/>.</para>
    /// <para>Expected outcome: A result with no state and no battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The reason.</param>
    private static SlotEditResult Refused(string reason) => new(null, null, reason);
}
