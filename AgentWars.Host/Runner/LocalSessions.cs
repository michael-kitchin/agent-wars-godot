using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Runner;

/// <summary>Builds the commander parts of a session that plays inside a client's process.</summary>
/// <remarks>
/// <para>Purpose: A match that the client starts alone and a match that it hosts for others give their AI seats the same commanders, so the code lives in one place.</para>
/// <para>When to use: When a session is made from a <see cref="LocalMatchRequest"/>.</para>
/// <para>Expected outcome: The led seats and commander options that the request's setups ask for.</para>
/// <para>Exceptions: <see cref="ArgumentException"/> when a setup can plan and the request holds no shelf of models.</para>
/// </remarks>
internal static class LocalSessions
{
    /// <summary>Gives the seats that a model leads.</summary>
    /// <remarks>
    /// <para>Purpose: Builds a model seat for each setup that can plan, with the shelf's client.</para>
    /// <para>When to use: When the session is made.</para>
    /// <para>Expected outcome: Null when no setup can plan, so the match is built exactly as before.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when a setup can plan and the request has no shelf.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    /// <param name="seats">The seats.</param>
    internal static CommanderOptions CommanderOptionsOf(LocalMatchRequest request, SeatList seats, CommanderStatusBoard board)
    {
        Dictionary<SeatId, CommanderSetup> setups = [];
        foreach (Seat seat in seats.Seats.Where(seat => seat.Kind == SeatKind.Ai))
        {
            if (!request.Commanders.IsDefaultOrEmpty && seat.Id.Number - 1 < request.Commanders.Length && request.Commanders[seat.Id.Number - 1] is { } setup)
            {
                setups[seat.Id] = setup;
            }
        }

        return new CommanderOptions { Calls = request.Models?.Client, Setups = setups, PlanningOn = request.AutoStartAi, Board = board, Mode = request.Consult };
    }

    /// <summary>Makes the model seats of a request.</summary>
    /// <remarks>
    /// <para>Purpose: Starts model-led commanders only when a setup can plan.</para>
    /// <para>When to use: By the match builder, once for each match.</para>
    /// <para>Expected outcome: A map of the seats that models lead, or null when none does.</para>
    /// </remarks>
    /// <param name="request">The request to play.</param>
    /// <param name="seats">The seats of the match.</param>
    /// <param name="board">The board that shows each commander's status.</param>
    /// <exception cref="ArgumentException">A setup can plan but the request holds no shelf of models.</exception>
    internal static Dictionary<SeatId, ModelSeat>? LedSeats(LocalMatchRequest request, SeatList seats, CommanderStatusBoard board)
    {
        if (request.Commanders.IsDefaultOrEmpty || !request.Commanders.Any(setup => setup is { CanPlan: true }))
        {
            return null;
        }

        return SeatLeads.Led((request.Models ?? throw new ArgumentException("A led seat needs the shelf of the client.", nameof(request))).Client, seats, request.Commanders, board, request.Consult);
    }
}
