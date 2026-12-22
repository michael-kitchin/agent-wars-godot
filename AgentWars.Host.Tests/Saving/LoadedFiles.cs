using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Writes a state to a match file, reads it back and starts a session from it, for the tests of what a load keeps.</summary>
/// <remarks>
/// <para>Purpose: The tests of a loaded match all go through a real file, so that what the file keeps is tested and not what a copy in memory keeps.</para>
/// <para>When to use: By the tests of loaded battles and of matches saved by an earlier build.</para>
/// <para>Expected outcome: The state as the reader gives it, and a session or a client that starts from it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LoadedFiles
{
    private static readonly SeatId Me = new(1);

    /// <summary>Writes a state to a match file and reads it back.</summary>
    /// <remarks>
    /// <para>Purpose: The round trip that a saved match makes.</para>
    /// <para>When to use: Before a test starts a session from a stored state.</para>
    /// <para>Expected outcome: The state that the reader reads from the file.</para>
    /// <para>Exceptions: Whatever the database throws for a state it cannot write.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state.</param>
    public static async Task<MatchState> ThroughAFileAsync(GameMap map, MatchState state)
    {
        using var folder = new TemporaryFolder();
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, map, TestContext.Current.CancellationToken);
        database.Store(state);
        await database.DisposeAsync();
        return MatchStateReader.Read(database.FilePath, map);
    }

    /// <summary>Starts a session from a loaded state.</summary>
    /// <remarks>
    /// <para>Purpose: The session that a load starts.</para>
    /// <para>When to use: After <see cref="ThroughAFileAsync"/>.</para>
    /// <para>Expected outcome: A running harness, with seat 1 as the host seat when the seats have a human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="loaded">The state.</param>
    /// <param name="seats">The seat code: H for a human and A for an AI.</param>
    /// <param name="turnLimit">The turn that ends the run.</param>
    public static SessionTestHarness Again(GameMap map, MatchState loaded, string seats = "HA", int turnLimit = 3) =>
        new(map, seats, turnLimit: turnLimit, hostSeat: seats[0] == 'H' ? 1 : null, isLoaded: true, prepare: _ => loaded);

    /// <summary>Connects the client that the game uses and claims seat 1.</summary>
    /// <remarks>
    /// <para>Purpose: The player's end of a loaded match.</para>
    /// <para>When to use: After <see cref="Again"/> for a match with a human seat.</para>
    /// <para>Expected outcome: A client that holds seat 1.</para>
    /// <para>Exceptions: Whatever the transport throws.</para>
    /// </remarks>
    /// <param name="harness">The session.</param>
    public static async Task<SeatClient> ConnectAsync(SessionTestHarness harness)
    {
        InProcessConnection connection = InProcessConnection.Create();
        await harness.Session.AttachAsync(connection.HostEnd, harness.Token, true);
        var client = new SeatClient(connection.ClientEnd);
        await client.ClaimAsync(Me);
        return client;
    }

    /// <summary>Reads updates until a battle update fits.</summary>
    /// <remarks>
    /// <para>Purpose: Waits for a beat or the end of a battle.</para>
    /// <para>When to use: After a client has asked for something that a battle answers.</para>
    /// <para>Expected outcome: The first battle update that the condition accepts.</para>
    /// <para>Exceptions: The harness's timeout when none comes.</para>
    /// </remarks>
    /// <param name="harness">The session.</param>
    /// <param name="client">The client.</param>
    /// <param name="read">Takes every update that was read.</param>
    /// <param name="condition">The condition.</param>
    public static async Task<BattleArrived> BattleAsync(SessionTestHarness harness, SeatClient client, List<ClientUpdate> read, Func<BattleArrived, bool> condition)
    {
        BattleArrived? found = null;
        await harness.WaitUntilAsync(() =>
        {
            while (found is null && client.TryRead(out ClientUpdate? update))
            {
                read.Add(update!);
                found = update is BattleArrived battle && condition(battle) ? battle : null;
            }

            return found is not null;
        });
        return found!;
    }
}
