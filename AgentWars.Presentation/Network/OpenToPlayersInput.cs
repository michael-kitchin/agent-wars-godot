namespace AgentWars.Presentation.Network;

/// <summary>What the Open to players dialog holds.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="OpenToPlayersModel"/>.</para>
/// <para>When to use: Built by the dialog each time a field or the door changes, and by hand in a test.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Port">The port, as typed.</param>
/// <param name="Password">The password, as typed. It is only measured here.</param>
/// <param name="Phase">The state of the door.</param>
/// <param name="Addresses">The computer's own addresses, as <c>OwnAddresses</c> gives them, with no lookup of a public one.</param>
/// <param name="ThisComputerOnly">Whether the launch option limits the door to this computer, so that no other address can reach it.</param>
/// <param name="Warning">The connection warning, passed in as a string.</param>
/// <param name="FailureText">The sentence of a failure that is not a busy port, or null.</param>
public sealed record OpenToPlayersInput(string Port, string Password, OpenToPlayersPhase Phase, IReadOnlyList<string> Addresses, bool ThisComputerOnly, string Warning, string? FailureText);
