namespace AgentWars.Godot.Play;

/// <summary>What a match between computers needs from the computer that starts it.</summary>
/// <remarks>
/// <para>Purpose: The host's launch limit and the stand-in that only the host's computer knows, carried to the match screen.</para>
/// <para>When to use: Given to <see cref="PlayedMatch"/> by the launch code. Null in solo play.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ThisComputerOnly">Whether the host's door listens on this computer only.</param>
/// <param name="StandIn">Describes the stand-in commander that this computer set up, or null when none is.</param>
internal sealed record NetworkPlay(bool ThisComputerOnly, Func<string?> StandIn);
