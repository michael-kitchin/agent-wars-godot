using AgentWars.Host.Tests.Support;
using AgentWars.Core.Seats;
using AgentWars.Host.Connections;

namespace AgentWars.Host.Tests.Connections;

/// <summary>Checks the register of the players of one run.</summary>
/// <remarks>
/// <para>Purpose: Proves the limit on connected players, that a player without a token is forgotten when their connection ends, that a token keeps a player as away, and that an old connection cannot mark a rejoined player away.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlayerRegisterTests
{
    /// <summary>The limit is checked and the player added in one step.</summary>
    [Fact]
    public void ThePlayerLimitIsChecked()
    {
        var register = new PlayerRegister();

        Assert.NotNull(register.TryAdd("A", 2));
        Assert.NotNull(register.TryAdd("B", 2));
        Assert.Null(register.TryAdd("C", 2));
        Assert.Equal(2, register.ConnectedCount);
    }

    /// <summary>A thousand sign-ins without a seat leave the register empty.</summary>
    [Fact]
    public void AThousandSignInsWithoutASeatLeaveTheRegisterEmpty()
    {
        var register = new PlayerRegister();

        for (int index = 0; index < 1000; index++)
        {
            register.Disconnect(register.TryAdd("Stranger", 12)!.Value);
        }

        Assert.Empty(register.Players());
        Assert.Equal(0, register.ConnectedCount);
    }

    /// <summary>A player with a token is kept as away when their connection ends, and can rejoin with the token.</summary>
    [Fact]
    public void APlayerWithATokenIsKeptAsAway()
    {
        var register = new PlayerRegister();
        PlayerConnection first = register.TryAdd("A", 12)!.Value;
        byte[] token = register.IssueToken(first.PlayerId)!;

        register.Disconnect(first);

        PlayerSnapshot kept = Assert.Single(register.Players());
        Assert.False(kept.Connected);
        Assert.True(kept.HasToken);
        Assert.Equal(token, register.TokenOf(first.PlayerId));
        Assert.NotNull(register.TryRejoin(first.PlayerId));
        Assert.True(Assert.Single(register.Players()).Connected);
    }

    /// <summary>The end of an old connection does not mark a player away after a newer one took over.</summary>
    [Fact]
    public void TheEndOfAnOldConnectionDoesNotMarkTheNewOneAway()
    {
        var register = new PlayerRegister();
        PlayerConnection first = register.TryAdd("A", 12)!.Value;
        register.IssueToken(first.PlayerId);
        PlayerConnection second = register.TryRejoin(first.PlayerId)!.Value;

        register.Disconnect(first);

        Assert.True(Assert.Single(register.Players()).Connected);
        register.Disconnect(second);
        Assert.False(Assert.Single(register.Players()).Connected);
    }

    /// <summary>Ending a token forgets an away player, and a player without a token cannot rejoin.</summary>
    [Fact]
    public void EndingATokenForgetsAnAwayPlayer()
    {
        var register = new PlayerRegister();
        PlayerConnection first = register.TryAdd("A", 12)!.Value;
        register.IssueToken(first.PlayerId);
        register.Disconnect(first);

        register.EndToken(first.PlayerId);

        Assert.Empty(register.Players());
        Assert.Null(register.TryRejoin(first.PlayerId));
        Assert.Null(register.TokenOf(first.PlayerId));
    }

    /// <summary>Players are listed in the order they signed in, and a new token replaces the old one.</summary>
    [Fact]
    public void PlayersKeepTheirOrderAndANewTokenReplacesTheOld()
    {
        var register = new PlayerRegister();
        PlayerConnection a = register.TryAdd("A", 12)!.Value;
        register.TryAdd("B", 12);
        byte[] first = register.IssueToken(a.PlayerId)!;
        byte[] second = register.IssueToken(a.PlayerId, 2)!;

        Assert.Equal(["A", "B"], register.Players().Select(player => player.Name));
        Assert.NotEqual(first, second);
        Assert.Equal(second, register.TokenOf(a.PlayerId));
        Assert.Null(register.IssueToken("nobody"));
    }

    /// <summary>A seat is kept for one player, who gets a token with it and keeps it when they drop.</summary>
    [Fact]
    public void ASeatIsKeptForItsPlayerWithAToken()
    {
        var register = new PlayerRegister();
        PlayerConnection a = register.TryAdd("A", 12)!.Value;
        PlayerConnection b = register.TryAdd("B", 12)!.Value;

        Assert.True(register.TryTakeSeat(a.PlayerId, new SeatId(1), out byte[]? token));
        Assert.False(register.TryTakeSeat(b.PlayerId, new SeatId(1), out byte[]? refused));
        Assert.True(register.TryTakeSeat(a.PlayerId, new SeatId(1), out byte[]? again));

        Assert.Equal(32, token!.Length);
        Assert.Null(refused);
        Assert.Null(again);
        Assert.Equal(a.PlayerId, register.HolderOf(new SeatId(1)));
        register.Disconnect(a);
        Assert.Equal(new SeatId(1), register.SeatOf(a.PlayerId));
        Assert.Equal(a.PlayerId, register.HolderOf(new SeatId(1)));
        Assert.Equal(new SeatId(1), register.Players().Single(player => player.Id == a.PlayerId).Seat);
    }

    /// <summary>Giving up the seat ends the token and the seat, and forgets a player who is away.</summary>
    [Fact]
    public void GivingUpTheSeatEndsTheTokenAndTheSeat()
    {
        var register = new PlayerRegister();
        PlayerConnection a = register.TryAdd("A", 12)!.Value;
        PlayerConnection b = register.TryAdd("B", 12)!.Value;
        register.TryTakeSeat(a.PlayerId, new SeatId(1), out _);
        register.TryTakeSeat(b.PlayerId, new SeatId(2), out _);
        register.Disconnect(a);

        register.EndToken(a.PlayerId);
        register.EndToken(b.PlayerId);

        Assert.Null(register.TryRejoin(a.PlayerId));
        Assert.Null(register.HolderOf(new SeatId(1)));
        Assert.Null(register.SeatOf(b.PlayerId));
        Assert.Null(register.TokenOf(b.PlayerId));
        Assert.DoesNotContain(register.Players(), player => player.Id == a.PlayerId);
        Assert.Contains(register.Players(), player => player.Id == b.PlayerId);
        Assert.False(register.TryTakeSeat("nobody", new SeatId(3), out _));
    }
}
