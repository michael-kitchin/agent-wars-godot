using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Outcomes;
using AgentWars.Core.State;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Tests the pieces of the multiplayer lobby that the three-column screen reads.</summary>
/// <remarks>
/// <para>Purpose: The widths of the columns, the Add a seat control, the seat kind drop-down, the drop-down choices of the option rows and the read-only rows of the game options are rules, and each must hold with every state.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostLobbyColumnsTests
{
    private static readonly LobbySettingsInput Settings = new() { TurnTimerMinutes = null, PlayerDrops = PlayerDrops.StandingOrders, PauseOnDisconnect = PauseOnDisconnect.AnyMatch, KnockedOutSee = KnockedOutSee.OwnView, HumanBeatLimit = 50, Battles = HumanBattles.Every };

    /// <summary>Makes a lobby of the given seat kinds, held by the host player at seat 1.</summary>
    private static LobbyInput Lobby(int max, bool loaded, params LobbySeatKindInput[] kinds) =>
        new() { MapName = "Global", Seats = [.. kinds.Select((kind, index) => new LobbySeatInput { Number = index + 1, Kind = kind, PlayerName = kind == LobbySeatKindInput.Human ? "Host" : null, Presence = kind == LobbySeatKindInput.Human ? LobbyPresenceInput.Connected : LobbyPresenceInput.Open, HomeId = null, CommanderName = string.Empty, Model = null, NameFixed = false, HomeFixed = false, KnockedOut = false })], Settings = Settings, HostOpen = true, Waits = [], CanStart = false, StartNeedsConfirmation = false, YouControl = true, YouHost = true, Dedicated = false, Loaded = loaded, YourSeat = 1, HomeNames = new Dictionary<string, string>(), Chat = [], MaxSides = max };

    /// <summary>The folded seat rows with their buttons fit the middle column of a 1,280 wide window.</summary>
    [Fact]
    public void FoldedSeatRowsFitTheMiddleColumnAt1280()
    {
        NetworkLobbyColumns columns = NetworkLobbyColumns.For(1280);

        Assert.True(columns.CompactSeats);
        Assert.True(NetworkLobbyColumns.FoldedPanelMinimum <= columns.Middle);
    }

    /// <summary>The columns fit 1,280 and 1,920 wide windows and keep the middle in its range.</summary>
    [Theory]
    [InlineData(1280)]
    [InlineData(1600)]
    [InlineData(1920)]
    [InlineData(2560)]
    public void TheColumnsFitTheWindow(int width)
    {
        NetworkLobbyColumns columns = NetworkLobbyColumns.For(width);

        Assert.True(columns.Total <= width);
        Assert.InRange(columns.Middle, 500f, NetworkLobbyColumns.MiddleCap);
        Assert.InRange(columns.Left, 440f, 520f);
        Assert.InRange(columns.Right, 240f, 420f);
    }

    /// <summary>A 1,920 wide window is filled, and only a window that is narrow folds the commander under the name.</summary>
    [Fact]
    public void AWideWindowIsFilledAndANarrowOneFoldsTheSeatTable()
    {
        NetworkLobbyColumns wide = NetworkLobbyColumns.For(1920);
        NetworkLobbyColumns narrow = NetworkLobbyColumns.For(1280);

        Assert.True(wide.Total >= 1920f - 1f);
        Assert.False(wide.CompactSeats);
        Assert.True(narrow.CompactSeats);
    }

    /// <summary>A window that is too narrow for three columns folds the invitation and chat column first, then the settings column, and the seat table always keeps room for its folded rows.</summary>
    [Theory]
    [InlineData(1280, true, true)]
    [InlineData(1270, true, true)]
    [InlineData(1269, true, false)]
    [InlineData(1235, true, false)]
    [InlineData(1152, true, false)]
    [InlineData(1004, true, false)]
    [InlineData(1000, false, false)]
    [InlineData(800, false, false)]
    public void ANarrowWindowFoldsTheSideColumns(int width, bool showsLeft, bool showsRight)
    {
        NetworkLobbyColumns columns = NetworkLobbyColumns.For(width);

        Assert.Equal(showsLeft, columns.ShowsLeft);
        Assert.Equal(showsRight, columns.ShowsRight);
        Assert.True(columns.Middle >= NetworkLobbyColumns.MiddleNeed);
    }

    /// <summary>No window from the smallest the game allows to a very wide one puts a column past its right edge, and a folded column keeps the width of its panel.</summary>
    [Fact]
    public void NoWindowWidthOverflows()
    {
        for (int width = 800; width <= 2560; width++)
        {
            NetworkLobbyColumns columns = NetworkLobbyColumns.For(width);

            Assert.True(columns.Total <= width, $"{width}: {columns}");
            Assert.True(columns.Left >= NetworkLobbyColumns.LeftFloor);
            Assert.True(columns.Right >= NetworkLobbyColumns.RightFloor);
        }
    }

    /// <summary>A settings column whose content needs more than its share, with the room of its scroll bar, keeps that width, and the folds follow it so that nothing passes the window's edge.</summary>
    [Fact]
    public void AWideSettingsColumnKeepsItsWidthAndTheFoldsFollow()
    {
        NetworkLobbyColumns at1280 = NetworkLobbyColumns.For(1280, 619.5f);
        NetworkLobbyColumns at1000 = NetworkLobbyColumns.For(1000, 619.5f);

        Assert.Equal(620f, at1280.Left);
        Assert.True(at1280.ShowsLeft);
        Assert.False(at1280.ShowsRight);
        Assert.False(at1000.ShowsLeft);
        for (int width = 800; width <= 2560; width++)
        {
            NetworkLobbyColumns columns = NetworkLobbyColumns.For(width, 620f);

            Assert.True(columns.Total <= width, $"{width}: {columns}");
            Assert.True(columns.Left >= 620f);
            Assert.True(columns.Middle >= NetworkLobbyColumns.MiddleNeed || !columns.ShowsLeft);
        }
    }

    /// <summary>Add a seat opens the first closed seat while the map takes another side.</summary>
    [Fact]
    public void AddASeatOpensTheFirstClosedSeatUpToTheMapsMost()
    {
        HostLobbyView some = HostLobbyModel.Of(Lobby(4, false, LobbySeatKindInput.Human, LobbySeatKindInput.Ai, LobbySeatKindInput.Closed, LobbySeatKindInput.Closed));
        HostLobbyView full = HostLobbyModel.Of(Lobby(3, false, LobbySeatKindInput.Human, LobbySeatKindInput.Ai, LobbySeatKindInput.Human, LobbySeatKindInput.Closed));
        HostLobbyView none = HostLobbyModel.Of(Lobby(6, false, LobbySeatKindInput.Human, LobbySeatKindInput.Ai));

        Assert.Equal(new AddSeatRow("Add a seat (4 is the most)", true, 3), some.AddSeat);
        Assert.Equal(new AddSeatRow("Add a seat (3 is the most)", false, 4), full.AddSeat);
        Assert.False(none.AddSeat!.Enabled);
    }

    /// <summary>Only the host player of a new match gets Add a seat, and a closed seat is flagged for the table.</summary>
    [Fact]
    public void OnlyTheHostPlayerOfANewMatchGetsAddASeat()
    {
        LobbyInput guest = Lobby(4, false, LobbySeatKindInput.Human, LobbySeatKindInput.Closed) with { YouHost = false };

        Assert.Null(HostLobbyModel.Of(guest).AddSeat);
        Assert.Null(HostLobbyModel.Of(Lobby(4, true, LobbySeatKindInput.Human, LobbySeatKindInput.Closed)).AddSeat);
        Assert.Equal([false, true], HostLobbyModel.Of(Lobby(4, false, LobbySeatKindInput.Human, LobbySeatKindInput.Closed)).Rows.Select(row => row.Closed));
    }

    /// <summary>The kind drop-down names the seat's own kind first and then each kind it may become.</summary>
    [Fact]
    public void TheKindDropDownStartsWithTheSeatsOwnKind()
    {
        Assert.Equal(["Human", "AI", "Closed"], HostSeatKindChoices.Items(LobbySeatKindInput.Human, false).Select(choice => choice.Label));
        Assert.Equal(["AI", "Human", "Closed"], HostSeatKindChoices.Items(LobbySeatKindInput.Ai, false).Select(choice => choice.Label));
        Assert.Equal(["Closed", "Human", "AI"], HostSeatKindChoices.Items(LobbySeatKindInput.Closed, false).Select(choice => choice.Label));
        Assert.Equal(["Human", "Give to AI"], HostSeatKindChoices.Items(LobbySeatKindInput.Human, true).Select(choice => choice.Label));
        Assert.Equal(["AI"], HostSeatKindChoices.Items(LobbySeatKindInput.Ai, true).Select(choice => choice.Label));
    }

    /// <summary>A saved match's lobby offers the hand-over to the AI on the human seats other than the host player's own.</summary>
    [Fact]
    public void ASavedMatchesHumanSeatsOfferGiveToAi()
    {
        LobbyInput saved = Lobby(3, true, LobbySeatKindInput.Human, LobbySeatKindInput.Human, LobbySeatKindInput.Ai);
        HostLobbyView view = HostLobbyModel.Of(saved);

        Assert.Empty(HostSeatKindChoices.ForRow(view.Rows[0].Controls, LobbySeatKindInput.Human, true));
        Assert.Equal(["Human", "Give to AI"], HostSeatKindChoices.ForRow(view.Rows[1].Controls, LobbySeatKindInput.Human, true).Select(choice => choice.Label));
        Assert.Empty(HostSeatKindChoices.ForRow(view.Rows[2].Controls, LobbySeatKindInput.Ai, true));
        HostLobbyView fresh = HostLobbyModel.Of(Lobby(3, false, LobbySeatKindInput.Human, LobbySeatKindInput.Human, LobbySeatKindInput.Ai));
        Assert.Equal(["Human", "AI", "Closed"], HostSeatKindChoices.ForRow(fresh.Rows[1].Controls, LobbySeatKindInput.Human, false).Select(choice => choice.Label));
    }

    /// <summary>Every choice row picks its own setting by index and opens on the current choice.</summary>
    [Theory]
    [InlineData("TurnTimer")]
    [InlineData("Battles")]
    [InlineData("HumanBeatLimit")]
    [InlineData("PlayerDrops")]
    [InlineData("Pause")]
    [InlineData("KnockedOutSee")]
    public void EveryChoiceRowPicksByIndex(string key)
    {
        ImmutableArray<string> labels = HostOptionCycle.Labels(key);

        Assert.True(labels.Length >= 2);
        for (int index = 0; index < labels.Length; index++)
        {
            LobbySettingsInput picked = HostOptionCycle.Pick(key, Settings, index);
            Assert.Equal(index, HostOptionCycle.Selected(key, picked));
        }

        Assert.Equal(Settings, HostOptionCycle.Pick(key, Settings, labels.Length));
        Assert.Equal(Settings, HostOptionCycle.Pick(key, Settings, -1));
    }

    /// <summary>The option rows carry their choices for the host player, and the two toggles carry none.</summary>
    [Fact]
    public void TheOptionRowsCarryTheirChoices()
    {
        HostLobbyView view = HostLobbyModel.Of(Lobby(4, false, LobbySeatKindInput.Human));

        Assert.All(view.Options.Where(row => row.Key is not ("KnockedOutMessage" or "RevealDirect")), row => Assert.Equal(HostOptionCycle.Labels(row.Key), row.Choices));
        Assert.All(view.Options.Where(row => row.Key is "KnockedOutMessage" or "RevealDirect"), row => Assert.True(row.Choices.IsDefaultOrEmpty));
        Assert.Contains(view.Options, row => row.Key == "HumanBeatLimit");
    }

    /// <summary>The read-only rows say the forces and the game options in the words of the solo screen.</summary>
    [Fact]
    public void TheSetupRowsUseTheWordsOfTheSoloScreen()
    {
        // This covers the rows without step losses, which add a row of their own.
        LobbyOptions setup = LobbyOptions.Default with { StartMonth = 9, Rule = VictoryRule.MostCityHexesAtTurnLimit, TurnLimit = 30, FogOfWar = false, StepLosses = false };

        Assert.Equal(["Default", "September"], HostLobbySetup.Forces(setup).Select(row => row.Value));
        Assert.Equal(["Most city hexes at turn limit, 30 turns", "Off", "Default, all kinds"], HostLobbySetup.Game(setup).Select(row => row.Value));
        Assert.Equal("Off", HostLobbySetup.Game(setup with { AiMessages = false })[2].Value);
        Assert.Equal("Custom", HostLobbySetup.Game(setup with { Agreements = AgreementOptions.Default with { JointAction = AgreementAllowance.Off } })[2].Value);
        Assert.Empty(HostLobbySetup.Forces(null));
        Assert.Empty(HostLobbySetup.Game(null));
    }

    /// <summary>The shadow model has a row for each seat and one more for the stand-in, and keeps the host player's commander choices.</summary>
    [Fact]
    public void TheShadowModelFollowsTheSeatsAndKeepsTheCommanders()
    {
        LobbyInput input = Lobby(4, false, LobbySeatKindInput.Human, LobbySeatKindInput.Ai, LobbySeatKindInput.Closed) with
        {
            Settings = Settings with { Setup = LobbyOptions.Default with { StartMonth = 5 } },
        };
        LobbyModel first = NetworkShadow.Sync(null, input, [], null);
        LobbyModel chosen = first.WithCommander(1, first.CommanderAt(1) with { ModelId = "some/model" });

        LobbyModel next = NetworkShadow.Sync(chosen, input with { Seats = input.Seats.RemoveAt(2) }, [], null);

        Assert.Equal(4, first.Rows.Length);
        Assert.Equal(3, NetworkShadow.StandInRow(first));
        Assert.Equal([AgentWars.Core.Seats.SeatKind.Human, AgentWars.Core.Seats.SeatKind.Ai, AgentWars.Core.Seats.SeatKind.Human, AgentWars.Core.Seats.SeatKind.Ai], first.Rows.Select(row => row.Kind));
        Assert.Equal(5, first.Options.StartMonth);
        Assert.Equal(3, next.Rows.Length);
        Assert.Equal("some/model", next.CommanderAt(1).ModelId);
    }
}
