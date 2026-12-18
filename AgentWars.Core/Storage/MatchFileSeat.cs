using AgentWars.Core.Seats;

namespace AgentWars.Core.Storage;

/// <summary>One seat of a match file's header.</summary>
/// <remarks>
/// <para>Purpose: Names what a load must know of a seat before the map is loaded: who it is, what kind it is, who leads it and whether it is still in the match.</para>
/// <para>When to use: In <see cref="MatchFileHeader.Seats"/>.</para>
/// <para>Expected outcome: Values as they were stored. A model ID never holds a key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The seat's ID.</param>
/// <param name="Kind">Whether a person or an AI commander holds the seat.</param>
/// <param name="Code">The seat's side code.</param>
/// <param name="Nickname">The seat's nickname, or null.</param>
/// <param name="ModelId">The model that leads an AI seat, or null.</param>
/// <param name="IsActive">Whether the seat is still in the match.</param>
/// <param name="WasHuman">Whether a person held the seat before it became an AI seat.</param>
public sealed record MatchFileSeat(SeatId Id, SeatKind Kind, SideCode Code, string? Nickname, string? ModelId, bool IsActive, bool WasHuman);
