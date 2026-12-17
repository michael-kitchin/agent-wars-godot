using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Battles;

/// <summary>Remembers the side an observer watched as, while it watches a battle as every side.</summary>
/// <remarks>
/// <para>Purpose: A side that cannot see the battle's hex gets only a notice, so the observer changes to All sides while the battle runs and gets its side back when the battle closes.</para>
/// <para>When to use: When a notice without a view arrives, and when the battle closes.</para>
/// <para>Expected outcome: The seat is given back once. It does not look at the kind of battle or its parties.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ViewAsDuringBattle
{
    private SeatId? _remembered;

    /// <summary>Tells whether to change to All sides.</summary>
    /// <remarks>
    /// <para>Purpose: Answers the same for a battle that is not open yet and for one whose viewer just lost sight of the hex.</para>
    /// <para>When to use: When a notice without a view arrives for a battle that has not ended.</para>
    /// <para>Expected outcome: True when the observer views as a side, and then the side is remembered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="current">The side now viewed, or null for every side.</param>
    public bool OnNoticeOnly(SeatId? current)
    {
        if (current is not { } seat)
        {
            return false;
        }

        _remembered = seat;
        return true;
    }

    /// <summary>Gives the side to bring back.</summary>
    /// <remarks>
    /// <para>Purpose: Restores the chosen side after the battle.</para>
    /// <para>When to use: When the battle has closed.</para>
    /// <para>Expected outcome: The remembered side once, then null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? OnClosed()
    {
        SeatId? seat = _remembered;
        _remembered = null;
        return seat;
    }
}
