using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;

namespace AgentWars.Godot.Play;

/// <summary>The part of a match that sets up and watches the AI commanders of this computer.</summary>
/// <remarks>
/// <para>Purpose: Planning, tools, keys and the activity log belong to the computer that hosts the commanders. A session that has no such part hides them, and its Commanders tab shows read-only cards from the host's status messages.</para>
/// <para>When to use: Through <see cref="IMatchSession.Commanders"/>, when it is not null.</para>
/// <para>Expected outcome: Requests are queued on the host and never block a frame.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal interface ICommanderControls
{
    /// <summary>Whether planning is on for the models.</summary>
    /// <remarks>
    /// <para>Purpose: The Start and Stop button and its sentence read the host's own switch.</para>
    /// <para>When to use: Each frame, from the main thread.</para>
    /// <para>Expected outcome: The host's value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    bool PlanningOn { get; }

    /// <summary>Whether a seat has a model and a key, as the host counts them.</summary>
    /// <remarks>
    /// <para>Purpose: Start is on as soon as a change gives a seat both, before the seat's card shows it.</para>
    /// <para>When to use: Each frame, from the main thread.</para>
    /// <para>Expected outcome: The host's value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    bool AnySideHasModel { get; }

    /// <summary>Turns planning on when it is off, and off when it is on.</summary>
    /// <remarks>
    /// <para>Purpose: The Start and Stop button. Stopping cancels every running model call and leaves the turn to resolve.</para>
    /// <para>When to use: When the player presses the button.</para>
    /// <para>Expected outcome: The request is queued on the host and never blocks a frame. Starting does nothing when no seat has a model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    void TogglePlanning();

    /// <summary>Sets the tool groups and the consultation rule for every commander.</summary>
    /// <remarks>
    /// <para>Purpose: The cells of the Commanders tab. A consultation that is running goes on.</para>
    /// <para>When to use: When the player presses a cell.</para>
    /// <para>Expected outcome: The host applies them from each model-led seat's next consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groups">The ids of the groups that are on.</param>
    /// <param name="events">Whether a consultation follows events.</param>
    void ChangeTools(ImmutableArray<string> groups, bool events);

    /// <summary>Gives a seat another model, key, effort or provider.</summary>
    /// <remarks>
    /// <para>Purpose: The commander's popover during a match. The host stops that seat's running call and plans again when planning is on and the seat has a model and a key. Other seats go on.</para>
    /// <para>When to use: When the player changed one of those fields.</para>
    /// <para>Expected outcome: The request is queued on the host and never blocks a frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="setup">The seat's new setup.</param>
    void ChangeCommander(SeatId seat, CommanderSetup setup);

    /// <summary>Gives a seat another doctrine or nickname.</summary>
    /// <remarks>
    /// <para>Purpose: Describes the seat without cancelling its planning, as the reference does for a nickname.</para>
    /// <para>When to use: When the player changed one of those fields.</para>
    /// <para>Expected outcome: The request is queued on the host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="doctrine">The new doctrine, or null to keep it.</param>
    /// <param name="nickname">The seat's nickname, which the host cleans.</param>
    void DescribeCommander(SeatId seat, AgentWars.Core.State.SeatDoctrine? doctrine, string? nickname);

    /// <summary>Reads the next report about a commander.</summary>
    /// <remarks>
    /// <para>Purpose: The cards and the status line follow the host's reports.</para>
    /// <para>When to use: Each frame, from the main thread, until it returns false.</para>
    /// <para>Expected outcome: The oldest report that waits, or false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The report.</param>
    bool TryReadNews(out CommanderNewsItem? item);
}
