using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>What a cargo edit in a battle comes to.</summary>
/// <remarks>
/// <para>Purpose: Tells the screen either the refusal text, or the request to send and the units whose marches end.</para>
/// <para>When to use: Returned by <see cref="BattleCargo.Check"/>.</para>
/// <para>Expected outcome: A refusal has no edit. An accepted edit has no refusal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Refusal">The text of the refusal, or null.</param>
/// <param name="Edit">The edit to send, or null when refused.</param>
/// <param name="Moved">The sub-units whose position in a stack changed, so their marches no longer fit.</param>
public sealed record BattleCargoPlan(string? Refusal, SlotEdit? Edit, ImmutableHashSet<SubUnitId> Moved);

/// <summary>Checks a cargo edit of a battle before it is sent.</summary>
/// <remarks>
/// <para>Purpose: Boarding and unloading in a battle go to the host at once and never with a beat's orders, because a boarding refused after fire leaves side effects. The client runs the core's edit to warn early.</para>
/// <para>When to use: When the player changes a slot of a carrier in a battle's stack callout.</para>
/// <para>Expected outcome: The core's refusal text, or the edit and the units that it moved.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleCargo
{
    /// <summary>Checks one slot edit.</summary>
    /// <param name="planning">The battle as the rules see it.</param>
    /// <param name="cell">The cell of the carrier's stack.</param>
    /// <param name="carrier">The carrier.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="unit">The unit for the slot, or null to empty it.</param>
    public static BattleCargoPlan Check(BattlePlanning planning, HexCell cell, SubUnitId carrier, int slot, SubUnitId? unit)
    {
        ArgumentNullException.ThrowIfNull(planning);
        var edit = new SlotEdit(cell, carrier, slot, unit);
        SlotEditResult result = SlotEdits.Apply(planning.Context, planning.Player, edit);
        if (result.Refusal is { } refusal || result.Battle is not { } after)
        {
            return new BattleCargoPlan(result.Refusal ?? "The cargo edit was refused.", null, []);
        }

        HashSet<SubUnitId> moved = [carrier];
        foreach (SubUnit row in after.SubUnits)
        {
            if (planning.Find(row.Id) is { } before && (before.EmbarkedOn != row.EmbarkedOn || before.Cell != row.Cell))
            {
                moved.Add(row.Id);
            }
        }

        return new BattleCargoPlan(null, edit, [.. moved]);
    }
}
