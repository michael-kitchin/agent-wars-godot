using AgentWars.Core.Network;
using AgentWars.Core.Seats;
using AgentWars.Host.Clients;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Checks how the console's joiner reports a connection that ends before the match does.</summary>
/// <remarks>
/// <para>Purpose: A joiner whose host stopped or dropped it must end with the connection's sentence and no stack, as the program's other expected ends do.</para>
/// <para>When to use: Run them after a change to <see cref="LoggedPlayer"/> or to the sentences of a connection's end.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map that all tests share.</param>
public sealed class LoggedPlayerTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A lost connection ends the joiner with a refusal that holds the sentence, which the program ends on without a stack.</summary>
    [Fact]
    public async Task ALostConnectionEndsTheJoinerWithTheSentenceAndNoStack()
    {
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HH", dedicated: true));
        await rig.OpenAsync();
        await using var ann = new RemoteConnection(new HostAddress("127.0.0.1", rig.Game.Port), new SignInAttempt("Ann", null, [rig.Summary.Id], null), new RemoteConnectionOptions());
        await ann.ConnectAsync(rig.Token);
        await ann.DisposeAsync();

        JoinRefusedException refused = await Assert.ThrowsAsync<JoinRefusedException>(() => LoggedPlayer.PlayAsync(ann, new SeatId(1), _ => maps.Map, (_, _) => null, rig.Token));

        Assert.NotEmpty(refused.Message);
        Assert.IsType<IOException>(refused.InnerException);
    }
}
