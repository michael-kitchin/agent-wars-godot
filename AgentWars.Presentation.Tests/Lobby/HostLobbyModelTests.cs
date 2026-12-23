using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.State;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Checks the multiplayer lobby for each role.</summary>
/// <remarks>
/// <para>Purpose: Checks the multiplayer lobby for each role.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostLobbyModelTests
{
    /// <summary>The options the tests start from.</summary>
    private static LobbySettingsInput Settings { get; } = new() { TurnTimerMinutes = 3, PlayerDrops = PlayerDrops.AskHost, PauseOnDisconnect = PauseOnDisconnect.AnyMatch, KnockedOutSee = KnockedOutSee.OwnView, HumanBeatLimit = 50, Battles = HumanBattles.Every };

    /// <summary>Builds the four seats of the mockup: the host, Corsair, Halyard who has not picked a home, and an AI.</summary>
    /// <remarks>
    /// <para>Purpose: A shared lobby for the tests.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: Four seats. With openSeat, seat 2 has no player.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<LobbySeatInput> Seats(bool openSeat = false, LobbyPresenceInput corsairPresence = LobbyPresenceInput.Connected) =>
    [
        new() { Number = 1, Kind = LobbySeatKindInput.Human, PlayerName = "Michael", Presence = LobbyPresenceInput.Connected, HomeId = "na", CommanderName = string.Empty, Model = null, NameFixed = false, HomeFixed = false, KnockedOut = false },
        openSeat
            ? new() { Number = 2, Kind = LobbySeatKindInput.Human, PlayerName = null, Presence = LobbyPresenceInput.Open, HomeId = null, CommanderName = string.Empty, Model = null, NameFixed = false, HomeFixed = false, KnockedOut = false }
            : new() { Number = 2, Kind = LobbySeatKindInput.Human, PlayerName = "Corsair", Presence = corsairPresence, HomeId = "sa", CommanderName = string.Empty, Model = null, NameFixed = false, HomeFixed = false, KnockedOut = false },
        new() { Number = 3, Kind = LobbySeatKindInput.Human, PlayerName = "Halyard", Presence = LobbyPresenceInput.Connected, HomeId = null, CommanderName = string.Empty, Model = null, NameFixed = false, HomeFixed = false, KnockedOut = false },
        new() { Number = 4, Kind = LobbySeatKindInput.Ai, PlayerName = null, Presence = LobbyPresenceInput.Open, HomeId = "ea", CommanderName = "E. Asia", Model = "google/gemini", NameFixed = false, HomeFixed = false, KnockedOut = false },
    ];

    /// <summary>Builds a lobby for one role.</summary>
    /// <remarks>
    /// <para>Purpose: A shared lobby for the tests.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A lobby with an open door on the Global map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static LobbyInput Lobby(bool youHost, bool youControl, int? yourSeat, bool dedicated = false) =>
        new() { MapName = "Global", Seats = Seats(), Settings = Settings, HostOpen = true, Waits = [], CanStart = true, StartNeedsConfirmation = false, YouControl = youControl, YouHost = youHost, Dedicated = dedicated, Loaded = false, YourSeat = yourSeat, HomeNames = new Dictionary<string, string> { ["na"] = "N. America", ["sa"] = "S. America", ["ea"] = "Eastern Asia" }, Chat = [] };

    /// <summary>The host player may change everything except its own seat's kind.</summary>
    /// <remarks>
    /// <para>Purpose: The host player may change everything except its own seat's kind.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHostSeesEveryControlAndTheSeatRowsInOrder()
    {
        HostLobbyView view = HostLobbyModel.Of(Lobby(youHost: true, youControl: true, yourSeat: 1));
        Assert.Equal("You are hosting", view.Role);
        Assert.True(view.Controls.CanChangeMap && view.Controls.CanChangeOptions && view.Controls.CanEditSeats && view.Controls.CanOpenDoor && view.Controls.CanLoad && view.Controls.CanStart);
        Assert.Equal([1, 2, 3, 4], view.Rows.Select(row => row.Number));
        Assert.Equal(["You", "Corsair", "Halyard", "E. Asia"], view.Rows.Select(row => row.Player));
        Assert.Equal("Human (host)", view.Rows[0].Seat);
        Assert.False(view.Rows[0].Controls.CanChangeKind);
        Assert.True(view.Rows[1].Controls.CanChangeKind);
        Assert.True(view.Rows[3].Controls.CanSetCommander);
    }

    /// <summary>Each seat state has its words and color.</summary>
    /// <remarks>
    /// <para>Purpose: Each seat state has its words and color.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStatusCellsReadReadyPickingAwayAndOpen()
    {
        HostLobbyView view = HostLobbyModel.Of(Lobby(youHost: true, youControl: true, yourSeat: 1));
        Assert.Equal(["Ready", "Ready", "Picking region", "Ready"], view.Rows.Select(row => row.Status));
        Assert.Equal("Choosing…", view.Rows[2].Home);
        Assert.Equal("N. America", view.Rows[0].Home);
        Assert.Equal(SeatTone.Waiting, view.Rows[2].Tone);
        HostLobbyView away = HostLobbyModel.Of(Lobby(youHost: true, youControl: true, yourSeat: 1) with { Seats = Seats(corsairPresence: LobbyPresenceInput.Away) });
        Assert.Equal("Away", away.Rows[1].Status);
        Assert.True(away.Rows[1].Controls.CanRelease);
        Assert.True(away.Rows[1].Controls.CanRemove);
        Assert.False(away.Rows[0].Controls.CanRemove);
    }

    /// <summary>A guest takes an open seat and sees locked options.</summary>
    /// <remarks>
    /// <para>Purpose: A guest takes an open seat and sees locked options.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AGuestWithoutASeatCanTakeAnOpenSeatButChangeNothingElse()
    {
        HostLobbyView view = HostLobbyModel.Of(Lobby(youHost: false, youControl: false, yourSeat: null) with { Seats = Seats(openSeat: true) });
        Assert.Equal("Joined", view.Role);
        Assert.True(view.Rows[1].Controls.CanTake);
        Assert.Equal(["Open seat"], view.Rows.Where(row => row.Number == 2).Select(row => row.Player));
        Assert.Equal("Open", view.Rows[1].Status);
        Assert.All(view.Options, option => Assert.False(option.Editable));
        Assert.False(view.Controls.CanChangeMap || view.Controls.CanEditSeats || view.Controls.CanOpenDoor || view.Controls.CanStart);
        Assert.Null(view.DefaultsNote);
    }

    /// <summary>The owner of a seat edits it, and a fixed name or home stays.</summary>
    /// <remarks>
    /// <para>Purpose: The owner of a seat edits it, and a fixed name or home stays.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AGuestWithASeatMayPickAHomeLeaveAndRenameUnlessFixed()
    {
        HostLobbyView view = HostLobbyModel.Of(Lobby(youHost: false, youControl: false, yourSeat: 3));
        Assert.True(view.Rows[2].Controls.CanPickHome && view.Rows[2].Controls.CanRename && view.Rows[2].Controls.CanLeave);
        Assert.False(view.Rows[1].Controls.CanPickHome);
        Assert.False(view.Rows[0].Controls.CanTake);
        LobbySeatInput fixedSeat = Seats()[2] with { NameFixed = true, HomeFixed = true };
        HostLobbyView fixedView = HostLobbyModel.Of(Lobby(youHost: false, youControl: false, yourSeat: 3) with { Seats = Seats().SetItem(2, fixedSeat) });
        Assert.False(fixedView.Rows[2].Controls.CanPickHome || fixedView.Rows[2].Controls.CanRename);
    }

    /// <summary>A player who holds a seat cannot take a second one.</summary>
    /// <remarks>
    /// <para>Purpose: A player who holds a seat cannot take a second one.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatedGuestCannotTakeAnotherSeat()
    {
        HostLobbyView view = HostLobbyModel.Of(Lobby(youHost: false, youControl: false, yourSeat: 3) with { Seats = Seats(openSeat: true) });
        Assert.All(view.Rows, row => Assert.False(row.Controls.CanTake));
    }

    /// <summary>On a dedicated host nobody edits the match, and only control starts it.</summary>
    /// <remarks>
    /// <para>Purpose: On a dedicated host nobody edits the match, and only control starts it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADedicatedHostRefusesTheHostOnlyControlsToEveryone()
    {
        HostLobbyView control = HostLobbyModel.Of(Lobby(youHost: false, youControl: true, yourSeat: 2, dedicated: true));
        Assert.Equal("Dedicated host", control.Role);
        Assert.True(control.Controls.CanStart);
        Assert.False(control.Controls.CanChangeOptions || control.Controls.CanEditSeats || control.Controls.CanOpenDoor || control.Controls.CanLoad);
        Assert.True(control.Rows[2].Controls.CanRemove);
        HostLobbyView other = HostLobbyModel.Of(Lobby(youHost: false, youControl: false, yourSeat: 3, dedicated: true));
        Assert.Equal(HostLobbyModel.WaitingForControl, other.Footer);
        Assert.All(other.Rows, row => Assert.False(row.Controls.CanRemove));
    }

    /// <summary>The footer holds the waiting sentences, and Start stays disabled.</summary>
    /// <remarks>
    /// <para>Purpose: The footer holds the waiting sentences, and Start stays disabled.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFooterNamesWhatStartWaitsFor()
    {
        HostLobbyView view = HostLobbyModel.Of(Lobby(youHost: true, youControl: true, yourSeat: 1) with { CanStart = false, Waits = [new(WaitingKind.NeedsHome, 3, "Halyard")] });
        Assert.Equal("Waiting for Halyard to pick a home region.", view.Footer);
        Assert.False(view.StartEnabled);
        HostLobbyView ready = HostLobbyModel.Of(Lobby(youHost: true, youControl: true, yourSeat: 1) with { CanStart = true });
        Assert.Equal("Everyone is ready", ready.Footer);
        Assert.True(ready.StartEnabled);
        Assert.Null(ready.StartQuestion);
    }

    /// <summary>A guest sees who starts the game and cannot press Start.</summary>
    /// <remarks>
    /// <para>Purpose: A guest sees who starts the game and cannot press Start.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AGuestWithoutControlReadsThatTheHostStarts()
    {
        HostLobbyView view = HostLobbyModel.Of(Lobby(youHost: false, youControl: false, yourSeat: 3) with { CanStart = true });
        Assert.Equal("Waiting for the host to start the game", view.Footer);
        Assert.False(view.StartEnabled);
    }

    /// <summary>A start with empty seats on a dedicated host carries a question.</summary>
    /// <remarks>
    /// <para>Purpose: A start with empty seats on a dedicated host carries a question.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStartThatLeavesSeatsOutAsksFirstAndNamesThem()
    {
        HostLobbyView view = HostLobbyModel.Of(Lobby(youHost: false, youControl: true, yourSeat: 2, dedicated: true) with { CanStart = true, StartNeedsConfirmation = true, Waits = [new(WaitingKind.SeatEmpty, 4, null), new(WaitingKind.SeatEmpty, 5, null)] });
        Assert.True(view.StartEnabled);
        Assert.Equal("Seats 4, 5 have no player. Start without them? Those sides are left out of the match, and the seats after them move up.", view.StartQuestion);
        Assert.NotEqual(HostLobbyModel.StartLabel, LobbyWaiting.ConfirmLabel);
        Assert.Contains("will be left out", view.WaitSentences[0], StringComparison.Ordinal);
    }

    /// <summary>The two message options show their values to a guest, and the AI seat does not say it is choosing.</summary>
    /// <remarks>
    /// <para>Purpose: A guest must read whether direct messages are revealed after the match, and an AI seat has no home to choose.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AGuestReadsTheMessageOptionsAndAnAiSeatHomeIsAssignedAtTheStart()
    {
        HostLobbyView view = HostLobbyModel.Of(Lobby(youHost: false, youControl: false, yourSeat: 3) with { Settings = Settings with { RevealDirectMessages = true } });
        Assert.Equal("On", view.Options.Single(row => row.Key == "RevealDirect").Value);
        Assert.Equal("Off", view.Options.Single(row => row.Key == "KnockedOutMessage").Value);
        Assert.All(view.Options, row => Assert.False(row.Editable));
        HostLobbyView ai = HostLobbyModel.Of(Lobby(youHost: false, youControl: false, yourSeat: 3) with { Seats = [new() { Number = 1, Kind = LobbySeatKindInput.Ai, PlayerName = null, Presence = LobbyPresenceInput.Open, HomeId = null, CommanderName = "Ada", Model = null, NameFixed = false, HomeFixed = false, KnockedOut = false }] });
        Assert.Equal("Assigned at the start", ai.Rows[0].Home);
    }

    /// <summary>The rows carry the New mark, and the beat limit follows the battles value.</summary>
    /// <remarks>
    /// <para>Purpose: The rows carry the New mark, and the beat limit follows the battles value.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOptionRowsAreTheNewOnesAndTheBeatLimitShowsOnlyForEveryBattle()
    {
        HostLobbyView every = HostLobbyModel.Of(Lobby(youHost: true, youControl: true, yourSeat: 1));
        Assert.Equal(["TurnTimer", "Battles", "HumanBeatLimit", "PlayerDrops", "Pause", "KnockedOutSee", "KnockedOutMessage", "RevealDirect"], every.Options.Select(row => row.Key));
        Assert.All(every.Options, row => Assert.True(row.IsNew && row.Editable));
        Assert.Equal("Every battle with a human", every.Options[1].Value);
        HostLobbyView ai = HostLobbyModel.Of(Lobby(youHost: true, youControl: true, yourSeat: 1) with { Settings = Settings with { Battles = HumanBattles.HumanAgainstAi } });
        Assert.DoesNotContain(ai.Options, row => row.Key == "HumanBeatLimit");
        Assert.NotNull(every.DefaultsNote);
    }

    /// <summary>A loaded lobby locks what the file fixes.</summary>
    /// <remarks>
    /// <para>Purpose: A loaded lobby locks what the file fixes.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALoadedMatchFixesTheMapOptionsAndKindsButMayHandASeatToAnAi()
    {
        HostLobbyView view = HostLobbyModel.Of(Lobby(youHost: true, youControl: true, yourSeat: 1) with { Loaded = true });
        Assert.False(view.Controls.CanChangeMap || view.Controls.CanChangeOptions || view.Controls.CanLoad);
        Assert.True(view.Controls.CanEditSeats);
        Assert.False(view.Rows[1].Controls.CanChangeKind);
        Assert.True(view.Rows[1].Controls.CanHandToAi);
        Assert.All(view.Rows, row => Assert.False(row.Controls.CanPickHome));
    }

    /// <summary>A loaded lobby says which person plays each saved side, to the host and to the person.</summary>
    /// <remarks>
    /// <para>Purpose: A seat keeps its saved side's name, so a guest called Corsair at the side Halyard must be told apart in the rows.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The rows read the side, then who plays it, and the person's own row says "played by you".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALoadedLobbyNamesTheSideAndWhoPlaysIt()
    {
        LobbyInput saved = Lobby(youHost: true, youControl: true, yourSeat: 1) with
        {
            Loaded = true,
            Seats = [.. Seats().Select(seat => seat.Number == 2 ? seat with { PlayerName = "Halyard", PlayedBy = "Corsair" } : seat.Number == 3 ? seat with { PlayedBy = "Halyard" } : seat)],
        };
        Assert.Equal(["You", "Halyard, played by Corsair", "Halyard", "E. Asia"], HostLobbyModel.Of(saved).Rows.Select(row => row.Player));
        Assert.Equal("Halyard, played by you", HostLobbyModel.Of(saved with { YouHost = false, YouControl = false, YourSeat = 2 }).Rows[1].Player);
    }

    /// <summary>The counts and the door are in the header and the bottom line.</summary>
    /// <remarks>
    /// <para>Purpose: The counts and the door are in the header and the bottom line.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHeaderAndTheStatusLineCountSeatsAndSayWhetherTheDoorIsOpen()
    {
        HostLobbyView view = HostLobbyModel.Of(Lobby(youHost: true, youControl: true, yourSeat: 1));
        Assert.Equal("4 of 4 filled · Host sets AI seats", view.SeatsHeader);
        Assert.Equal("Lobby open · 3 humans · 1 AI · Global", view.StatusLine);
        Assert.Equal("Lobby closed to new players · 3 humans · 1 AI · Global", HostLobbyModel.Of(Lobby(youHost: true, youControl: true, yourSeat: 1) with { HostOpen = false }).StatusLine);
        Assert.Equal("3 of 4 filled", HostLobbyModel.Of(Lobby(youHost: false, youControl: false, yourSeat: 3) with { Seats = Seats(openSeat: true) }).SeatsHeader);
    }

    /// <summary>The AI note appears with an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: The AI note appears with an AI seat.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheAiNoteShowsOnlyWithAnAiSeatAndSaysEveryoneSeesTheCost()
    {
        HostLobbyView view = HostLobbyModel.Of(Lobby(youHost: true, youControl: true, yourSeat: 1));
        Assert.Contains("for everyone", view.AiNote, StringComparison.Ordinal);
        HostLobbyView none = HostLobbyModel.Of(Lobby(youHost: true, youControl: true, yourSeat: 1) with { Seats = Seats().RemoveAt(3) });
        Assert.Null(none.AiNote);
    }

    /// <summary>Only the newest hundred chat lines are shown.</summary>
    /// <remarks>
    /// <para>Purpose: Only the newest hundred chat lines are shown.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheChatKeepsTheLastHundredLines()
    {
        var lines = Enumerable.Range(0, 130).Select(index => new LobbyChatLineInput("A", "line " + index)).ToImmutableArray();
        HostLobbyView view = HostLobbyModel.Of(Lobby(youHost: true, youControl: true, yourSeat: 1) with { Chat = lines });
        Assert.Equal(100, view.Chat.Length);
        Assert.Equal("line 30", view.Chat[0].Text);
    }

    /// <summary>A name with control characters shows cleaned.</summary>
    /// <remarks>
    /// <para>Purpose: A name with control characters shows cleaned.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlayerNameIsCleanedBeforeItIsShown()
    {
        LobbySeatInput seat = Seats()[1] with { PlayerName = "Cor\u0007sair" };
        HostLobbyView view = HostLobbyModel.Of(Lobby(youHost: true, youControl: true, yourSeat: 1) with { Seats = Seats().SetItem(1, seat) });
        Assert.Equal("Corsair", view.Rows[1].Player);
    }
}
