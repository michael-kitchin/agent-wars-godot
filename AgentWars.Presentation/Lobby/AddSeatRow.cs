namespace AgentWars.Presentation.Lobby;

/// <summary>The Add a seat control under the seat table.</summary>
/// <remarks>
/// <para>Purpose: Says whether the host player may open one more seat, which seat that is, and what the button reads.</para>
/// <para>When to use: Built by <see cref="HostLobbyModel.Of"/>; the screen shows it to the host player only.</para>
/// <para>Expected outcome: An immutable record. The button opens the closed seat as a human seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Label">The button's text, which names the map's most seats when it is known.</param>
/// <param name="Enabled">Whether a closed seat is left and the map takes another side.</param>
/// <param name="Seat">The number of the seat that opens, or 0 for none.</param>
public sealed record AddSeatRow(string Label, bool Enabled, int Seat);
