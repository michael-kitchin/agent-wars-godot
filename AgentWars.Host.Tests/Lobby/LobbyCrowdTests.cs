using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Lobby;

/// <summary>Checks what the lobby does with players who take no seat, and what it keeps of a chat line.</summary>
/// <remarks>
/// <para>Purpose: A host has room for twelve connections, and anybody who can reach its door may hold one. A stranger must not be able to keep the others out or to bend the chat.</para>
/// <para>When to use: In every run.</para>
/// <para>Expected outcome: Every test passes without waiting for a real duration.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyCrowdTests
{
    /// <summary>A full lobby lets go of a player without a seat, and a lobby with room does not.</summary>
    /// <remarks>
    /// <para>Purpose: Waiting for a seat is fine as long as nobody is kept out by it.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: After two minutes with room the stranger stays. Once twelve are connected, the stranger is let go and the player with a seat stays.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task AFullLobbyLetsGoOfAPlayerWithoutASeat()
    {
        await using var harness = new LobbyHarness(LobbyHarness.Specs("HHA"));
        (TestClient seated, _) = await harness.ConnectPlayerAsync("Halyard");
        await seated.SendAsync(new LobbyTakeSeatRequest(1));
        (TestClient stranger, _) = await harness.ConnectPlayerAsync("Stranger");
        await harness.BarrierAsync(stranger);
        harness.Clock.Advance(SeatlessRelease.Limit + TimeSpan.FromSeconds(1));
        await harness.BarrierAsync(seated);
        bool letGoEarly = stranger.Received.OfType<Goodbye>().Any();

        for (int more = harness.Register.ConnectedCount; more < SignInLimits.MaxSignedIn; more++)
        {
            await harness.ConnectPlayerAsync($"Extra {more}");
        }

        await harness.BarrierAsync(seated);
        Goodbye goodbye = await stranger.WaitForAsync<Goodbye>(_ => true);

        Assert.False(letGoEarly);
        Assert.Equal(GoodbyeReason.NoSeat, goodbye.Reason);
        Assert.DoesNotContain(seated.Received, message => message is Goodbye);
    }

    /// <summary>Marks that turn or hide text are taken out of a chat line.</summary>
    /// <remarks>
    /// <para>Purpose: They could make a line look like another player's, and a message in a match loses them too.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The plain text is shown, and a line of nothing but marks is refused.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task AChatLineLosesTheMarksThatTurnOrHideText()
    {
        await using var harness = new LobbyHarness(LobbyHarness.Specs("HHA"));
        (TestClient client, _) = await harness.ConnectPlayerAsync("Halyard");

        await client.SendAsync(new LobbyChatRequest("\u202Ehello\u200B\u2028there"));
        LobbyChatUpdate chat = await client.WaitForAsync<LobbyChatUpdate>(update => update.Lines.Length > 0);
        await client.SendAsync(new LobbyChatRequest("\u202E\u200B"));
        await client.WaitForAsync<RequestRejected>(_ => true);

        Assert.DoesNotContain(chat.Lines[^1].Text, letter => letter is '\u202E' or '\u200B' or '\u2028');
        Assert.StartsWith("hello", chat.Lines[^1].Text, StringComparison.Ordinal);
    }
}
