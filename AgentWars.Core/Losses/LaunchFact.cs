using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>A missile that was launched.</summary>
/// <remarks>
/// <para>Purpose: What the reference keeps of a missile launch for the loss notes: the missile, who fired it, where it struck and the air units it destroyed.</para>
/// <para>When to use: By the loss notes of a commander.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The missile.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="Target">The hex it struck.</param>
/// <param name="DestroyedAir">The air units destroyed at the airport it hit.</param>
internal sealed record LaunchFact(UnitId Unit, Owner Owner, HexCell Target, ImmutableArray<UnitId> DestroyedAir);
