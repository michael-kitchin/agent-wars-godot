using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Lines;

/// <summary>A border pack, decoded.</summary>
/// <remarks>
/// <para>Purpose: Holds the four groups in the reader's order.</para>
/// <para>When to use: Returned by <see cref="VectorPackReader"/>.</para>
/// <para>Expected outcome: Four groups.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="QuantumDeg">The size of one stored step in degrees.</param>
/// <param name="Groups">The groups: <c>country</c>, <c>country_disputed</c>, <c>state</c>, <c>state_disputed</c>.</param>
public sealed record BorderPack(double QuantumDeg, ImmutableArray<BorderGroup> Groups);
