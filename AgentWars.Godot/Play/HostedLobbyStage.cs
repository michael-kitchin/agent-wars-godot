using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Godot.Chrome;

namespace AgentWars.Godot.Play;

/// <summary>How the start of a hosted lobby stands.</summary>
internal enum HostingProgress
{
    /// <summary>Nothing is starting, or it is still running.</summary>
    Waiting,

    /// <summary>The hosted game is up.</summary>
    Started,

    /// <summary>The start failed.</summary>
    Failed,
}

/// <summary>The start of a lobby that this player hosts, and the host's controls of it.</summary>
/// <remarks>
/// <para>Purpose: Keeps the running start and the host's controls apart from <see cref="JoinFlow"/>, which is full. A start runs on a worker and is polled each frame.</para>
/// <para>When to use: Built once by <see cref="JoinFlow"/>.</para>
/// <para>Expected outcome: A lobby that is still starting when the player leaves is closed once it is up, through the closings that the program waits for.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HostedLobbyStage
{
    /// <summary>The running start, or null.</summary>
    private Task<HostingMatchSession>? _starting;

    /// <summary>The host's controls, once a lobby has been hosted.</summary>
    public HostLobbyDriver? Driver { get; private set; }

    /// <summary>The commander choices that the host player made, copied for the host's threads.</summary>
    /// <remarks>
    /// <para>Purpose: The plan of the hosted game reads them when the match starts.</para>
    /// <para>When to use: By the driver and the start.</para>
    /// <para>Expected outcome: One copy for the stage.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HostSetupSnapshot Setup { get; } = new();

    /// <summary>Whether a start is running.</summary>
    public bool IsStarting => _starting is not null;

    /// <summary>Makes the host's controls the first time.</summary>
    /// <remarks>
    /// <para>Purpose: The controls are built on the lobby screen once and stay, hidden for a guest.</para>
    /// <para>When to use: Before <see cref="Begin"/>.</para>
    /// <para>Expected outcome: <see cref="Driver"/> is set and joined to the lobby.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="screen">The lobby screen.</param>
    /// <param name="lobby">The reader of the lobby.</param>
    /// <param name="session">Gives the hosted session, or null.</param>
    /// <param name="desk">The host player's commander keys and model list.</param>
    /// <param name="thisComputerOnly">Whether the door listens on this computer only.</param>
    public void Ensure(NetworkLobbyScreen screen, JoinedLobby lobby, Func<HostingMatchSession?> session, CommanderDesk desk, bool thisComputerOnly)
    {
        if (Driver is not null)
        {
            return;
        }

        Driver = new HostLobbyDriver(screen, session, thisComputerOnly) { Desk = desk, Setup = Setup };
        Driver.Connect(lobby);
    }

    /// <summary>Starts the hosted game on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the lobby without a frame waiting for it.</para>
    /// <para>When to use: When Host multiplayer is chosen.</para>
    /// <para>Expected outcome: <see cref="Poll"/> reports the result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="packs">The folder of the map packs.</param>
    /// <param name="maps">The installed maps.</param>
    /// <param name="matchesFolder">The folder of the match file, or null.</param>
    /// <param name="desk">The host player's commander keys and model list.</param>
    public void Begin(string packs, ImmutableArray<MapSummary> maps, string? matchesFolder, CommanderDesk desk) =>
        _starting = HostedLobbyStart.BeginAsync(new HostedLobbyPlan(packs, maps, matchesFolder, Setup, desk.List.Shelf), CancellationToken.None);

    /// <summary>Reads the start's result when it is done.</summary>
    /// <remarks>
    /// <para>Purpose: One poll for the frame loop.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The progress, and the session when it started.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="session">The hosted session when the start finished.</param>
    public HostingProgress Poll(out HostingMatchSession? session)
    {
        session = null;
        if (_starting is not { IsCompleted: true } done)
        {
            return HostingProgress.Waiting;
        }

        _starting = null;
        if (done.IsFaulted || done.IsCanceled)
        {
            GameLog.Info("The lobby could not be hosted ({0})", done.Exception?.GetBaseException().GetType().Name ?? "canceled");
            return HostingProgress.Failed;
        }

        session = done.Result;
        return HostingProgress.Started;
    }

    /// <summary>Closes a start that has not finished, once it does.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving, or closing the window, while the hosted game starts must not leave a game open.</para>
    /// <para>When to use: When the flow is left or freed.</para>
    /// <para>Expected outcome: The session that the worker makes is closed through the closings that the program waits for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Drop()
    {
        if (_starting is not { } pending)
        {
            return;
        }

        _starting = null;
        MatchSession.Closings.Run(async () =>
        {
            try
            {
                (await pending.ConfigureAwait(false)).Close();
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                GameLog.Info("A lobby that was starting ended with a fault ({0})", exception.GetType().Name);
            }
        });
    }
}
