using AgentWars.Core.Seats;
using AgentWars.Host.Connections;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks whose client has the control of the host.</summary>
/// <remarks>
/// <para>Purpose: Proves that in a match that a player hosts the host seat has it, and that on a dedicated host it goes to the connected player with a human seat who signed in first, passes on while that player is away, comes back with them, and never reaches a player without a seat.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostControlTests
{
    /// <summary>In a match that a player hosts, the host seat has control and its options.</summary>
    [Fact]
    public void TheHostSeatHasControlInAMatchThatAPlayerHosts()
    {
        var control = new HostControl(new SeatId(1), false, null, new SessionSeats(SeatList.Create(SeatKind.Human, SeatKind.Human)));
        ClientConnection client = Client(null);

        Assert.True(control.Controls(client, new SeatId(1)));
        Assert.True(control.MakesChoices(new SeatId(1)));
        Assert.False(control.Controls(client, new SeatId(2)));
        Assert.False(control.Controls(client, null));
    }

    /// <summary>On a dedicated host the first connected player with a seat has control, but no player makes the choices.</summary>
    [Fact]
    public void OnADedicatedHostTheFirstConnectedPlayerWithASeatHasControlButChoosesNothing()
    {
        (HostControl control, PlayerRegister register) = Dedicated();
        PlayerConnection stranger = register.TryAdd("Stranger", 12)!.Value;
        PlayerConnection first = Seated(register, "Halyard", 1);
        PlayerConnection second = Seated(register, "Keel", 2);

        Assert.False(control.Controls(Client(stranger.PlayerId), null));
        Assert.True(control.Controls(Client(first.PlayerId), new SeatId(1)));
        Assert.False(control.Controls(Client(second.PlayerId), new SeatId(2)));
        Assert.False(control.MakesChoices(new SeatId(1)));
        Assert.False(control.Controls(Client(null), null, true));
    }

    /// <summary>Control passes on while the first player is away and comes back with them.</summary>
    [Fact]
    public void ControlPassesOnWhileTheFirstPlayerIsAwayAndComesBack()
    {
        (HostControl control, PlayerRegister register) = Dedicated();
        PlayerConnection first = Seated(register, "Halyard", 1);
        PlayerConnection second = Seated(register, "Keel", 2);

        register.Disconnect(first);
        Assert.True(control.Controls(Client(second.PlayerId), new SeatId(2)));
        Assert.False(control.Controls(Client(first.PlayerId), new SeatId(1)));

        PlayerConnection back = register.TryRejoin(first.PlayerId)!.Value;
        Assert.True(control.Controls(Client(back.PlayerId), new SeatId(1)));
        Assert.False(control.Controls(Client(second.PlayerId), new SeatId(2)));
    }

    /// <summary>Only a player of this process, or the one with control, has to ask for the next turn.</summary>
    [Fact]
    public void OnlyThePlayerWithControlMustAsk()
    {
        (HostControl control, PlayerRegister register) = Dedicated();
        PlayerConnection first = Seated(register, "Halyard", 1);
        PlayerConnection second = Seated(register, "Keel", 2);

        Assert.True(control.MustAsk(Client(first.PlayerId), new SeatId(1)));
        Assert.False(control.MustAsk(Client(second.PlayerId), new SeatId(2)));
        Assert.True(control.MustAsk(Client(null), null));
    }

    /// <summary>Makes a control for two human seats on a dedicated host.</summary>
    /// <remarks>
    /// <para>Purpose: The setup the tests share.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A control and its register.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (HostControl Control, PlayerRegister Register) Dedicated()
    {
        var register = new PlayerRegister();
        return (new HostControl(null, true, register, new SessionSeats(SeatList.Create(SeatKind.Human, SeatKind.Human))), register);
    }

    /// <summary>Signs a player in and gives them a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a player who holds a seat.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The player's connection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="register">The register.</param>
    /// <param name="name">The name.</param>
    /// <param name="seat">The seat number.</param>
    private static PlayerConnection Seated(PlayerRegister register, string name, int seat)
    {
        PlayerConnection player = register.TryAdd(name, 12)!.Value;
        Assert.True(register.TryTakeSeat(player.PlayerId, new SeatId(seat), out _));
        return player;
    }

    /// <summary>Makes a connection of a player, which is never started.</summary>
    /// <remarks>
    /// <para>Purpose: The control only reads the player's ID.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A connection that holds no resources.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playerId">The player's ID, or null for a client of this process.</param>
    private static ClientConnection Client(string? playerId) =>
        new(InProcessConnection.Create().HostEnd, _ => Task.CompletedTask) { PlayerId = playerId, IsLocal = playerId is null };
}
