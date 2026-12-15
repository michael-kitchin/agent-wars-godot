using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Tests the choices of the new-game screen.</summary>
/// <remarks>
/// <para>Purpose: The screen's rules are two to the map's maximum sides, no repeated home, Observe only, and the list of seats it gives to the match.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyModelTests
{
    /// <summary>Two made-up maps, a global one with six sides and a regional one with three.</summary>
    /// <remarks>
    /// <para>Purpose: The model needs summaries, not loaded maps.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: The two summaries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ImmutableArray<MapSummary> Maps =>
    [
        new("global", "Global", 6, [.. Enumerable.Range(1, 8).Select(number => new HomeSummary($"g{number}", $"Home {number}"))]),
        new("western_europe", "Western Europe", 3, [.. Enumerable.Range(1, 4).Select(number => new HomeSummary($"w{number}", $"Region {number}"))]),
    ];

    /// <summary>Over a running match the header says Start a new game when ready.</summary>
    /// <remarks>
    /// <para>Purpose: The reference words the sentence so over a match, in newGame.ts.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The sentence changes only over a match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OverAMatchTheMessageSaysANewGame()
    {
        LobbyModel model = LobbyModel.Create(Maps);
        Assert.Equal("Start a new global game when ready.", model.CaptionFor(true));
        Assert.Equal("Start the global game when ready.", model.CaptionFor(false));
    }

    /// <summary>A new screen has two sides with the first free homes, and the human first.</summary>
    /// <remarks>
    /// <para>Purpose: Start must be enabled at once.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two rows, Human then AI, with homes g1 and g2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewScreenIsReadyToStart()
    {
        LobbyModel model = LobbyModel.Create(Maps);
        Assert.Equal([new LobbyRow(1, SeatKind.Human, "g1"), new LobbyRow(2, SeatKind.Ai, "g2")], model.Rows);
        Assert.True(model.CanStart);
        Assert.Equal("Start the global game when ready.", model.Caption);
        Assert.Equal(["g1", "g2"], model.ToSeatRequests().Select(request => request.HomeId));
        Assert.Equal(SeatKind.Human, model.ToSeatRequests()[0].Kind);
    }

    /// <summary>Sides are added and removed within two and the map's maximum.</summary>
    /// <remarks>
    /// <para>Purpose: The limits of the Add and Remove controls.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Six rows at most on the global map, two at least, and every home distinct.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SidesStayWithinTheLimits()
    {
        LobbyModel model = LobbyModel.Create(Maps);
        for (int i = 0; i < 10; i++)
        {
            model = model.AddSide();
        }

        Assert.Equal(6, model.Rows.Length);
        Assert.Equal(6, model.Rows.Select(row => row.HomeId).Distinct().Count());
        for (int i = 0; i < 10; i++)
        {
            model = model.RemoveSide();
        }

        Assert.Equal(2, model.Rows.Length);
    }

    /// <summary>The reasons that Start and Add are blocked read as Electron's.</summary>
    /// <remarks>
    /// <para>Purpose: The disabled buttons show these as their tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No reason on a new screen, the add limit at the maximum, and Electron's start reasons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BlockedReasonsReadAsElectronsDo()
    {
        LobbyModel model = LobbyModel.Create(Maps);
        Assert.Null(model.StartBlockedReason);
        Assert.Null(model.AddBlockedReason);
        for (int i = 0; i < 10; i++)
        {
            model = model.AddSide();
        }

        Assert.Equal("Up to 6 sides", model.AddBlockedReason);
        Assert.Equal("At least 2 sides", LobbyModel.Create([]).StartBlockedReason);
    }

    /// <summary>Choosing a smaller map drops the last rows and keeps the choices that fit.</summary>
    /// <remarks>
    /// <para>Purpose: The map chooser reloads the rows.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Three rows with fresh homes, and a kept home when the new map has the same ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ChoosingAnotherMapKeepsWhatFits()
    {
        LobbyModel model = LobbyModel.Create(Maps);
        for (int i = 0; i < 4; i++)
        {
            model = model.AddSide();
        }

        LobbyModel regional = model.ChooseMap("western_europe");
        Assert.Equal(3, regional.Rows.Length);
        Assert.Equal(["w1", "w2", "w3"], regional.Rows.Select(row => row.HomeId));
        Assert.Equal("Start the regional game when ready.", regional.Caption);
        Assert.Same(regional, regional.ChooseMap("missing"));
        Assert.Equal(["g1", "g2", "g3"], regional.ChooseMap("global").Rows.Take(3).Select(row => row.HomeId));
    }

    /// <summary>A home cannot be taken twice, and randomize picks a free one.</summary>
    /// <remarks>
    /// <para>Purpose: Two rows cannot share a home, and the picker is the caller's.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A taken home is refused, a free one set, and randomize uses the picker over free homes only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HomesAreNeverRepeated()
    {
        LobbyModel model = LobbyModel.Create(Maps);
        Assert.Same(model, model.SetHome(1, "g1"));
        Assert.Equal("g5", model.SetHome(1, "g5").Rows[1].HomeId);
        Assert.Same(model, model.SetHome(1, "missing"));
        Assert.DoesNotContain(model.FreeHomes(1), home => string.Equals(home.Id, "g1", StringComparison.Ordinal));
        Assert.Contains(model.FreeHomes(1), home => string.Equals(home.Id, "g2", StringComparison.Ordinal));
        LobbyModel last = model.Randomize(1, count => count - 1);
        Assert.Equal("g8", last.Rows[1].HomeId);
        Assert.Equal("g2", model.Randomize(1, _ => 0).Rows[1].HomeId);
    }

    /// <summary>Observe only makes every seat AI.</summary>
    /// <remarks>
    /// <para>Purpose: The match then waits for the observer.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: All kinds are AI, and the names, the caption and the add button speak of sides, as in the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ObserveOnlyMakesEverySeatAi()
    {
        LobbyModel model = LobbyModel.Create(Maps).WithObserveOnly(true);
        Assert.All(model.ToSeatRequests(), request => Assert.Equal(SeatKind.Ai, request.Kind));
        Assert.Equal("Start the global game when ready.", model.Caption);
        Assert.Equal(["Side 1", "Side 2"], model.Rows.Select(model.NameOf));
        Assert.Equal($"2 of {model.Map!.MaxSides} sides, all AI", model.SidesCaption);
        Assert.Equal("Add another side", model.AddSideText);
        LobbyModel playing = model.WithObserveOnly(false);
        Assert.Equal(["You", "Opponent 1"], playing.Rows.Select(playing.NameOf));
        Assert.Equal($"2 of {model.Map.MaxSides} sides in play", playing.SidesCaption);
        Assert.Equal("Add another opponent", playing.AddSideText);
        Assert.Equal(SeatKind.Human, model.WithObserveOnly(false).Rows[0].Kind);
    }

    /// <summary>With no maps there is nothing to start.</summary>
    /// <remarks>
    /// <para>Purpose: An exported client may carry no map.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No rows, Start off, and the one-sentence caption.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithNoMapsThereIsNothingToStart()
    {
        LobbyModel model = LobbyModel.Create([]);
        Assert.False(model.CanStart);
        Assert.Empty(model.Rows);
        Assert.Equal(LobbyModel.NoMapsText, model.Caption);
        Assert.Same(model, model.AddSide());
    }

    /// <summary>A home with no urban cells is never handed out by default.</summary>
    /// <remarks>
    /// <para>Purpose: A side that starts on Antarctica is knocked out at the end of the first turn, so the first homes, added sides and the randomize button skip it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Antarctica stays in the list and can be chosen, but only when nothing else is free.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CitylessHomesAreNotHandedOutByDefault()
    {
        ImmutableArray<MapSummary> maps = [new("global", "Global", 6, [new("Antarctica", "Antarctica"), new("Brazil", "Brazil"), new("Chile", "Chile"), new("Peru", "Peru")])];
        LobbyModel model = LobbyModel.Create(maps);
        Assert.Equal(["Brazil", "Chile"], model.Rows.Select(row => row.HomeId));
        Assert.Equal(["Brazil", "Chile", "Peru", "Antarctica"], model.AddSide().AddSide().Rows.Select(row => row.HomeId));
        Assert.Contains(model.FreeHomes(1), home => string.Equals(home.Id, "Antarctica", StringComparison.Ordinal));
        Assert.Equal("Peru", model.Randomize(1, count => count - 1).Rows[1].HomeId);
        Assert.Equal("Antarctica", model.SetHome(1, "Antarctica").Rows[1].HomeId);
    }
}
