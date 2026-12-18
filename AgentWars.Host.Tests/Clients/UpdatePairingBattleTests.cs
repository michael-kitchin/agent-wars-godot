using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Tests that the pairing gives battle updates in arrival order.</summary>
/// <remarks>
/// <para>Purpose: A battle update must neither wait for a view nor be dropped.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UpdatePairingBattleTests
{
    /// <summary>A battle update comes out unchanged and at once.</summary>
    [Fact]
    public void ABattleUpdateComesOutUnchanged()
    {
        var notice = new BattleNotice(Owner.Of(new SeatId(1)), Owner.Of(new SeatId(2)), ["Europe"], true) { EndReason = BattleEndReason.Quiet };
        var pairing = new UpdatePairing();

        BattleArrived arrived = Assert.IsType<BattleArrived>(pairing.Accept(new BattleUpdate(null, notice, null)));

        Assert.Null(arrived.View);
        Assert.Same(notice, arrived.Notice);
        Assert.Null(arrived.Playback);
    }

    /// <summary>A view that waits for its playback does not hold a battle update back.</summary>
    [Fact]
    public void AHeldViewDoesNotHoldABattleUpdateBack()
    {
        var pairing = new UpdatePairing();
        var notice = new BattleNotice(Owner.Of(new SeatId(1)), Owner.Of(new SeatId(2)), ImmutableArray<string>.Empty, false);

        Assert.IsType<BattleArrived>(pairing.Accept(new BattleUpdate(null, notice, null)));
        Assert.IsType<BattleArrived>(pairing.Accept(new BattleUpdate(null, notice, null)));
    }
}
