using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;

namespace AgentWars.Godot.Play;

/// <summary>Sends what the Ready button asks for.</summary>
/// <remarks>
/// <para>Purpose: Ready sends the drafts, Un-ready takes it back, and an observer's Next turn is a Ready too. The played match and the automatic Ready use the same request.</para>
/// <para>When to use: One for each played match, made with the match's session and its drafts.</para>
/// <para>Expected outcome: The request is on its way. The host answers with a view or a refusal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="session">Gives the match's session, or null once it is closed.</param>
/// <param name="drafts">Gives the drafted orders, or null before the order input exists.</param>
internal sealed class ReadyRequests(Func<IMatchSession?> session, Func<OrderDrafts?> drafts)
{
    /// <summary>Sends the request that a press means.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a click into one request.</para>
    /// <para>When to use: When the button is clicked, and when the automatic Ready presses it.</para>
    /// <para>Expected outcome: Ready and Next turn send the drafts, and Take back sends an un-ready. Any other press sends nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="press">What the click means.</param>
    /// <param name="turn">The turn that the view shows.</param>
    public void Chosen(ReadyPress press, int turn)
    {
        switch (press)
        {
            case ReadyPress.SendReady or ReadyPress.NextTurn:
                session()?.Ready(turn, (drafts() ?? OrderDrafts.Empty).ToOrderSet());
                break;
            case ReadyPress.TakeBack:
                session()?.Unready(turn);
                break;
            default:
                break;
        }
    }
}
