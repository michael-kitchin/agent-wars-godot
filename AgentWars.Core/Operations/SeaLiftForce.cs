using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;

namespace AgentWars.Core.Operations;

/// <summary>The units and ships of a sea lift</summary>
/// <remarks>
/// <para>Purpose: Ports <c>SeaLiftForce</c>.</para>
/// <para>When to use: Made by <see cref="SeaOperationCandidates"/> and read by the launch.</para>
/// <para>Expected outcome: A value that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Port">The port the force musters at.</param>
/// <param name="Units">The ground units, in the order they board.</param>
/// <param name="Ships">The ships that carry them.</param>
/// <param name="TotalSteps">The land steps of all the units to the port.</param>
/// <param name="MusterTurns">The turns until the farthest unit and the slowest ship reach the port.</param>
public sealed record SeaLiftForce(
    HexCell Port,
    ImmutableArray<MatchUnit> Units,
    ImmutableArray<MatchUnit> Ships,
    int TotalSteps,
    int MusterTurns);
