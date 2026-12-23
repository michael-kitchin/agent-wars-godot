using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Players;

/// <summary>Checks that one seat has one name in the Players tab, the drop question and the banners.</summary>
/// <remarks>
/// <para>Purpose: A loaded match keeps the side's name "Player 2" while the person signs in as "Halyard", so the top bar and the Players tab disagreed. These tests fix the side's name as the one name and show who plays it beside it.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatNamingTests
{
    /// <summary>Builds a feed of two humans, the second away, with the side names the top bar would show.</summary>
    /// <remarks>
    /// <para>Purpose: A shared feed.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: Seat 2 is away. The people are called what their sides are called unless a test sets another name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="secondPerson">The name that the second person signed in with.</param>
    private static PlayersFeed Feed(string secondPerson) => new(
        [new(1, "Ann", LobbyPresenceInput.Connected, false, false, null), new(2, secondPerson, LobbyPresenceInput.Away, false, false, null)],
        [new(1, false, "N. America", "Ann", false, "Ann"), new(2, false, "S. America", "Player 2", false, "Player 2")],
        [],
        new PlayersFeedPause(true, [2], true, true),
        new PlayersFeedContext { OwnSeat = 1, Hosting = true, YouControl = true, Dedicated = false, DoorOpen = true, JoinAddress = "host:1", Turn = 4, InBattle = false, StandIn = null, StandInUnknown = false });

    /// <summary>The row, the drop question and the banner all call the seat by its side's name, and say who plays it.</summary>
    [Fact]
    public void ARowTheQuestionAndTheBannerShareOneName()
    {
        PlayersFeed feed = Feed("Halyard");

        PlayersFeedView view = PlayersFeedModel.Of(feed);
        MatchBannersInput banners = BannersFeed.Of(feed, new BannerConnection(ConnectionStateInput.Connected, 0, 10, null), null, null);

        Assert.Equal("Player 2", view.Tab.Rows[1].Name);
        Assert.StartsWith("Played by Halyard", view.Tab.Rows[1].Detail, StringComparison.Ordinal);
        Assert.Equal("Halyard (Player 2) dropped out", view.Drop!.Title);
        Assert.Equal(["Halyard (Player 2)"], banners.Pause.WaitedNames);
        Assert.Equal(["Halyard (Player 2)"], banners.DroppedNames);
    }

    /// <summary>A person whose name is the side's name is not named twice.</summary>
    [Fact]
    public void ASeatWhoseNamesAgreeIsNamedOnce()
    {
        PlayersFeed feed = Feed("Player 2");

        PlayersFeedView view = PlayersFeedModel.Of(feed);

        Assert.Equal("Player 2", view.Tab.Rows[1].Name);
        Assert.Equal("Human", view.Tab.Rows[1].Detail.Split(" · ")[0]);
        Assert.Equal("Player 2 dropped out", view.Drop!.Title);
        Assert.Null(SeatNaming.PlayedBy(feed, 2));
    }
}
