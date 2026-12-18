using AgentWars.Core.Seats;
using AgentWars.Host.Saving;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Runner;

/// <summary>What a load of the console holds while its session runs.</summary>
/// <remarks>
/// <para>Purpose: Lets the local and host modes release the database and the model client in one place.</para>
/// <para>When to use: Returned by <see cref="LoadedRun.OpenAsync"/>. The caller disposes it.</para>
/// <para>Expected outcome: For a finished match the session, the wiring and the match are null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Opened">The opened match.</param>
/// <param name="Seats">The seats with their kinds after any handover.</param>
/// <param name="Wiring">The model wiring, or null for a finished match.</param>
/// <param name="Session">The session, or null for a finished match.</param>
/// <param name="Match">The hosted match, or null for a finished match.</param>
internal sealed record LoadedParts(OpenedMatch Opened, SeatList Seats, ModelWiring? Wiring, HostSession? Session, HostedMatch? Match) : IAsyncDisposable
{
    /// <summary>The human seats that are still in the match, in seat order.</summary>
    /// <remarks>
    /// <para>Purpose: The console's scripted players, or the host's own player, take these seats.</para>
    /// <para>When to use: When the clients are attached.</para>
    /// <para>Expected outcome: No knocked-out seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<Seat> ActiveHumans => Seats.Seats.Where(seat => seat.Kind == SeatKind.Human && Opened.State.Seats.Any(row => row.Id == seat.Id && row.IsActive));

    /// <summary>Releases the model client and the database.</summary>
    /// <remarks>
    /// <para>Purpose: Frees what the load opened.</para>
    /// <para>When to use: When the run ends.</para>
    /// <para>Expected outcome: The file is closed and its last state is written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        Wiring?.Dispose();
        await Opened.Database.DisposeAsync().ConfigureAwait(false);
    }
}
