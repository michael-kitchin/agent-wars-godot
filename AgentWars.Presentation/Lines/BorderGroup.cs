using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Lines;

/// <summary>One group of a border pack, decoded.</summary>
/// <remarks>
/// <para>Purpose: The levels of detail of one kind of border.</para>
/// <para>When to use: Read from <see cref="BorderPack"/>.</para>
/// <para>Expected outcome: No levels for a group the pack leaves out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The group's id.</param>
/// <param name="Lods">The levels, finest last.</param>
public sealed record BorderGroup(string Id, ImmutableArray<BorderLod> Lods);
