using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Selection;

/// <summary>The result of a click on a build marker.</summary>
/// <remarks>
/// <para>Purpose: Says what to open or close, which hexes are selected now, which hex's queue seeds a new template, and which hex just joined a template.</para>
/// <para>When to use: Returned by <see cref="BuildSelection.Click"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">What to do.</param>
/// <param name="Anchor">The hex whose popup opens, or null to close.</param>
/// <param name="Hexes">The selected hexes after the click.</param>
/// <param name="Seed">The hex whose queue becomes the template when a second hex joins, or null.</param>
/// <param name="Joined">The hex that joined a template of two or more, or null.</param>
public sealed record BuildStep(BuildStepKind Kind, HexCell? Anchor, ImmutableArray<HexCell> Hexes, HexCell? Seed, HexCell? Joined);
