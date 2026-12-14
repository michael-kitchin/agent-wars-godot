using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>What the list of air operation candidates needs.</summary>
/// <remarks>
/// <para>Purpose: Ports the argument object of <c>listAirOperationCandidates</c>.</para>
/// <para>When to use: Built for each consultation that lists operations.</para>
/// <para>Expected outcome: A value that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The commander's view.</param>
/// <param name="Terrain">The lift terrain of the units that count.</param>
/// <param name="Active">The operations that run now.</param>
/// <param name="ProtectedUnitIds">The units a lift must leave alone.</param>
/// <param name="OnlyObjective">The only city to list, or null for the table.</param>
public sealed record AirCandidateInput(
    CommanderView View,
    LiftTerrain Terrain,
    ImmutableArray<Operation> Active,
    IReadOnlySet<UnitId> ProtectedUnitIds,
    HexCell? OnlyObjective);
