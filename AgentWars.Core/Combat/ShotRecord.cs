using AgentWars.Core.Geometry;
using AgentWars.Core.State;

namespace AgentWars.Core.Combat;

/// <summary>One line of ranged fire, recorded for the playback.</summary>
/// <remarks>
/// <para>Purpose: Writes down which hex fired at which, as the reference draws one line for each pair of hexes.</para>
/// <para>When to use: In the combat ledger, filled by <see cref="RangedFire"/>.</para>
/// <para>Expected outcome: An immutable value. For return fire, <c>To</c> is the attacker's hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Owner">The firing owner.</param>
/// <param name="From">The firing hex.</param>
/// <param name="To">The hex that was hit.</param>
/// <param name="FromAir">Whether only air units fired, because that line is dashed.</param>
/// <param name="IsReturnFire">Whether this is return fire.</param>
internal sealed record ShotRecord(Owner Owner, HexCell From, HexCell To, bool FromAir, bool IsReturnFire);
