using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Players;

/// <summary>Checks the Players tab for each role.</summary>
/// <remarks>
/// <para>Purpose: Checks the Players tab for each role.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlayersTabModelTests
{
    /// <summary>Builds a row.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test to the fields it is about.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A human seat that is connected, unless told otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static PlayerRowInput Row(int seat, string? name, LobbyPresenceInput presence = LobbyPresenceInput.Connected, bool standIn = false, bool knockedOut = false) =>
        new() { Seat = seat, Name = name, Kind = PlayerKindInput.Human, Presence = presence, StandIn = standIn, KnockedOut = knockedOut, RoundTripMilliseconds = null, IsYou = false, IsHostSeat = false, HomeName = null, Model = null, CostUsd = null, Consultations = 0, Waiting = false };

    /// <summary>Builds the four seats of the mockup and a tab for one role.</summary>
    /// <remarks>
    /// <para>Purpose: A shared tab for the tests.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The host's own seat, a connected player, an away player waited for, and an AI commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static PlayersTabInput Tab(bool youControl, bool youHost = false, bool dedicated = false, bool doorOpen = true) =>
        new()
        {
            Rows = [
                new PlayerRowInput { Seat = 1, Name = "Michael", Kind = PlayerKindInput.Human, Presence = LobbyPresenceInput.Connected, StandIn = false, KnockedOut = false, RoundTripMilliseconds = null, IsYou = true, IsHostSeat = true, HomeName = "N. America", Model = null, CostUsd = null, Consultations = 0, Waiting = false },
                new PlayerRowInput { Seat = 2, Name = "Corsair", Kind = PlayerKindInput.Human, Presence = LobbyPresenceInput.Connected, StandIn = false, KnockedOut = false, RoundTripMilliseconds = 44, IsYou = false, IsHostSeat = false, HomeName = "S. America", Model = null, CostUsd = null, Consultations = 0, Waiting = false },
                new PlayerRowInput { Seat = 3, Name = "Halyard", Kind = PlayerKindInput.Human, Presence = LobbyPresenceInput.Away, StandIn = false, KnockedOut = false, RoundTripMilliseconds = null, IsYou = false, IsHostSeat = false, HomeName = "Oceania", Model = null, CostUsd = null, Consultations = 0, Waiting = true },
                new PlayerRowInput { Seat = 4, Name = "E. Asia", Kind = PlayerKindInput.Ai, Presence = LobbyPresenceInput.Open, StandIn = false, KnockedOut = false, RoundTripMilliseconds = null, IsYou = false, IsHostSeat = false, HomeName = "Eastern Asia", Model = "google/gemini", CostUsd = 0.12, Consultations = 3, Waiting = false },
            ],
            YouControl = youControl,
            YouHost = youHost,
            Dedicated = dedicated,
            DoorOpen = doorOpen,
            JoinAddress = "192.168.1.20:47800",
            Paused = false,
        };

    /// <summary>Rows are in seat order, with the cost of AI commanders for everyone.</summary>
    /// <remarks>
    /// <para>Purpose: Rows are in seat order, with the cost of AI commanders for everyone.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryRowIsWordedAndAIRowsShowCostToEveryone()
    {
        PlayersTabView view = PlayersTabModel.Of(Tab(youControl: false));
        Assert.Equal([1, 2, 3, 4], view.Rows.Select(row => row.Seat));
        Assert.Equal(["You", "Corsair", "Halyard", "E. Asia"], view.Rows.Select(row => row.Name));
        Assert.Equal("Human · N. America", view.Rows[0].Detail);
        Assert.DoesNotContain("Human · Human", view.Rows.Select(row => row.Detail));
        Assert.Equal("google/gemini · Eastern Asia · Cost so far $0.12 · 3 consultations", view.Rows[3].Detail);
        Assert.Equal(["Host"], view.Rows[0].Badges);
        Assert.Equal(["AI"], view.Rows[3].Badges);
        Assert.Equal("44 ms", view.Rows[1].Right);
        Assert.Equal("Away", view.Rows[2].Right);
    }

    /// <summary>A player without control sees no actions and no host controls.</summary>
    /// <remarks>
    /// <para>Purpose: A player without control sees no actions and no host controls.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARowWithoutControlHasNoButtonsAndNoHostArea()
    {
        PlayersTabView view = PlayersTabModel.Of(Tab(youControl: false));
        Assert.All(view.Rows, row => Assert.False(row.Actions.CanRelease || row.Actions.CanRemove || row.Actions.ShowWaitSwitch));
        Assert.Empty(view.Controls);
        Assert.Null(view.DoorNote);
    }

    /// <summary>Control acts on other people only.</summary>
    /// <remarks>
    /// <para>Purpose: Control acts on other people only.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ControlMayReleaseAndRemoveButNotItselfOrAnAiSeat()
    {
        PlayersTabView view = PlayersTabModel.Of(Tab(youControl: true));
        Assert.False(view.Rows[0].Actions.CanRemove);
        Assert.True(view.Rows[1].Actions.CanRemove);
        Assert.False(view.Rows[1].Actions.CanRelease);
        Assert.True(view.Rows[2].Actions.CanRelease);
        Assert.True(view.Rows[2].Actions.CanRemove);
        Assert.True(view.Rows[2].Actions.ShowWaitSwitch);
        Assert.True(view.Rows[2].Actions.WaitOn);
        Assert.True(view.Rows[2].Highlight);
        Assert.Equal(new RowActions(false, false, false, false), view.Rows[3].Actions);
    }

    /// <summary>Save match is shown but disabled.</summary>
    /// <remarks>
    /// <para>Purpose: Save match is shown but disabled.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SaveMatchStaysDisabledAndSaysTheHostSavesByItself()
    {
        PlayersControl save = PlayersTabModel.Of(Tab(youControl: true)).Controls.Single(control => control.Kind == PlayersControlKind.SaveMatch);
        Assert.False(save.Enabled);
        Assert.Equal("The host saves the match by itself, every turn.", save.Tip);
    }

    /// <summary>Only the host player's own client has Open to players, and a closed door is said plainly.</summary>
    /// <remarks>
    /// <para>Purpose: Only the host player's own client has Open to players, and a closed door is said plainly.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHostPlayerCanOpenTheDoorAndIsToldWhenItIsClosed()
    {
        PlayersTabView closed = PlayersTabModel.Of(Tab(youControl: true, youHost: true, doorOpen: false));
        Assert.Equal(PlayersControlKind.OpenToPlayers, closed.Controls[^1].Kind);
        Assert.Equal("Open to players", closed.Controls[^1].Label);
        Assert.Contains("Nobody can join or come back", closed.DoorNote, StringComparison.Ordinal);
        Assert.False(closed.Controls.Single(control => control.Kind == PlayersControlKind.CopyJoinAddress).Enabled);
        PlayersTabView open = PlayersTabModel.Of(Tab(youControl: true, youHost: true, doorOpen: true));
        Assert.Equal(PlayersControlKind.StopLettingIn, open.Controls[^1].Kind);
        Assert.Null(open.DoorNote);
        Assert.True(open.Controls.Single(control => control.Kind == PlayersControlKind.CopyJoinAddress).Enabled);
    }

    /// <summary>A dedicated host shows no Open to players.</summary>
    /// <remarks>
    /// <para>Purpose: A dedicated host shows no Open to players.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADedicatedHostHasNoDoorControlsForAnyone()
    {
        PlayersTabView view = PlayersTabModel.Of(Tab(youControl: true, dedicated: true));
        Assert.DoesNotContain(view.Controls, control => control.Kind is PlayersControlKind.OpenToPlayers or PlayersControlKind.StopLettingIn);
        Assert.Null(view.DoorNote);
    }

    /// <summary>A stand-in seat reads as a person's, marked, with its cost.</summary>
    /// <remarks>
    /// <para>Purpose: A stand-in seat reads as a person's, marked, with its cost.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStandInSeatIsAPersonsWithAMarkAndItsCostShows()
    {
        PlayerRowInput standIn = Row(2, "Corsair", standIn: true) with { Model = "m", CostUsd = 0.5, Consultations = 1 };
        PlayersRowView row = PlayersTabModel.Of(Tab(false) with { Rows = [standIn] }).Rows[0];
        Assert.Equal(["Stand-in"], row.Badges);
        Assert.Equal("Stand-in commander plays this seat · Cost so far $0.50 · 1 consultation", row.Detail);
    }

    /// <summary>Open and knocked-out seats have their words.</summary>
    /// <remarks>
    /// <para>Purpose: Open and knocked-out seats have their words.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOpenSeatAndAKnockedOutSeatAreWorded()
    {
        PlayerRowInput open = Row(5, null, presence: LobbyPresenceInput.Open);
        PlayerRowInput knocked = Row(6, "Dax", knockedOut: true);
        PlayersTabView view = PlayersTabModel.Of(Tab(true) with { Rows = [open, knocked] });
        Assert.Equal("Open seat", view.Rows[0].Name);
        Assert.Equal("Open", view.Rows[0].Right);
        Assert.False(view.Rows[0].Actions.CanRemove);
        Assert.Equal("Knocked out", view.Rows[1].Right);
    }

    /// <summary>The cost format.</summary>
    /// <remarks>
    /// <para>Purpose: The cost format.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CostsAreWordedWithTwoDecimalsAndNeverNegative()
    {
        Assert.Equal("$0.00", PlayersTabModel.Cost(0));
        Assert.Equal("$12.35", PlayersTabModel.Cost(12.345));
        Assert.Equal("$0.00", PlayersTabModel.Cost(-1));
    }

    /// <summary>Give to AI shows only to the player in control, on a seat that the host flagged.</summary>
    /// <remarks>
    /// <para>Purpose: The host decides which seats can go to the AI, and the client only adds "and you are in control".</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The button shows on an open row and an away row that carry the flag, beside Release seat on the away row. A guest sees none, and an unflagged row has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GiveToAiShowsOnlyToControlOnFlaggedSeats()
    {
        PlayerRowInput[] rows =
        [
            new PlayerRowInput { Seat = 1, Name = "Michael", Kind = PlayerKindInput.Human, Presence = LobbyPresenceInput.Connected, StandIn = false, KnockedOut = false, RoundTripMilliseconds = null, IsYou = true, IsHostSeat = true, HomeName = "N. America", Model = null, CostUsd = null, Consultations = 0, Waiting = false },
            new PlayerRowInput { Seat = 2, Name = null, Kind = PlayerKindInput.Human, Presence = LobbyPresenceInput.Open, StandIn = false, KnockedOut = false, RoundTripMilliseconds = null, IsYou = false, IsHostSeat = false, HomeName = "S. America", Model = null, CostUsd = null, Consultations = 0, Waiting = false, CanHandToAi = true },
            new PlayerRowInput { Seat = 3, Name = "Halyard", Kind = PlayerKindInput.Human, Presence = LobbyPresenceInput.Away, StandIn = false, KnockedOut = false, RoundTripMilliseconds = null, IsYou = false, IsHostSeat = false, HomeName = "Oceania", Model = null, CostUsd = null, Consultations = 0, Waiting = true, CanHandToAi = true },
            new PlayerRowInput { Seat = 4, Name = "Corsair", Kind = PlayerKindInput.Human, Presence = LobbyPresenceInput.Away, StandIn = false, KnockedOut = false, RoundTripMilliseconds = null, IsYou = false, IsHostSeat = false, HomeName = "Africa", Model = null, CostUsd = null, Consultations = 0, Waiting = false },
        ];

        PlayersTabView control = PlayersTabModel.Of(new PlayersTabInput { Rows = [.. rows], YouControl = true, YouHost = true, Dedicated = false, DoorOpen = true, JoinAddress = "host:1", Paused = false });
        PlayersTabView guest = PlayersTabModel.Of(new PlayersTabInput { Rows = [.. rows], YouControl = false, YouHost = false, Dedicated = false, DoorOpen = true, JoinAddress = "host:1", Paused = false });

        Assert.Equal([false, true, true, false], control.Rows.Select(row => row.Actions.CanHandToAi));
        Assert.False(control.Rows[1].Actions.CanRelease);
        Assert.True(control.Rows[2].Actions.CanRelease);
        Assert.Equal("S. America", control.Rows[1].HomeName);
        Assert.DoesNotContain(guest.Rows, row => row.Actions.CanHandToAi);
    }

    /// <summary>An away row and an AI row word the time since the client's own start marks.</summary>
    /// <remarks>
    /// <para>Purpose: The host sends elapsed times and the client adds its own, so "Away 0:41" and "last consult 0:12 ago" grow without another message.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: The words follow the clock that is passed in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ElapsedTimesGrowWithTheClientsClock()
    {
        PlayerRowInput away = Row(3, "Halyard", LobbyPresenceInput.Away) with { AwayStartedAtMilliseconds = 1_000 };
        PlayerRowInput ai = new PlayerRowInput { Seat = 4, Name = "E. Asia", Kind = PlayerKindInput.Ai, Presence = LobbyPresenceInput.Open, StandIn = false, KnockedOut = false, RoundTripMilliseconds = null, IsYou = false, IsHostSeat = false, HomeName = "Eastern Asia", Model = "google/gemini", CostUsd = 0.12, Consultations = 3, Waiting = false, ConsultedAtMilliseconds = 10_000 };
        PlayersTabInput input = new PlayersTabInput { Rows = [away, ai], YouControl = false, YouHost = false, Dedicated = false, DoorOpen = true, JoinAddress = null, Paused = false };

        PlayersTabView first = PlayersTabModel.Of(input with { NowMilliseconds = 42_000 });
        Assert.Equal("Away 0:41", first.Rows[0].Right);
        Assert.EndsWith("3 consultations · last consult 0:32 ago", first.Rows[1].Detail, StringComparison.Ordinal);

        PlayersTabView later = PlayersTabModel.Of(input with { NowMilliseconds = 62_000 });
        Assert.Equal("Away 1:01", later.Rows[0].Right);
        Assert.EndsWith("last consult 0:52 ago", later.Rows[1].Detail, StringComparison.Ordinal);
    }

    /// <summary>A row with no time keeps its old words.</summary>
    /// <remarks>
    /// <para>Purpose: An older host sends no elapsed time.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: "Away" alone, and no consultation time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARowWithNoTimeKeepsItsWords()
    {
        PlayersTabView view = PlayersTabModel.Of(new PlayersTabInput { Rows = [Row(3, "Halyard", LobbyPresenceInput.Away)], YouControl = false, YouHost = false, Dedicated = false, DoorOpen = true, JoinAddress = null, Paused = false, NowMilliseconds = 5_000 });
        Assert.Equal("Away", view.Rows[0].Right);
    }

    /// <summary>The clock text at its edges.</summary>
    /// <remarks>
    /// <para>Purpose: m:ss under an hour and h:mm:ss from it, with the seconds floored.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: 0:00, 0:41, 59:59 and 1:00:00.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(-5, "0:00")]
    [InlineData(999, "0:00")]
    [InlineData(41_000, "0:41")]
    [InlineData(3_599_999, "59:59")]
    [InlineData(3_600_000, "1:00:00")]
    public void ElapsedTextIsAClock(long milliseconds, string expected) => Assert.Equal(expected, ElapsedText.Clock(milliseconds));
}
