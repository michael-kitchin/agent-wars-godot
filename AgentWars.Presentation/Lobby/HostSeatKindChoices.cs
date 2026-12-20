using System.Collections.Immutable;

namespace AgentWars.Presentation.Lobby;

/// <summary>One button that changes what a seat is.</summary>
/// <remarks>
/// <para>Purpose: Pairs the words on the button with the kind the seat becomes.</para>
/// <para>When to use: In <see cref="HostSeatKindChoices.For"/>.</para>
/// <para>Expected outcome: A label and a target.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Label">The button's words.</param>
/// <param name="Becomes">The kind the seat becomes.</param>
public sealed record SeatKindChoice(string Label, LobbySeatKindInput Becomes);

/// <summary>Says which kinds a seat of the host's lobby can be changed to.</summary>
/// <remarks>
/// <para>Purpose: The host player opens, closes and hands seats to AI commanders. A saved match's seats can only be given to the AI, and no seat changes to the kind it already is.</para>
/// <para>When to use: When the host's lobby draws a seat row that <see cref="LobbySeatControls.CanChangeKind"/> allows.</para>
/// <para>Expected outcome: The buttons for that seat, in a fixed order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HostSeatKindChoices
{
    /// <summary>Lists the buttons of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for the seat row's buttons.</para>
    /// <para>When to use: For each seat row of the host's lobby.</para>
    /// <para>Expected outcome: A human seat can go to AI or closed, an AI seat to human or closed, and a closed seat to human or AI. A saved match only offers AI, for a human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">What the seat is now.</param>
    /// <param name="loaded">Whether the lobby is a saved match's.</param>
    public static ImmutableArray<SeatKindChoice> For(LobbySeatKindInput kind, bool loaded)
    {
        if (loaded)
        {
            return kind == LobbySeatKindInput.Human ? [new SeatKindChoice("Give to AI", LobbySeatKindInput.Ai)] : [];
        }

        return kind switch
        {
            LobbySeatKindInput.Human => [new SeatKindChoice("Make AI", LobbySeatKindInput.Ai), new SeatKindChoice("Close", LobbySeatKindInput.Closed)],
            LobbySeatKindInput.Ai => [new SeatKindChoice("Make human", LobbySeatKindInput.Human), new SeatKindChoice("Close", LobbySeatKindInput.Closed)],
            _ => [new SeatKindChoice("Open for a player", LobbySeatKindInput.Human), new SeatKindChoice("Make AI", LobbySeatKindInput.Ai)],
        };
    }
}
