using AgentWars.Core.Logging;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests of a host that cannot open its port.</summary>
/// <remarks>
/// <para>Purpose: Proves that a busy port ends the host with one sentence, in place of a socket exception with its stack, and that it leaves no match file behind.</para>
/// <para>When to use: Run them after a change to how the host opens its listener.</para>
/// <para>Expected outcome: The sentence is the one for a busy port, or the one for a port that the system refuses, because systems differ in which error a second bind gets.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostMatchListenTests
{
    /// <summary>A second host on a port that is held fails with one sentence that names the port.</summary>
    [Fact]
    public async Task ABusyPortIsOneSentenceAndLeavesNoMatchFile()
    {
        using var held = new SocketListener(0);
        using var folder = new TemporaryFolder();
        var options = new RunnerOptions
        {
            Mode = RunnerMode.Host,
            Seats = [AgentWars.Core.Seats.SeatKind.Human, AgentWars.Core.Seats.SeatKind.Human],
            Port = held.Port,
            Turns = 1,
            Seed = 1,
            MapId = "western_europe",
            MatchesFolder = folder.Path,
            LogLevel = LogLevel.Info,
            Ai = ModelOptions.Scripted,
        };

        ListenRefusedException refused = await Assert.ThrowsAsync<ListenRefusedException>(() => MatchRunner.RunAsync(options, TestContext.Current.CancellationToken));

        Assert.Contains(refused.Message, new[] { ListenTexts.For(System.Net.Sockets.SocketError.AddressAlreadyInUse, held.Port), ListenTexts.For(System.Net.Sockets.SocketError.AccessDenied, held.Port) });
        Assert.IsType<System.Net.Sockets.SocketException>(refused.InnerException);
        Assert.Empty(Directory.GetFiles(folder.Path, "*.sqlite"));
    }
}
