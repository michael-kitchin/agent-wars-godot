using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Messages;

/// <summary>The tabs of the message window.</summary>
/// <remarks>
/// <para>Purpose: Ports `commanderMessageTabs.ts`: one tab for each AI opponent in side order, enabled by words or by a reason for silence, with the newest words choosing the tab.</para>
/// <para>When to use: By <see cref="MessageWindowModel"/>.</para>
/// <para>Expected outcome: An immutable value. Every change returns a new value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Tabs">The tabs in side order.</param>
/// <param name="Selected">The side whose tab is shown, or null.</param>
public sealed record MessageTabs(ImmutableArray<MessageTab> Tabs, SeatId? Selected)
{
    /// <summary>No tabs.</summary>
    /// <remarks>
    /// <para>Purpose: The state while the window is shut.</para>
    /// <para>When to use: As the start.</para>
    /// <para>Expected outcome: A value with no tabs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MessageTabs Empty { get; } = new([], null);

    /// <summary>Whether any tab is enabled.</summary>
    /// <remarks>
    /// <para>Purpose: The window opens only when one is.</para>
    /// <para>When to use: By <see cref="MessageWindowModel"/>.</para>
    /// <para>Expected outcome: True when at least one tab is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AnyEnabled => Tabs.Any(tab => tab.Enabled);

    /// <summary>Makes the tabs for a match.</summary>
    /// <remarks>
    /// <para>Purpose: Every tab starts off, in side order.</para>
    /// <para>When to use: When the window opens.</para>
    /// <para>Expected outcome: One tab for each side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seats">The AI sides and their names.</param>
    /// <returns>The tabs.</returns>
    public static MessageTabs Start(IEnumerable<(SeatId Seat, string Label)> seats)
    {
        ArgumentNullException.ThrowIfNull(seats);
        return new([.. seats.OrderBy(seat => seat.Seat.Number).Select(seat => new MessageTab(seat.Seat, seat.Label))], null);
    }

    /// <summary>Puts a commander's words in its tab.</summary>
    /// <remarks>
    /// <para>Purpose: The words replace the tab's body, turn it on and choose it. A dispatch with no prose, or one for a side with no tab, changes nothing.</para>
    /// <para>When to use: For each dispatch that has prose.</para>
    /// <para>Expected outcome: The new tabs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="dispatch">What the commander said.</param>
    /// <returns>The new tabs.</returns>
    public MessageTabs Arrive(CommanderDispatch dispatch)
    {
        ArgumentNullException.ThrowIfNull(dispatch);
        if (!dispatch.HasProse || IndexOf(dispatch.Seat) < 0)
        {
            return this;
        }

        return new(Replace(dispatch.Seat, tab => tab with { Enabled = true, Spoken = dispatch, Absence = null, ConsultedWithoutProse = false }), dispatch.Seat);
    }

    /// <summary>Notes that a commander was consulted and said nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A tab that is on with words is not touched, and one that only showed a reason is cleared.</para>
    /// <para>When to use: For each dispatch that has no prose.</para>
    /// <para>Expected outcome: The new tabs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The side.</param>
    /// <returns>The new tabs.</returns>
    public MessageTabs Silent(SeatId seat)
    {
        int index = IndexOf(seat);
        if (index < 0)
        {
            return this;
        }

        MessageTab current = Tabs[index];
        bool fromAbsence = current.Absence is not null;
        if ((current.Enabled && !fromAbsence) || (current.ConsultedWithoutProse && !fromAbsence))
        {
            return this;
        }

        return new(Replace(seat, tab => tab with { ConsultedWithoutProse = true, Enabled = false, Absence = null, Spoken = null }), Selected == seat && fromAbsence ? null : Selected);
    }

    /// <summary>Gives a tab the reason for its silence.</summary>
    /// <remarks>
    /// <para>Purpose: A tab that has words is not touched.</para>
    /// <para>When to use: For each tab whose reason is known.</para>
    /// <para>Expected outcome: The new tabs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The side.</param>
    /// <param name="line">The sentence.</param>
    /// <returns>The new tabs.</returns>
    public MessageTabs Absent(SeatId seat, string line)
    {
        string? clean = CommanderDispatch.Prose(line);
        int index = IndexOf(seat);
        if (clean is null || index < 0 || (Tabs[index].Enabled && Tabs[index].Absence is null))
        {
            return this;
        }

        return this with { Tabs = Replace(seat, tab => tab with { Enabled = true, Absence = clean, Spoken = null, ConsultedWithoutProse = false }) };
    }

    /// <summary>Forgets which tabs were consulted without words.</summary>
    /// <remarks>
    /// <para>Purpose: A new round of words starts again.</para>
    /// <para>When to use: When the window is already open and words arrive.</para>
    /// <para>Expected outcome: The new tabs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The new tabs.</returns>
    public MessageTabs Reset() => Tabs.Any(tab => tab.ConsultedWithoutProse) ? this with { Tabs = [.. Tabs.Select(tab => tab with { ConsultedWithoutProse = false })] } : this;

    /// <summary>Chooses a tab.</summary>
    /// <remarks>
    /// <para>Purpose: A click on an enabled tab shows it. A tab that is off cannot be chosen.</para>
    /// <para>When to use: When the player clicks a tab.</para>
    /// <para>Expected outcome: The new tabs, or the same when the tab is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The side.</param>
    /// <returns>The new tabs.</returns>
    public MessageTabs Choose(SeatId seat)
    {
        int index = IndexOf(seat);
        return index >= 0 && Tabs[index].Enabled ? this with { Selected = seat } : this;
    }

    /// <summary>Finds a tab.</summary>
    /// <remarks>
    /// <para>Purpose: Tabs are few, so a scan is enough.</para>
    /// <para>When to use: By the methods above.</para>
    /// <para>Expected outcome: The index, or -1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The side.</param>
    /// <returns>The index.</returns>
    private int IndexOf(SeatId seat)
    {
        for (int at = 0; at < Tabs.Length; at++)
        {
            if (Tabs[at].Seat == seat)
            {
                return at;
            }
        }

        return -1;
    }

    /// <summary>Changes one tab.</summary>
    /// <remarks>
    /// <para>Purpose: The others stay as they are.</para>
    /// <para>When to use: By the methods above.</para>
    /// <para>Expected outcome: The new list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The side.</param>
    /// <param name="change">The change.</param>
    /// <returns>The new list.</returns>
    private ImmutableArray<MessageTab> Replace(SeatId seat, Func<MessageTab, MessageTab> change) => [.. Tabs.Select(tab => tab.Seat == seat ? change(tab) : tab)];
}
