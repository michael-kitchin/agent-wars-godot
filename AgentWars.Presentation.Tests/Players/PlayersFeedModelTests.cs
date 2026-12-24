using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Players;

/// <summary>Checks how the host's messages join into rows, questions and leave kinds.</summary>
/// <remarks>
/// <para>Purpose: The rows, the drop question and the leave kind are decided in one place, so each rule is tested here.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlayersFeedModelTests
{
    /// <summary>Builds a feed of four seats: the host's own, a connected player, an away player and an AI side.</summary>
    /// <remarks>
    /// <para>Purpose: A shared feed for the tests.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: Seat 3 is away and waited for. Seat 4 has cost 1.5 dollars.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static PlayersFeed Feed(bool hosting = true, bool control = true, bool question = true, bool canAnswer = true, int? own = 1, bool standInUnknown = false, string? standIn = null) => new(
        [new(1, "Ann", LobbyPresenceInput.Connected, false, false, null), new(2, "Bob", LobbyPresenceInput.Connected, false, false, 44), new(3, "Cy", LobbyPresenceInput.Away, false, false, null)],
        [new(1, false, "N. America", "Ann", false), new(2, false, "S. America", "Bob", false), new(3, false, "Oceania", "Cy", false), new(4, true, "E. Asia", null, false)],
        [new(4, "vendor/model", 1.5, 3)],
        new PlayersFeedPause(true, [3], question, canAnswer),
        new PlayersFeedContext { OwnSeat = own, Hosting = hosting, YouControl = control, Dedicated = false, DoorOpen = true, JoinAddress = "host:1", Turn = 15, InBattle = false, StandIn = standIn, StandInUnknown = standInUnknown });

    /// <summary>Humans show their name and region, and an AI side shows its model and what it cost.</summary>
    [Fact]
    public void RowsJoinTheMessagesInSeatOrder()
    {
        PlayersFeedView view = PlayersFeedModel.Of(Feed());

        Assert.Equal([1, 2, 3, 4], view.Tab.Rows.Select(row => row.Seat));
        Assert.Equal("You", view.Tab.Rows[0].Name);
        Assert.Contains("Host", view.Tab.Rows[0].Badges);
        Assert.Contains("N. America", view.Tab.Rows[0].Detail, StringComparison.Ordinal);
        Assert.Equal("E. Asia", view.Tab.Rows[3].Name);
        Assert.Contains("$1.50", view.Tab.Rows[3].Detail, StringComparison.Ordinal);
        Assert.True(view.Tab.Rows[2].Highlight);
    }

    /// <summary>A client that is not in control sees the costs and no controls.</summary>
    [Fact]
    public void CostsShowToEveryoneAndControlsOnlyToTheOneInControl()
    {
        PlayersFeedView guest = PlayersFeedModel.Of(Feed(hosting: false, control: false, own: 2, canAnswer: false));

        Assert.Contains("$1.50", guest.Tab.Rows[3].Detail, StringComparison.Ordinal);
        Assert.Empty(guest.Tab.Controls);
        Assert.All(guest.Tab.Rows, row => Assert.False(row.Actions.CanRemove || row.Actions.CanRelease || row.Actions.ShowWaitSwitch));
        Assert.DoesNotContain(guest.Tab.Rows, row => row.Badges.Contains("Host"));
    }

    /// <summary>The person in control gets the wait switch, release and remove for the seat that is away.</summary>
    [Fact]
    public void ControlGivesTheRowActionsOfAnAwaySeat()
    {
        RowActions actions = PlayersFeedModel.Of(Feed()).Tab.Rows[2].Actions;

        Assert.True(actions.ShowWaitSwitch);
        Assert.True(actions.WaitOn);
        Assert.True(actions.CanRelease);
        Assert.True(actions.CanRemove);
    }

    /// <summary>The question opens only for a client that may answer, and names the seat that dropped.</summary>
    [Fact]
    public void TheDropQuestionOpensOnlyForAClientThatMayAnswer()
    {
        PlayersFeedView open = PlayersFeedModel.Of(Feed(standIn: "Model · Balanced"));
        PlayersFeedView cannot = PlayersFeedModel.Of(Feed(canAnswer: false));
        PlayersFeedView closed = PlayersFeedModel.Of(Feed(question: false));

        Assert.NotNull(open.Drop);
        Assert.Equal(3, open.DropSeat);
        Assert.Equal("Cy dropped out", open.Drop!.Title);
        Assert.True(open.Drop.Options.Single(option => option.Kind == DropAnswerKind.StandIn).Enabled);
        Assert.Null(cannot.Drop);
        Assert.Null(closed.Drop);
    }

    /// <summary>Without a stand-in set up the hosting computer disables that answer, and a guest leaves the host to refuse it.</summary>
    [Fact]
    public void TheStandInAnswerFollowsWhatTheComputerKnows()
    {
        DropOption host = PlayersFeedModel.Of(Feed()).Drop!.Options.Single(option => option.Kind == DropAnswerKind.StandIn);
        DropOption guest = PlayersFeedModel.Of(Feed(standInUnknown: true)).Drop!.Options.Single(option => option.Kind == DropAnswerKind.StandIn);

        Assert.False(host.Enabled);
        Assert.True(guest.Enabled);
    }

    /// <summary>The leave kind follows the role and who else holds a seat.</summary>
    [Fact]
    public void TheLeaveKindFollowsTheRole()
    {
        Assert.Equal(LeaveKind.Guest, PlayersFeedModel.LeaveOf(Feed(hosting: false, own: 2)));
        Assert.Equal(LeaveKind.HostWithGuests, PlayersFeedModel.LeaveOf(Feed()));
        PlayersFeed alone = Feed() with { Humans = [new(1, "Ann", LobbyPresenceInput.Connected, false, false, null), new(2, null, LobbyPresenceInput.Open, false, false, null)] };
        Assert.Equal(LeaveKind.Solo, PlayersFeedModel.LeaveOf(alone));
    }

    /// <summary>A seat that the stand-in plays shows its cost and its stand-in tag.</summary>
    [Fact]
    public void AStandInSeatShowsItsCost()
    {
        PlayersFeed feed = Feed() with
        {
            Humans = [new(1, "Ann", LobbyPresenceInput.Connected, false, false, null), new(3, "Cy", LobbyPresenceInput.Away, true, false, null)],
            Commanders = [new(3, "vendor/model", 0.25, 1)],
        };

        PlayersRowView row = PlayersFeedModel.Of(feed).Tab.Rows[2];

        Assert.Contains("Stand-in", row.Badges);
        Assert.Contains("$0.25", row.Detail, StringComparison.Ordinal);
    }

    /// <summary>The host's flag for a seat reaches the row's actions for the player in control only.</summary>
    /// <remarks>
    /// <para>Purpose: The flag travels from the players message through the feed into the row.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Seat 3 offers Give to AI to the player in control and not to a guest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHostsHandToAiFlagReachesTheRow()
    {
        PlayersFeed flagged = Feed() with { Humans = [.. Feed().Humans.Select(human => human.Seat == 3 ? human with { CanHandToAi = true } : human)] };

        PlayersFeedView control = PlayersFeedModel.Of(flagged);
        PlayersFeedView guest = PlayersFeedModel.Of(flagged with { Context = flagged.Context with { YouControl = false, Hosting = false, OwnSeat = 2 } });

        Assert.Equal([false, false, true, false], control.Tab.Rows.Select(row => row.Actions.CanHandToAi));
        Assert.DoesNotContain(guest.Tab.Rows, row => row.Actions.CanHandToAi);
    }
}
