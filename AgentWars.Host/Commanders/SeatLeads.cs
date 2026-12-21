using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Commanders;

/// <summary>Makes the commander that a model leads.</summary>
/// <remarks>
/// <para>Purpose: The local match and the console program both build a model-led seat from a key, a model, an effort and a provider sort, so they share one method.</para>
/// <para>When to use: When a match is wired and a seat's setup can plan.</para>
/// <para>Expected outcome: A seat that asks the given client for its plans.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SeatLeads
{
    /// <summary>Builds the commander of a model-led seat.</summary>
    /// <remarks>
    /// <para>Purpose: Wraps the setup's key and model in a <see cref="ModelCommander"/> that calls the client.</para>
    /// <para>When to use: When a match is wired and <see cref="CommanderSetup.CanPlan"/> is true.</para>
    /// <para>Expected outcome: A model seat with the given consultation mode.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the setup cannot plan.</para>
    /// </remarks>
    /// <param name="client">The client that makes the calls.</param>
    /// <param name="setup">The seat's setup.</param>
    /// <param name="mode">When the commander is consulted.</param>
    /// <returns>The model seat.</returns>
    public static ModelSeat Lead(IModelCalls client, CommanderSetup setup, ConsultMode mode, IConsultWatcher? watcher = null)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(setup);
        if (!setup.CanPlan)
        {
            throw new ArgumentException("A seat needs a key and a model to be led by one.", nameof(setup));
        }

        var model = new SeatModel(setup.Key!, setup.ModelId!, setup.Effort, setup.Sort);
        return new ModelSeat(new ModelCommander(client, model, new ConsultSettings(), null, watcher), mode);
    }

    /// <summary>Builds the led seats of a list of setups.</summary>
    /// <remarks>
    /// <para>Purpose: One entry for each seat, null for a human or a seat with no setup. Seats whose setup cannot plan stay with the built-in commander.</para>
    /// <para>When to use: When a local match starts.</para>
    /// <para>Expected outcome: A dictionary of the seats that a model leads, in seat order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client that makes the calls.</param>
    /// <param name="seats">The seats of the match.</param>
    /// <param name="setups">One setup for each seat in order, or empty for none.</param>
    /// <param name="board">The board that shows each commander's status, or null.</param>
    /// <param name="mode">When each commander is consulted.</param>
    /// <returns>The led seats.</returns>
    public static Dictionary<SeatId, ModelSeat> Led(OpenRouterClient client, SeatList seats, IReadOnlyList<CommanderSetup?> setups, CommanderStatusBoard? board = null, ConsultMode mode = ConsultMode.Events)
    {
        ArgumentNullException.ThrowIfNull(seats);
        ArgumentNullException.ThrowIfNull(setups);
        Dictionary<SeatId, ModelSeat> led = [];
        foreach (Seat seat in seats.Seats.Where(seat => seat.Kind == SeatKind.Ai))
        {
            if (seat.Id.Number - 1 < setups.Count && setups[seat.Id.Number - 1] is { CanPlan: true } setup)
            {
                led[seat.Id] = Lead(client, setup, mode, board is null ? null : new SeatWatcher(seat.Id, board));
            }
        }

        return led;
    }
}
