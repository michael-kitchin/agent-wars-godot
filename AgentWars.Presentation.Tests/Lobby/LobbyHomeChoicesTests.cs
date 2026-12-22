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
            new(1, LobbySeatKindInput.Human, "Michael", LobbyPresenceInput.Connected, "na", string.Empty, null, false, false, false),
            new(2, LobbySeatKindInput.Human, "Corsair", LobbyPresenceInput.Connected, "sa", string.Empty, null, false, false, false),
            new(3, LobbySeatKindInput.Closed, null, LobbyPresenceInput.Open, "ea", string.Empty, null, false, false, false),
        ];
        var input = new LobbyInput("Global", seats, new LobbySettingsInput(null, PlayerDrops.AskHost, PauseOnDisconnect.AnyMatch, KnockedOutSee.OwnView, 50, HumanBattles.Off), true, [], false, false, false, false, false, false, 2, new Dictionary<string, string>(), []);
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
        var input = new LobbyInput("Global", [], new LobbySettingsInput(null, PlayerDrops.AskHost, PauseOnDisconnect.AnyMatch, KnockedOutSee.OwnView, 50, HumanBattles.Off), true, [], false, false, false, false, false, false, null, new Dictionary<string, string>(), []);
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
            new(1, LobbySeatKindInput.Human, "Michael", LobbyPresenceInput.Connected, "na", string.Empty, null, false, false, false),
            new(2, LobbySeatKindInput.Closed, null, LobbyPresenceInput.Open, "sa", string.Empty, null, false, false, false),
            new(3, LobbySeatKindInput.Ai, null, LobbyPresenceInput.Open, "nowhere", "AI", null, false, false, false),
        ];
        LobbyModel model = Assert.IsType<LobbyModel>(LobbyPreviewRows.For(maps, "global", seats));
        Assert.Equal([(1, "na"), (3, (string?)null)], model.Rows.Select(row => (row.Number, row.HomeId)));
        Assert.Null(LobbyPreviewRows.For(maps, "other", seats));
    }
}
