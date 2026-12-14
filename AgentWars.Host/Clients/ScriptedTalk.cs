using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Clients;

/// <summary>The fixed lines that a scripted player writes.</summary>
/// <remarks>
/// <para>Purpose: Makes the path of messages run in every local and hosted match, so a broken path shows at once. The lines are fixed text with the seat and the turn in them.</para>
/// <para>When to use: By <see cref="ScriptedPlayer"/> before it sends Ready, on each turn.</para>
/// <para>Expected outcome: On every third turn a line to Public and a direct message to the next active side. No request on other turns, and none for a part that the view does not offer.</para>
/// <para>Exceptions: An argument null exception when the view is missing.</para>
/// </remarks>
internal static class ScriptedTalk
{
    /// <summary>The number of turns between two writings.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the traffic small in a long match.</para>
    /// <para>When to use: Read by <see cref="Requests"/>.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int Interval = 3;

    /// <summary>Makes the requests that a scripted player sends before it is Ready.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the fixed lines of the turn.</para>
    /// <para>When to use: On the first view of each turn.</para>
    /// <para>Expected outcome: Public when the view says it may be written to, and a direct message to the first side after this seat that it may write to, or the first one at all when none follows.</para>
    /// <para>Exceptions: An argument null exception when the view is missing.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the turn.</param>
    public static IReadOnlyList<StageMessageRequest> Requests(MatchView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (view.TurnNumber % Interval != 0)
        {
            return [];
        }

        List<StageMessageRequest> requests = [];
        if (view.Diplomacy.CanWritePublic)
        {
            requests.Add(new StageMessageRequest(view.TurnNumber, null, $"Public word from {view.Seat} on turn {view.TurnNumber}."));
        }

        SeatId? next = view.Diplomacy.Recipients.Cast<SeatId?>().FirstOrDefault(candidate => candidate!.Value.Number > view.Seat.Number) ?? view.Diplomacy.Recipients.Cast<SeatId?>().FirstOrDefault();
        if (next is { } recipient)
        {
            requests.Add(new StageMessageRequest(view.TurnNumber, recipient, $"A word for {recipient} from {view.Seat} on turn {view.TurnNumber}."));
        }

        return requests;
    }
}
