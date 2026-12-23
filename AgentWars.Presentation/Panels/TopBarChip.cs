using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Panels;

/// <summary>One seat's chip in the top bar.</summary>
/// <remarks>
/// <para>Purpose: The numbered seat flag, the name, the status and the "You" mark.</para>
/// <para>When to use: Listed by <see cref="TopBarModel.Chips"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat, which gives the number and the color of the flag.</param>
/// <param name="Name">The seat's name.</param>
/// <param name="Status">The status.</param>
/// <param name="IsYou">Whether this is the seat that this client plays.</param>
/// <param name="StatusText">The status in words, with the time for Thinking.</param>
/// <param name="KnockoutTurn">The turn that the seat went out, or null while it is in.</param>
public sealed record TopBarChip(SeatId Seat, string Name, SeatStatusKind Status, bool IsYou, string StatusText, int? KnockoutTurn = null)
{
    /// <summary>The seat's units by type, for the chip's tip.</summary>
    /// <remarks>
    /// <para>Purpose: The chip's tip counts what the viewer may know of the side's forces.</para>
    /// <para>When to use: Set by <see cref="TopBarModel"/> when the chip has such a tip.</para>
    /// <para>Expected outcome: The counts, or null when the chip has no such tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SideUnitCounts? Counts { get; init; }

    /// <summary>Whether a stand-in commander plays the seat, which the chip marks.</summary>
    /// <remarks>
    /// <para>Purpose: The seat is shown as a person's, with a mark that says a stand-in plays it.</para>
    /// <para>When to use: Read when the chip is drawn.</para>
    /// <para>Expected outcome: False for every chip of a solo match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsStandIn { get; init; }

    /// <summary>Whether an AI commander plays the seat now, a stand-in included.</summary>
    /// <remarks>
    /// <para>Purpose: The chip shows a chip glyph for an AI seat and a person's outline for a human seat, as board 07 draws them.</para>
    /// <para>When to use: Read when the chip is drawn.</para>
    /// <para>Expected outcome: False for a person's seat, true for an AI seat or a seat that a stand-in plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsAi { get; init; }

    /// <summary>Whether the chip is drawn muted.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out seat is muted.</para>
    /// <para>When to use: When drawing the chip.</para>
    /// <para>Expected outcome: True for Knocked out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsMuted => Status == SeatStatusKind.KnockedOut;
}
