using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Tests the wording of what the lobby waits for.</summary>
/// <remarks>
/// <para>Purpose: Each fact of the host must read as one sentence that names the player or the seat, and an empty seat reads differently on a host with a player and on a dedicated host.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyWaitingTests
{
    /// <summary>A player without a home is named.</summary>
    [Fact]
    public void ASeatWithoutAHomeNamesThePlayer() =>
        Assert.Equal("Waiting for Halyard to pick a home region", LobbyWaiting.Sentence(new LobbyWaitInput(WaitingKind.NeedsHome, 2, "Halyard"), false));

    /// <summary>A player who is away is named, with the way out.</summary>
    [Fact]
    public void AnAwayPlayerIsNamedWithTheWayOut() =>
        Assert.Equal("Waiting for Keel to come back, or for the seat to be released", LobbyWaiting.Sentence(new LobbyWaitInput(WaitingKind.PlayerAway, 3, "Keel"), true));

    /// <summary>An empty seat tells the host player what to do, and tells a dedicated host that it will be left out.</summary>
    [Fact]
    public void AnEmptySeatReadsDifferentlyOnADedicatedHost()
    {
        var empty = new LobbyWaitInput(WaitingKind.SeatEmpty, 4, null);

        Assert.Equal("Seat 4 has no player. Close it or give it to an AI commander", LobbyWaiting.Sentence(empty, false));
        Assert.Equal("Seat 4 has no player and will be left out", LobbyWaiting.Sentence(empty, true));
    }

    /// <summary>The count of sides and a missing name read as plain sentences.</summary>
    [Fact]
    public void TwoSidesAndAMissingNameRead()
    {
        Assert.Equal("At least two sides are needed", LobbyWaiting.Sentence(new LobbyWaitInput(WaitingKind.NeedsTwoSides, 0, null), false));
        Assert.Equal("Waiting for the player to pick a home region", LobbyWaiting.Sentence(new LobbyWaitInput(WaitingKind.NeedsHome, 1, " "), false));
    }

    /// <summary>The footer keeps the order of the host and is empty when nothing holds the start back.</summary>
    [Fact]
    public void TheFooterKeepsTheOrder()
    {
        LobbyWaitInput[] reasons = [new(WaitingKind.NeedsHome, 1, "A"), new(WaitingKind.PlayerAway, 2, "B")];

        Assert.Equal(["Waiting for A to pick a home region", "Waiting for B to come back, or for the seat to be released"], LobbyWaiting.Describe(reasons, false));
        Assert.Empty(LobbyWaiting.Describe([], false));
    }

    /// <summary>Several empty seats, several players picking a home and several away are each said once.</summary>
    [Fact]
    public void SeveralOfAKindAreSaidOnce()
    {
        LobbyWaitInput[] empties = [new(WaitingKind.SeatEmpty, 2, null), new(WaitingKind.SeatEmpty, 4, null), new(WaitingKind.SeatEmpty, 5, null), new(WaitingKind.SeatEmpty, 6, null)];
        LobbyWaitInput[] homes = [new(WaitingKind.NeedsHome, 1, "Ann"), new(WaitingKind.NeedsHome, 3, "Bob")];
        LobbyWaitInput[] away = [new(WaitingKind.PlayerAway, 1, "Ann"), new(WaitingKind.PlayerAway, 2, "Bob"), new(WaitingKind.PlayerAway, 3, "Cy")];

        Assert.Equal(["Seats 2, 4, 5 and 6 have no player. Close them or give them to an AI commander"], LobbyWaiting.Describe(empties, false));
        Assert.Equal(["Seats 2, 4, 5 and 6 have no player and will be left out"], LobbyWaiting.Describe(empties, true));
        Assert.Equal(["Waiting for Ann and Bob to pick a home region"], LobbyWaiting.Describe(homes, false));
        Assert.Equal(["Waiting for Ann, Bob and Cy to come back, or for their seats to be released"], LobbyWaiting.Describe(away, false));
        Assert.Equal(2, LobbyWaiting.Describe([.. homes, .. empties], false).Length);
    }

    /// <summary>The question names one empty seat or several.</summary>
    [Fact]
    public void TheQuestionNamesTheEmptySeats()
    {
        Assert.Equal("Seat 3 has no player. Start without it? That side is left out of the match, and the seats after it move up.", LobbyWaiting.ConfirmQuestion([new(WaitingKind.SeatEmpty, 3, null)]));
        Assert.Contains("standing orders", LobbyWaiting.ConfirmQuestion([new(WaitingKind.SeatEmpty, 3, null)], loaded: true), StringComparison.Ordinal);
        Assert.Equal("Seats 3, 5 have no player. Start without them? Those sides are left out of the match, and the seats after them move up.", LobbyWaiting.ConfirmQuestion([new(WaitingKind.SeatEmpty, 3, null), new(WaitingKind.NeedsHome, 4, "X"), new(WaitingKind.SeatEmpty, 5, null)]));
    }
}
