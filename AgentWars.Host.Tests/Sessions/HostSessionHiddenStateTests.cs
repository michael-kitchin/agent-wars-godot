using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests that a client never receives state its seat may not see.</summary>
/// <remarks>
/// <para>Purpose: Reads every message each client receives, as encoded text, and looks for another seat's units.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionHiddenStateTests
{
    /// <summary>Three humans ready with no orders for three turns.</summary>
    /// <remarks>
    /// <para>Purpose: Proves no message holds another seat's unit IDs. No one moves, so no one is ever in sight.</para>
    /// <para>When to use: Run it after a change to views or host messages.</para>
    /// <para>Expected outcome: Each client's messages name its own units and never another seat's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public Task NoClientReceivesAnotherSeatsUnits() => CheckNoLeakAsync(null);

    /// <summary>Plays three turns for three humans and searches everything they received for other seats' units.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the check between the in-process and socket tests.</para>
    /// <para>When to use: Called by the tests of each transport.</para>
    /// <para>Expected outcome: Each client's messages name its own units and never another seat's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="topology">How clients reach the session, or null for in process.</param>
    internal static async Task CheckNoLeakAsync(ITestTopology? topology)
    {
        await using var harness = new SessionTestHarness("HHH", topology: topology);
        TestClient[] clients = [.. await Task.WhenAll(Enumerable.Range(1, 3).Select(harness.ConnectSeatedClientAsync))];

        await Task.WhenAll(clients.Select(client => PlayThreeTurnsAsync(client)));

        for (int index = 0; index < clients.Length; index++)
        {
            string[] messages = [.. clients[index].Received.Select(message => System.Text.Encoding.UTF8.GetString(MessageCodec.Encode(message)))];
            Assert.NotEmpty(messages);
            Assert.All(messages.Where(text => text.Contains("\"kind\":\"seatView\"", StringComparison.Ordinal)),
                text => Assert.Contains($"seat{index + 1}-unit", text, StringComparison.Ordinal));
            for (int other = 0; other < clients.Length; other++)
            {
                if (other != index)
                {
                    Assert.All(messages, text => Assert.DoesNotContain($"seat{other + 1}-unit", text, StringComparison.Ordinal));
                }
            }
        }
    }

    /// <summary>Plays turns 1 to 3 with no orders and waits for turn 4.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the test three turns of messages.</para>
    /// <para>When to use: Called for each client.</para>
    /// <para>Expected outcome: Returns when the client has seen turn 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The seated client.</param>
    private static async Task PlayThreeTurnsAsync(TestClient client)
    {
        for (int turn = 1; turn <= 3; turn++)
        {
            await client.WaitForViewAsync(update => update.View.TurnNumber == turn);
            await client.SendAsync(new ReadyRequest(turn, []));
        }

        await client.WaitForViewAsync(update => update.View.TurnNumber == 4);
    }
}
