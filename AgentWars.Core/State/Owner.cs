using AgentWars.Core.Seats;

namespace AgentWars.Core.State;

/// <summary>Who owns a unit or controls a hex.</summary>
/// <remarks>
/// <para>Purpose: Holds a seat, or Neutral for units of a knocked-out side.</para>
/// <para>When to use: In unit and control data.</para>
/// <para>Expected outcome: Neutral is the default value. A hex that nobody controls has no entry in the control map at all, which is something else: a Neutral home hex is lost, and one that nobody controls is not.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public readonly record struct Owner
{
    /// <summary>Makes the owner of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the constructor private so that <see cref="Of"/> is the only way to name a seat.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: An owner that holds the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    private Owner(SeatId seat) => Seat = seat;

    /// <summary>The owner that is no seat.</summary>
    /// <remarks>
    /// <para>Purpose: The default value.</para>
    /// <para>When to use: For units of a knocked-out side and for Neutral control.</para>
    /// <para>Expected outcome: An owner with no seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static Owner Neutral => default;

    /// <summary>The owning seat, or null for Neutral.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a seat from Neutral.</para>
    /// <para>When to use: When a rule needs the seat.</para>
    /// <para>Expected outcome: The seat or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? Seat { get; }

    /// <summary>Makes the owner of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The only way to name a seat as owner.</para>
    /// <para>When to use: When a unit is formed or a hex is taken.</para>
    /// <para>Expected outcome: An owner that holds the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public static Owner Of(SeatId seat) => new(seat);
}
