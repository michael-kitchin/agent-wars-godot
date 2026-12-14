namespace AgentWars.Core.Diplomacy;

/// <summary>Decides who may exchange messages.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>sideMessageMode.ts</c>. The reference knows one active human. Here a human is any human seat still in the match.</para>
/// <para>When to use: By the gates, which supply the three inputs from the match.</para>
/// <para>Expected outcome: The mode, and for a pair of seats whether they may write to each other.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SideMessageModes
{
    /// <summary>Picks the mode.</summary>
    /// <remarks>
    /// <para>Purpose: Talk switched off by the flag for golden data wins, then AI messages, then the presence of a human.</para>
    /// <para>When to use: When the match state or the options change.</para>
    /// <para>Expected outcome: <see cref="SideMessageMode.Off"/> when talk is switched off, <see cref="SideMessageMode.All"/> when AI messages are on, <see cref="SideMessageMode.HumanOnly"/> when they are off and a human plays, and <see cref="SideMessageMode.Off"/> otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="talkEnabled">False when talk is switched off.</param>
    /// <param name="aiMessages">Whether AI commanders talk to each other.</param>
    /// <param name="humanActive">Whether any human seat is still in the match.</param>
    public static SideMessageMode For(bool talkEnabled, bool aiMessages, bool humanActive)
    {
        if (!talkEnabled)
        {
            return SideMessageMode.Off;
        }

        if (aiMessages)
        {
            return SideMessageMode.All;
        }

        return humanActive ? SideMessageMode.HumanOnly : SideMessageMode.Off;
    }

    /// <summary>Tells whether two seats may exchange messages.</summary>
    /// <remarks>
    /// <para>Purpose: A seat never writes to itself, and with the human-only mode one of the two must be a human that plays.</para>
    /// <para>When to use: Before a message between two seats is accepted or a commander is offered a recipient.</para>
    /// <para>Expected outcome: False for the same seat, for the off mode, and for two seats that are not human in the human-only mode.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mode">The mode.</param>
    /// <param name="first">One seat.</param>
    /// <param name="second">The other seat.</param>
    /// <param name="isActiveHuman">Tells whether a seat is a human that is still in the match.</param>
    public static bool MayExchange(SideMessageMode mode, Seats.SeatId first, Seats.SeatId second, Func<Seats.SeatId, bool> isActiveHuman)
    {
        ArgumentNullException.ThrowIfNull(isActiveHuman);
        if (first == second || mode == SideMessageMode.Off)
        {
            return false;
        }

        return mode == SideMessageMode.All || isActiveHuman(first) || isActiveHuman(second);
    }

    /// <summary>Tells whether anyone can message.</summary>
    /// <remarks>
    /// <para>Purpose: The chat panel has something to offer unless nobody can write.</para>
    /// <para>When to use: When a client decides whether to show the chat.</para>
    /// <para>Expected outcome: True when AI messages are on or a human plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="aiMessages">Whether AI commanders talk to each other.</param>
    /// <param name="humanActive">Whether any human seat is still in the match.</param>
    public static bool ChatAvailable(bool aiMessages, bool humanActive) => aiMessages || humanActive;
}
