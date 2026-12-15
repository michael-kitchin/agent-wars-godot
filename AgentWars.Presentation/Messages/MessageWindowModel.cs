using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Messages;

/// <summary>The state of the message window.</summary>
/// <remarks>
/// <para>Purpose: Ports `showCommanderMessageTabs` of the reference: the window opens when a commander says something, stays 24 seconds from the newest words, and new words choose the tab.</para>
/// <para>When to use: By the match screen, which draws what this says.</para>
/// <para>Expected outcome: An immutable value. Every change returns a new value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Tabs">The tabs.</param>
/// <param name="Open">Whether the window is shown.</param>
/// <param name="Left">The seconds before it closes.</param>
public sealed record MessageWindowModel(MessageTabs Tabs, bool Open, double Left)
{
    /// <summary>How long the window stays.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fixed interval.</para>
    /// <para>When to use: By the model.</para>
    /// <para>Expected outcome: 24 seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double LifetimeSeconds = 24d;

    /// <summary>A shut window.</summary>
    /// <remarks>
    /// <para>Purpose: The start of a match, and what the close button and the timer leave: the next words build the tabs again.</para>
    /// <para>When to use: As the first value.</para>
    /// <para>Expected outcome: A window with no tabs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MessageWindowModel Shut { get; } = new(MessageTabs.Empty, false, 0d);

    /// <summary>Shows new words.</summary>
    /// <remarks>
    /// <para>Purpose: A shut window opens only for words, never for silence alone. Each dispatch with words turns its tab on and chooses it, one without words is noted, and the reasons for silence enable the tabs that have one. The window then stays 24 seconds from now.</para>
    /// <para>When to use: When commanders' words arrive and the map is not playing a turn back.</para>
    /// <para>Expected outcome: The new state, or the same when there is nothing to show.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The AI sides and their names, for a window that opens now.</param>
    /// <param name="dispatches">What the commanders said.</param>
    /// <param name="standings">What the host says about each commander, to give a silent tab its reason.</param>
    /// <returns>The new state.</returns>
    public MessageWindowModel Show(IEnumerable<(SeatId Seat, string Label)> seats, IReadOnlyList<CommanderDispatch> dispatches, IReadOnlyDictionary<SeatId, SeatStanding> standings)
    {
        ArgumentNullException.ThrowIfNull(seats);
        ArgumentNullException.ThrowIfNull(dispatches);
        ArgumentNullException.ThrowIfNull(standings);
        bool opening = !Open || Tabs.Tabs.IsEmpty;
        if (opening && !dispatches.Any(dispatch => dispatch.HasProse))
        {
            return this;
        }

        MessageTabs tabs = opening ? MessageTabs.Start(seats) : Tabs.Reset();
        foreach (CommanderDispatch dispatch in dispatches)
        {
            tabs = dispatch.HasProse ? tabs.Arrive(dispatch) : tabs.Silent(dispatch.Seat);
        }

        foreach (MessageTab tab in tabs.Tabs)
        {
            if (standings.TryGetValue(tab.Seat, out SeatStanding? standing) && AbsenceText.Line(standing, tab.ConsultedWithoutProse) is { } line)
            {
                tabs = tabs.Absent(tab.Seat, line);
            }
        }

        return tabs.AnyEnabled ? new MessageWindowModel(tabs, true, LifetimeSeconds) : this;
    }

    /// <summary>Chooses a tab.</summary>
    /// <remarks>
    /// <para>Purpose: A click on an enabled tab shows it and starts the 24 seconds again.</para>
    /// <para>When to use: When the player clicks a tab.</para>
    /// <para>Expected outcome: The new state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The side.</param>
    /// <returns>The new state.</returns>
    public MessageWindowModel Choose(SeatId seat)
    {
        MessageTabs chosen = Tabs.Choose(seat);
        return ReferenceEquals(chosen, Tabs) ? this : this with { Tabs = chosen, Left = LifetimeSeconds };
    }

    /// <summary>Lets time pass.</summary>
    /// <remarks>
    /// <para>Purpose: The window closes when its seconds are used up.</para>
    /// <para>When to use: Once a frame while it is open.</para>
    /// <para>Expected outcome: The new state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seconds">The seconds since the last call.</param>
    /// <returns>The new state.</returns>
    public MessageWindowModel Tick(double seconds)
    {
        if (!Open)
        {
            return this;
        }

        double left = Left - seconds;
        return left > 0d ? this with { Left = left } : Shut;
    }
}
