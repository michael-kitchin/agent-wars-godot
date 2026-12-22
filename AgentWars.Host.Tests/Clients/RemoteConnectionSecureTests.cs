using System.Net;
using System.Net.Sockets;
using System.Text;
using AgentWars.Core.Network;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Tests of what a joiner says when something answers that is no Agent Wars host.</summary>
/// <remarks>
/// <para>Purpose: Proves that a plain server on the address ends the sign-in with the sentence that says the secure connection could not be set up, and not with the sentence for no answer.</para>
/// <para>When to use: Run them after a change to the first connection of <see cref="RemoteConnection"/>.</para>
/// <para>Expected outcome: The end is unreachable, with the not-secure sentence.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RemoteConnectionSecureTests
{
    /// <summary>A plain server that writes text and closes ends the sign-in with the not-secure sentence.</summary>
    [Fact]
    public async Task APlainServerEndsWithTheNotSecureSentence()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        Task answering = Task.Run(async () =>
        {
            using TcpClient plain = await listener.AcceptTcpClientAsync(TestContext.Current.CancellationToken);
            await plain.GetStream().WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 400 Bad Request\r\n\r\n"), TestContext.Current.CancellationToken);
        }, TestContext.Current.CancellationToken);
        await using var connection = new RemoteConnection(new HostAddress("127.0.0.1", port), new SignInAttempt("Ada", null, [], null), new RemoteConnectionOptions { Time = new ManualTimeProvider() });

        RemoteState state = await connection.ConnectAsync(TestContext.Current.CancellationToken);
        await answering;

        Assert.Equal(RemoteEnd.Unreachable, state.End);
        Assert.Equal(RemoteTexts.NotSecure, state.Message);
    }
}
