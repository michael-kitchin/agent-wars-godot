namespace AgentWars.Presentation.Network;

/// <summary>What the join screen holds.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="JoinModel"/>: the three fields, the connection's stage, a refusal that is on show, and the warning text.</para>
/// <para>When to use: Built by the screen each time a field or the stage changes, and by hand in a test.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The player's name, as typed.</param>
/// <param name="Address">The host's address, as typed.</param>
/// <param name="Password">The password, as typed. It is only measured here, and never copied into a text.</param>
/// <param name="Phase">The stage of the connection.</param>
/// <param name="Refusal">The sentence of the last refusal or failure, or null. The connection's own sentences are passed in as they are.</param>
/// <param name="Attempt">The attempt number while <see cref="JoinPhase.Reconnecting"/>.</param>
/// <param name="Warning">The connection warning, passed in as a string because this project cannot see the host's.</param>
public sealed record JoinInput(string Name, string Address, string Password, JoinPhase Phase, string? Refusal, int Attempt, string Warning);
