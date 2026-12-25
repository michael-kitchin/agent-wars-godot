using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Panels;

namespace AgentWars.Godot.Play;

/// <summary>What the match's interface tells the rest of the client.</summary>
/// <remarks>
/// <para>Purpose: Holds the four choices that the interface raises, so that <see cref="MatchChrome"/> only draws. Each choice has a method that raises it, which the chrome calls.</para>
/// <para>When to use: One for each chrome, read through <see cref="MatchChrome.Events"/>. Listen to each event once.</para>
/// <para>Expected outcome: A choice reaches every listener on the main thread.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ChromeEvents
{
    /// <summary>Raised when the player picks a side in View as. The seat is null for All sides.</summary>
    /// <remarks>
    /// <para>Purpose: The client asks the host to change the observer's view.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised for a side other than the current one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<SeatId?>? ViewAsChosen;

    /// <summary>Raised when the Ready button is clicked.</summary>
    /// <remarks>
    /// <para>Purpose: The game client sends the request.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the press and the turn that the view shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ReadyPress, int>? ReadyChosen;

    /// <summary>Raised when a cancel control of the selection panel or the Orders tab is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The order input cancels the unit's order.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the unit and whether the order is a draft.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<UnitId, bool>? OrderCancelled;

    /// <summary>Raised when a mercenary's dismissal is confirmed.</summary>
    /// <remarks>
    /// <para>Purpose: The game client sends the edit.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the edit and the turn that the view shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<SeatEdit, int>? EditChosen;

    /// <summary>Raised when a change to many hexes is chosen.</summary>
    /// <remarks>
    /// <para>Purpose: The game client sends the edits together.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the edits, in order, and the turn that the view shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ImmutableArray<SeatEdit>, int>? EditsChosen;

    /// <summary>The edits raised so far, for the build timing trial.</summary>
    public int EditsRaised { get; private set; }

    /// <summary>The requests that carried the raised edits to the host, for the build timing trial.</summary>
    public int RequestsRaised { get; private set; }

    /// <summary>Raises <see cref="ViewAsChosen"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Only the declaring class may raise an event.</para>
    /// <para>When to use: By the chrome, when the picker chooses.</para>
    /// <para>Expected outcome: Every listener is called.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat, or null for every side.</param>
    public void RaiseViewAs(SeatId? seat) => ViewAsChosen?.Invoke(seat);

    /// <summary>Raises <see cref="ReadyChosen"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Only the declaring class may raise an event.</para>
    /// <para>When to use: By the chrome, when the Ready button is pressed or the next turn starts by itself.</para>
    /// <para>Expected outcome: Every listener is called.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="press">What the press means.</param>
    /// <param name="turn">The turn that the view shows.</param>
    public void RaiseReady(ReadyPress press, int turn) => ReadyChosen?.Invoke(press, turn);

    /// <summary>Raises <see cref="OrderCancelled"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Only the declaring class may raise an event.</para>
    /// <para>When to use: By the chrome, when a cancel control is pressed.</para>
    /// <para>Expected outcome: Every listener is called.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="isDraft">Whether the order is a draft.</param>
    public void RaiseCancelled(UnitId unit, bool isDraft) => OrderCancelled?.Invoke(unit, isDraft);

    /// <summary>Raises <see cref="EditsChosen"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Only the declaring class may raise an event. The requests counted are those that <see cref="EditRequests.Group"/> makes, which is how they are sent.</para>
    /// <para>When to use: By the chrome, when the build host changes many hexes.</para>
    /// <para>Expected outcome: Every listener is called.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edits">The edits, in order.</param>
    /// <param name="turn">The turn that the view shows.</param>
    public void RaiseEdits(ImmutableArray<SeatEdit> edits, int turn)
    {
        EditsRaised += edits.Length;
        RequestsRaised += EditRequests.Group(turn, edits).Length;
        EditsChosen?.Invoke(edits, turn);
    }

    /// <summary>Raises <see cref="EditChosen"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Only the declaring class may raise an event.</para>
    /// <para>When to use: By the chrome, when a panel, a callout or the build host chooses an edit.</para>
    /// <para>Expected outcome: Every listener is called.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit.</param>
    /// <param name="turn">The turn that the view shows.</param>
    public void RaiseEdit(SeatEdit edit, int turn)
    {
        EditsRaised++;
        RequestsRaised++;
        EditChosen?.Invoke(edit, turn);
    }
}
