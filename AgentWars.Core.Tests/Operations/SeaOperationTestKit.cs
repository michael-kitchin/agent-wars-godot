using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;
using static AgentWars.Core.Tests.Operations.StepScene;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Builds the sea operations that the sea operation advance tests start from.</summary>
/// <remarks>
/// <para>Purpose: Shares the transit operation builder between the advance, stall and cancel test classes.</para>
/// <para>When to use: Imported with <c>using static</c> by those classes.</para>
/// <para>Expected outcome: Operations the step functions advance.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SeaOperationTestKit
{
    /// <summary>Makes a sea operation in its transit phase.</summary>
    /// <remarks>
    /// <para>Purpose: Every transit case starts from an operation that is sailing to a landing.</para>
    /// <para>When to use: Called to build the operation that the step advances.</para>
    /// <para>Expected outcome: A transit operation with the landing and phase turn given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The names of the ground units.</param>
    /// <param name="ships">The names of the ships.</param>
    /// <param name="landing">The landing hex's name.</param>
    /// <param name="phaseTurn">The turn the phase started.</param>
    internal static Operation Transit(string[] units, string[] ships, string landing = Beach, int phaseTurn = 1) =>
        Operation(OperationPhase.Transit, units, ships) with { Landing = Hex(landing), PhaseTurn = phaseTurn };
}
