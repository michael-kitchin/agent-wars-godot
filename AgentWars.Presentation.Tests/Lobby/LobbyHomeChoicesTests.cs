using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Checks the home regions that a seat of a shared lobby may pick.</summary>
/// <remarks>
/// <para>Purpose: A home that another seat holds is marked with its player and the seat's own home stays free.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyHomeChoicesTests
{
    /// <summary>The homes of the test map.</summary>
    private static ImmutableArray<HomeSummary> Homes { get; } = [new("na", "N. America"), new("sa", "S. America"), new("ea", "Eastern Asia")];

    /// <summary>A home of another seat is taken and named, and the seat's own and the unheld ones are free.</summary>
    /// <remarks>
    /// <para>Purpose: Names may repeat, so the choice carries the holder's cell text and not a lookup by name.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHomeOfAnotherSeatIsTakenAndTheOwnOneIsFree()
    {
        ImmutableArray<LobbySeatInput> seats =
        [
            new() { Number = 1, Kind = LobbySeatKindInput.Human, PlayerName = "Michael", Presence = LobbyPresenceInput.Connected, HomeId = "na", CommanderName = string.Empty, Model = null, NameFixed = false, HomeFixed = false, KnockedOut = false },
            new() { Number = 2, Kind = LobbySeatKindInput.Human, PlayerName = "Corsair", Presence = LobbyPresenceInput.Connected, HomeId = "sa", CommanderName = string.Empty, Model = null, NameFixed = false, HomeFixed = false, KnockedOut = false },
            new() { Number = 3, Kind = LobbySeatKindInput.Closed, PlayerName = null, Presence = LobbyPresenceInput.Open, HomeId = "ea", CommanderName = string.Empty, Model = null, NameFixed = false, HomeFixed = false, KnockedOut = false },
        ];
        var input = new LobbyInput { MapName = "Global", Seats = seats, Settings = new LobbySettingsInput { TurnTimerMinutes = null, PlayerDrops = PlayerDrops.AskHost, PauseOnDisconnect = PauseOnDisconnect.AnyMatch, KnockedOutSee = KnockedOutSee.OwnView, HumanBeatLimit = 50, Battles = HumanBattles.Off }, HostOpen = true, Waits = [], CanStart = false, StartNeedsConfirmation = false, YouControl = false, YouHost = false, Dedicated = false, Loaded = false, YourSeat = 2, HomeNames = new Dictionary<string, string>(), Chat = [] };
        HostLobbyView view = HostLobbyModel.Of(input);
        ImmutableArray<HomeChoice> choices = LobbyHomeChoices.For(input, view, 2, Homes);
        Assert.Equal(["N. America · Michael", "S. America", "Eastern Asia"], choices.Select(choice => choice.Text));
        Assert.Equal([true, false, false], choices.Select(choice => choice.IsTaken));
    }

    /// <summary>A lobby with no map homes gives no choice.</summary>
    /// <remarks>
    /// <para>Purpose: A guest without the host's map has nothing to pick from.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoHomesGiveNoChoice()
    {
        var input = new LobbyInput { MapName = "Global", Seats = [], Settings = new LobbySettingsInput { TurnTimerMinutes = null, PlayerDrops = PlayerDrops.AskHost, PauseOnDisconnect = PauseOnDisconnect.AnyMatch, KnockedOutSee = KnockedOutSee.OwnView, HumanBeatLimit = 50, Battles = HumanBattles.Off }, HostOpen = true, Waits = [], CanStart = false, StartNeedsConfirmation = false, YouControl = false, YouHost = false, Dedicated = false, Loaded = false, YourSeat = null, HomeNames = new Dictionary<string, string>(), Chat = [] };
        Assert.Empty(LobbyHomeChoices.For(input, HostLobbyModel.Of(input), 1, []));
    }

    /// <summary>The preview model keeps open seats with their homes and drops closed seats and unknown homes.</summary>
    /// <remarks>
    /// <para>Purpose: The map behind a shared lobby paints the homes that the seats hold.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold, and a map that is not installed gives no model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePreviewModelHoldsTheOpenSeatsAndTheirHomes()
    {
        ImmutableArray<MapSummary> maps = [new("global", "Global", 6, Homes)];
        ImmutableArray<LobbySeatInput> seats =
        [
            new() { Number = 1, Kind = LobbySeatKindInput.Human, PlayerName = "Michael", Presence = LobbyPresenceInput.Connected, HomeId = "na", CommanderName = string.Empty, Model = null, NameFixed = false, HomeFixed = false, KnockedOut = false },
            new() { Number = 2, Kind = LobbySeatKindInput.Closed, PlayerName = null, Presence = LobbyPresenceInput.Open, HomeId = "sa", CommanderName = string.Empty, Model = null, NameFixed = false, HomeFixed = false, KnockedOut = false },
            new() { Number = 3, Kind = LobbySeatKindInput.Ai, PlayerName = null, Presence = LobbyPresenceInput.Open, HomeId = "nowhere", CommanderName = "AI", Model = null, NameFixed = false, HomeFixed = false, KnockedOut = false },
        ];
        LobbyModel model = Assert.IsType<LobbyModel>(LobbyPreviewRows.For(maps, "global", seats));
        Assert.Equal([(1, "na"), (3, (string?)null)], model.Rows.Select(row => (row.Number, row.HomeId)));
        Assert.Null(LobbyPreviewRows.For(maps, "other", seats));
    }
}
