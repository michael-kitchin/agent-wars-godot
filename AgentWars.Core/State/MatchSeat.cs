using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.Maps;

namespace AgentWars.Core.State;

/// <summary>A seat of a match.</summary>
/// <remarks>
/// <para>Purpose: Holds the seat's kind, side code, home, doctrine and knockout state. Every seat is a peer, human or AI.</para>
/// <para>When to use: In the match state.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The seat ID.</param>
/// <param name="Kind">Whether a person or a commander plays the seat.</param>
/// <param name="Code">The side code that unit IDs and prompts use.</param>
/// <param name="Home">The home region.</param>
/// <param name="Doctrine">The doctrine of an AI seat, or null for a human seat.</param>
public sealed record MatchSeat(SeatId Id, SeatKind Kind, SideCode Code, HomeRegion Home, SeatDoctrine? Doctrine)
{
    /// <summary>The nickname that the player chose.</summary>
    /// <remarks>
    /// <para>Purpose: A seat with no chosen name stores none. The default text belongs to display and prompts.</para>
    /// <para>When to use: When showing the seat.</para>
    /// <para>Expected outcome: The cleaned name, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Nickname { get; init; }

    /// <summary>How the seat was knocked out.</summary>
    /// <remarks>
    /// <para>Purpose: Set when a knockout is applied.</para>
    /// <para>When to use: By <see cref="IsActive"/> and the outcome rules.</para>
    /// <para>Expected outcome: Null while the seat is active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatKnockout? Knockout { get; init; }

    /// <summary>The seat's final place.</summary>
    /// <remarks>
    /// <para>Purpose: Set when the seat is knocked out or ranked at the end.</para>
    /// <para>When to use: By the result display.</para>
    /// <para>Expected outcome: Null until then.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Place { get; init; }

    /// <summary>Whether the seat is still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: True until a knockout is stored.</para>
    /// <para>When to use: By the outcome rules.</para>
    /// <para>Expected outcome: True for a seat with no knockout.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsActive => Knockout is null;
}
