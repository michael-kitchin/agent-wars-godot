using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;

namespace AgentWars.Godot.Play;

/// <summary>What one AI seat started the match with, for the Commanders tab to edit.</summary>
/// <remarks>
/// <para>Purpose: Carries a seat's choices and its key from the new-game screen to the match, so a commander's popover shows and changes them. The key stays in this process.</para>
/// <para>When to use: One for each AI seat of a match started from the new-game screen.</para>
/// <para>Expected outcome: An immutable value. A match started with <c>match=</c> has none, and its seats start with no choices.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Choice">The choices of the seat.</param>
/// <param name="Key">The seat's key, or null.</param>
internal sealed record CommanderSeed(SeatId Seat, CommanderChoice Choice, ApiKey? Key);
