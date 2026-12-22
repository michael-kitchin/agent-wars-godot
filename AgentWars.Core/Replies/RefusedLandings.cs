using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>A unit that a reply row took off its carrier.</summary>
/// <remarks>
/// <para>Purpose: Remembers which unit left which carrier while the rows were read, so that the unit can be put back when its move is refused.</para>
/// <para>When to use: Noted by the row application for a move row and a disembark row of a strategic reply.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit that left.</param>
/// <param name="Carrier">The carrier it left.</param>
public readonly record struct UnitLanding(UnitId Unit, UnitId Carrier);

/// <summary>Puts a unit back on its carrier when its move was refused.</summary>
/// <remarks>
/// <para>Purpose: The row application takes a unit off its carrier as it reads a move or disembark row, so that the later rows and checks see it ashore. A unit leaves for good only when a move for it is accepted or turned into a march, or when it is held on a hex where unloading is legal. Any other unit goes back aboard. The reference left it in the water beside its ship.</para>
/// <para>When to use: Once, at the end of the move checks of a strategic reply, because a refused row can be followed by an accepted row for the same unit. Boarding rows are only collected while the reply is read and are judged when the turn resolves, and operations are applied later than the orders, so nothing else in the reply can fill the slot or move the carrier.</para>
/// <para>Expected outcome: The workspace's state has each such unit aboard its carrier again. No new rule: a boarding row for the unit, or for another unit of the same ship, follows the existing rules when the turn resolves.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class RefusedLandings
{
    /// <summary>Puts the units whose moves failed back on their carriers.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: After the loop of the move checks.</para>
    /// <para>Expected outcome: Units without an accepted move that are not held at a hex where they may unload are aboard again, when their carrier is still in the same hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="landings">The units the rows took off their carriers.</param>
    /// <param name="accepted">The moves that passed their checks, or were turned into the first step of a march.</param>
    /// <param name="rows">Every merged move row, as written, so that a unit already on its hex can be found.</param>
    public static void Restore(ConsultWorkspace workspace, ImmutableArray<UnitLanding> landings, IEnumerable<UnitMove> accepted, IEnumerable<UnitCellRow> rows)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(accepted);
        ArgumentNullException.ThrowIfNull(rows);
        if (landings.IsDefaultOrEmpty)
        {
            return;
        }

        HashSet<UnitId> moving = [.. accepted.Select(move => move.Unit)];
        List<UnitCellRow> written = [.. rows];
        foreach (UnitLanding landing in landings.Where(row => !moving.Contains(row.Unit)))
        {
            MatchUnit? aboard = workspace.View.State.Units.FirstOrDefault(unit => unit.Id == landing.Unit);
            if (aboard is null || HeldWhereItMayUnload(workspace, aboard, written))
            {
                continue;
            }

            workspace.TryApply(state => state.Units.Any(unit => unit.Id == landing.Carrier && unit.Cell == aboard.Cell)
                ? state with { Units = [.. state.Units.Select(unit => unit.Id == landing.Unit ? unit with { Carrier = landing.Carrier } : unit)] }
                : state);
        }
    }

    /// <summary>Tells whether a unit was held on its own hex, where it may unload.</summary>
    /// <remarks>
    /// <para>Purpose: A move row to the hex where the unit stands is held, and the unit stays ashore only where unloading is legal, by the rule that the plan of an engine commander follows.</para>
    /// <para>When to use: By <see cref="Restore"/>.</para>
    /// <para>Expected outcome: True when a row names the unit's own hex and unloading is legal there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="aboard">The unit in the state from the start of the consultation, where it is still aboard.</param>
    /// <param name="rows">The merged move rows.</param>
    private static bool HeldWhereItMayUnload(ConsultWorkspace workspace, MatchUnit aboard, List<UnitCellRow> rows) =>
        rows.Any(row => string.Equals(row.Unit, aboard.Id.ToString(), StringComparison.Ordinal) && row.Cell == aboard.Cell)
        && AshoreRules.UnloadsWhereItStands(workspace.Map, workspace.View.State, aboard);
}
