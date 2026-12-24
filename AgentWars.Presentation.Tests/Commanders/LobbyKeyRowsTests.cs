using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Scenarios;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Commanders;

/// <summary>Checks how the new-game screen keeps the keys of its rows.</summary>
/// <remarks>
/// <para>Purpose: A key typed in a row's popover must reach the match, although the screen redraws its model between the moment the key is accepted and the moment the model learns that the row has a key.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: A typed key survives a redraw of an older model, a cleared key stays cleared, and a key that the model's flag filled in follows the flag.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyKeyRowsTests
{
    /// <summary>A model of the global map with three sides, a human and two AI, and the last model picked.</summary>
    /// <remarks>
    /// <para>Purpose: The usual start of the new-game screen, with a model on every row and no key.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Three rows, none with a key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static LobbyModel Three()
    {
        ImmutableArray<MapSummary> maps = [new("global", "Global", 6, [.. Enumerable.Range(1, 8).Select(number => new HomeSummary($"g{number}", $"Home {number}"))])];
        return LobbyModel.Create(maps).WithLastGame(new LastGameCommanders([], "a/b"), false).AddSide();
    }

    /// <summary>Makes rows whose keys are plain texts, refusing a text with a character outside printable ASCII.</summary>
    /// <remarks>
    /// <para>Purpose: The rows are generic, and the presentation never names the key type.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Empty rows with the given remembered key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="remembered">The remembered key, or null.</param>
    private static LobbyKeyRows<string> Rows(string? remembered) =>
        new(() => remembered, text => text.Any(character => character is < ' ' or > '~') ? throw new ArgumentException("Not printable ASCII.", nameof(text)) : text);

    /// <summary>A key typed in the first AI row survives a redraw that has not heard of it, and then the flag.</summary>
    /// <remarks>
    /// <para>Purpose: Loading the model list at the moment a key is accepted redraws the screen with the model from before the popover reports that the row has a key. That redraw once dropped the key while the popover showed dots, so the match started without it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The key is held after the stale redraw, after the redraw that says the row has a key, and after a later redraw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATypedKeySurvivesARedrawThatHasNotHeardOfIt()
    {
        LobbyKeyRows<string> rows = Rows(null);
        LobbyModel before = Three();
        rows.Follow(before);

        Assert.True(rows.Accept(1, "sk-made-up-0123456789", out bool refused));
        Assert.False(refused);

        rows.Follow(before);
        Assert.NotNull(rows.KeyOf(1));

        LobbyModel after = before.WithCommander(1, before.CommanderAt(1) with { HasKey = true });
        rows.Follow(after);
        Assert.NotNull(rows.KeyOf(1));
        rows.Follow(after);
        Assert.NotNull(rows.KeyOf(1));
    }

    /// <summary>A key that the player clears stays cleared through a redraw.</summary>
    /// <remarks>
    /// <para>Purpose: Keeping typed keys through a stale redraw must not bring a cleared key back.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No key after the clear, whether the model's flag is still set or not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AClearedKeyStaysCleared()
    {
        LobbyKeyRows<string> rows = Rows(null);
        LobbyModel model = Three();
        rows.Follow(model);
        rows.Accept(1, "sk-made-up-0123456789", out _);
        LobbyModel withKey = model.WithCommander(1, model.CommanderAt(1) with { HasKey = true });
        rows.Follow(withKey);

        Assert.True(rows.Accept(1, "   ", out bool refused));
        Assert.False(refused);
        Assert.Null(rows.KeyOf(1));

        rows.Follow(model);
        Assert.Null(rows.KeyOf(1));
        Assert.Null(rows.FirstKey);
    }

    /// <summary>A text that is not a usable key is refused and the earlier key is kept.</summary>
    /// <remarks>
    /// <para>Purpose: A refused text must not drop the key the row already held.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The refusal is reported, nothing changes, and the first key stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARefusedTextKeepsTheEarlierKey()
    {
        LobbyKeyRows<string> rows = Rows(null);
        LobbyModel model = Three();
        rows.Follow(model);
        rows.Accept(1, "sk-made-up-0123456789", out _);

        Assert.False(rows.Accept(1, "caf\u00e9", out bool refused));
        Assert.True(refused);
        Assert.NotNull(rows.KeyOf(1));
    }

    /// <summary>A key that only the model's flag filled in follows the flag.</summary>
    /// <remarks>
    /// <para>Purpose: The remembered key and a new row's copy of the row above belong to the flag, as before.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The remembered key appears on a flagged row, and goes when the flag goes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARememberedKeyFollowsTheFlag()
    {
        const string remembered = "sk-remembered-0123456789";
        LobbyKeyRows<string> rows = Rows(remembered);
        LobbyModel model = Three();
        rows.Follow(model);
        Assert.Null(rows.KeyOf(1));

        LobbyModel flagged = model.WithCommander(1, model.CommanderAt(1) with { HasKey = true });
        rows.Follow(flagged);
        Assert.Equal(remembered, rows.KeyOf(1));

        rows.Follow(model);
        Assert.Null(rows.KeyOf(1));
    }

    /// <summary>In the host's lobby, a first key typed for an AI seat or the stand-in survives a lobby state that arrives before the flag.</summary>
    /// <remarks>
    /// <para>Purpose: The host's lobby reuses the solo screen's commander parts on a shadow model, and a lobby state from the network redraws it while the model list loads. A first-time host's key must not be lost there either.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The keys of the AI seat and of the stand-in row are held after the stale redraw and after the flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKeyTypedInTheHostsLobbySurvivesALobbyStateThatHasNotHeardOfIt()
    {
        ImmutableArray<MapSummary> maps = [new("global", "Global", 6, [.. Enumerable.Range(1, 8).Select(number => new HomeSummary($"g{number}", $"Home {number}"))])];
        var settings = new LobbySettingsInput { TurnTimerMinutes = null, PlayerDrops = AgentWars.Core.State.PlayerDrops.StandingOrders, PauseOnDisconnect = AgentWars.Core.State.PauseOnDisconnect.AnyMatch, KnockedOutSee = AgentWars.Core.State.KnockedOutSee.OwnView, HumanBeatLimit = 50, Battles = AgentWars.Core.Battles.HumanBattles.Every };
        LobbySeatInput Seat(int number, LobbySeatKindInput kind) => new() { Number = number, Kind = kind, PlayerName = kind == LobbySeatKindInput.Human ? "Host" : null, Presence = kind == LobbySeatKindInput.Human ? LobbyPresenceInput.Connected : LobbyPresenceInput.Open, HomeId = null, CommanderName = string.Empty, Model = null, NameFixed = false, HomeFixed = false, KnockedOut = false };
        var lobby = new LobbyInput { MapName = "Global", Seats = [Seat(1, LobbySeatKindInput.Human), Seat(2, LobbySeatKindInput.Ai)], Settings = settings, HostOpen = true, Waits = [], CanStart = false, StartNeedsConfirmation = false, YouControl = true, YouHost = true, Dedicated = false, Loaded = false, YourSeat = 1, HomeNames = new Dictionary<string, string>(), Chat = [], MaxSides = 6 };
        LobbyModel shadow = NetworkShadow.Sync(null, lobby, maps, maps[0]);
        int standIn = NetworkShadow.StandInRow(shadow);
        LobbyKeyRows<string> rows = Rows(null);
        rows.Follow(shadow);

        Assert.True(rows.Accept(1, "sk-made-up-host-0123456789", out _));
        Assert.True(rows.Accept(standIn, "sk-made-up-stand-0123456789", out _));
        LobbyModel stale = NetworkShadow.Sync(shadow, lobby, maps, maps[0]);
        rows.Follow(stale);
        Assert.Equal(("sk-made-up-host-0123456789", "sk-made-up-stand-0123456789"), (rows.KeyOf(1), rows.KeyOf(standIn)));

        LobbyModel flagged = stale.WithCommander(1, stale.CommanderAt(1) with { HasKey = true }).WithCommander(standIn, stale.CommanderAt(standIn) with { HasKey = true });
        rows.Follow(flagged);
        Assert.Equal(("sk-made-up-host-0123456789", "sk-made-up-stand-0123456789"), (rows.KeyOf(1), rows.KeyOf(standIn)));
    }
}