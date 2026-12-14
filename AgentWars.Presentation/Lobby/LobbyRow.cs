using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Lobby;

/// <summary>One side of the new-game screen.</summary>
/// <remarks>
/// <para>Purpose: A row has a number (which gives the numbered seat flag), a Human or AI kind, and a home region.</para>
/// <para>When to use: Listed by <see cref="LobbyModel.Rows"/>.</para>
/// <para>Expected outcome: An immutable value. The first row is the human unless Observe only is ticked.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Number">The seat number from 1.</param>
/// <param name="Kind">Human or AI.</param>
/// <param name="HomeId">The ID of the chosen home, or null when none is chosen.</param>
public sealed record LobbyRow(int Number, SeatKind Kind, string? HomeId);
