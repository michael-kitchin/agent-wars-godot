namespace AgentWars.Presentation.Board;

/// <summary>The cracks of one layer of a piece.</summary>
/// <remarks>
/// <para>Purpose: What the client draws on one disk.</para>
/// <para>When to use: Inside a <see cref="PileDamage"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Layer">The layer, 0 at the bottom.</param>
/// <param name="Level">Light or heavy.</param>
/// <param name="Pattern">Which fixed pattern.</param>
/// <param name="TurnDegrees">How far the pattern is turned about the axis.</param>
/// <param name="SlipX">How far the disk sits to the side along X.</param>
/// <param name="SlipZ">The same along Z.</param>
public readonly record struct LayerDamage(int Layer, CrackLevel Level, int Pattern, double TurnDegrees, double SlipX, double SlipZ);
