using System.Collections.Immutable;
using AgentWars.Core.Orders;
using AgentWars.Core.Units;
using AgentWars.Presentation.Orders;

namespace AgentWars.Godot.Play;

/// <summary>The selection and the aim, as the tips read them.</summary>
/// <remarks>
/// <para>Purpose: The order tips depend on the selected units, the aim mode and the air strike's target, and nothing else of the map input.</para>
/// <para>When to use: Given to <see cref="HexTips"/> as a function that reads the map input.</para>
/// <para>Expected outcome: A copy of the three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Selection">The selected units.</param>
/// <param name="Aim">The aim mode.</param>
/// <param name="Strike">What an air strike aims at.</param>
internal readonly record struct OrderAiming(ImmutableArray<UnitId> Selection, AimMode Aim, StrikeTarget Strike);
