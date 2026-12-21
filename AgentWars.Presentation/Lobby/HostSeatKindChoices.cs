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

    /// <summary>Lists what the kind drop-down of a seat row offers, or nothing when its controls change no kind.</summary>
    /// <remarks>
    /// <para>Purpose: The row's two kind controls, the swap of a new match and the hand-over to the AI of a saved match, show the same drop-down, so the table asks one place whether a row has it.</para>
    /// <para>When to use: For each seat row of the host's lobby.</para>
    /// <para>Expected outcome: The drop-down's items when the row may change its kind or hand the seat to the AI, and an empty list otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="controls">What the row allows.</param>
    /// <param name="kind">The seat's kind now.</param>
    /// <param name="loaded">Whether the lobby is that of a saved match.</param>
    public static ImmutableArray<SeatKindChoice> ForRow(LobbySeatControls controls, LobbySeatKindInput kind, bool loaded) =>
        controls.CanChangeKind || controls.CanHandToAi ? Items(kind, loaded) : [];

    /// <summary>Lists what a seat's kind drop-down offers, the seat's own kind first.</summary>
    /// <remarks>
    /// <para>Purpose: The seat table shows the kind as a drop-down in the row, as the mockup does, where the buttons that stood under the row broke the table.</para>
    /// <para>When to use: For a seat that the host player may change.</para>
    /// <para>Expected outcome: The current kind, then each kind it may become. A saved match offers only Human and Give to AI for a human seat, and the current kind alone for the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The seat's kind now.</param>
    /// <param name="loaded">Whether the lobby is that of a saved match.</param>
    public static ImmutableArray<SeatKindChoice> Items(LobbySeatKindInput kind, bool loaded)
    {
        string own = kind switch
        {
            LobbySeatKindInput.Ai => "AI",
            LobbySeatKindInput.Closed => "Closed",
            _ => "Human",
        };
        return [new SeatKindChoice(own, kind), .. For(kind, loaded).Select(choice => choice.Becomes switch
        {
            LobbySeatKindInput.Ai => new SeatKindChoice(loaded ? "Give to AI" : "AI", choice.Becomes),
            LobbySeatKindInput.Closed => new SeatKindChoice("Closed", choice.Becomes),
            _ => new SeatKindChoice("Human", choice.Becomes),
        })];
    }
}
