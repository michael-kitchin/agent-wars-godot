using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Godot.Chrome;
using AgentWars.Host.Commanders;
using AgentWars.Host.Keys;
using AgentWars.Host.Runner;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Lobby;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Everything the client keeps for the commanders of the AI sides.</summary>
/// <remarks>
/// <para>Purpose: Holds the keys, the remembered key file, the model list and its shelf, and joins them to the new-game screen and to the match request.</para>
/// <para>When to use: Once, by the client.</para>
/// <para>Expected outcome: The screen's commander buttons work, a match starts with the setups of its rows, and the key file and the last game change only at a successful start.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CommanderDesk : IDisposable
{
    /// <summary>The settings that keep the last game's commanders.</summary>
    private readonly ClientSettings _settings;

    /// <summary>Makes the desk.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the remembered key and makes the shelf, with the model server of the <c>models=</c> option when it was given.</para>
    /// <para>When to use: When the client starts.</para>
    /// <para>Expected outcome: Keys and a list that have not loaded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The client's settings.</param>
    /// <param name="service">The address of a model server on this machine, or null for the real service.</param>
    public CommanderDesk(ClientSettings settings, Uri? service)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        Keys = new CommanderKeys(new KeyFile(ProjectSettings.GlobalizePath("user://")));
        List = new ModelList(new ModelShelf(service));
    }

    /// <summary>The keys of the rows.</summary>
    public CommanderKeys Keys { get; }

    /// <summary>The model list.</summary>
    public ModelList List { get; }

    /// <summary>Hands the keys, the list and the last game to the new-game screen.</summary>
    /// <remarks>
    /// <para>Purpose: The screen draws the buttons and the popover from them.</para>
    /// <para>When to use: When the screen is made.</para>
    /// <para>Expected outcome: The screen's commander host holds them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lobby">The new-game screen.</param>
    public void Attach(LobbyScreen lobby)
    {
        ArgumentNullException.ThrowIfNull(lobby);
        lobby.Commanders.Keys = Keys;
        lobby.Commanders.Models = List;
        lobby.Commanders.LastGame = LastGameCommanders.Parse(_settings.Current.LastGame);
    }

    /// <summary>Adds the commanders to a match request.</summary>
    /// <remarks>
    /// <para>Purpose: The host gets each seat's key, model, effort and provider sort, and the shelf whose client calls the model.</para>
    /// <para>When to use: When a match request is made.</para>
    /// <para>Expected outcome: The request with the setups. The keys go no further than the host in this process.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    /// <param name="model">The choices the match starts with.</param>
    public LocalMatchRequest Equip(LocalMatchRequest request, LobbyModel model) =>
        request with { Commanders = Keys.Setups(model), Models = List.Shelf, AutoStartAi = model.Options.AutoStartAi };

    /// <summary>Remembers what a successful start used.</summary>
    /// <remarks>
    /// <para>Purpose: Writes or forgets the first AI row's key and keeps the commanders as the last game, as the reference does at a start.</para>
    /// <para>When to use: When the match has started. Never for a start that was cancelled.</para>
    /// <para>Expected outcome: The key file and the settings file are up to date.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The choices the match started with.</param>
    /// <param name="lobby">The new-game screen.</param>
    public void Started(LobbyModel model, LobbyScreen lobby)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(lobby);
        Keys.RememberAfterStart(model);
        LastGameCommanders last = LastGameCommanders.From(model);
        _settings.SaveLastGame(last.ToText());
        lobby.Commanders.LastGame = last;
    }

    /// <summary>Gives the choices that a match started with, by seat.</summary>
    /// <remarks>
    /// <para>Purpose: The Commanders tab edits a seat from what it started with.</para>
    /// <para>When to use: When a match has started from the new-game screen.</para>
    /// <para>Expected outcome: One seed for each AI row. Seat numbers follow the rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The choices the match started with.</param>
    public ImmutableArray<CommanderSeed> SeedsOf(LobbyModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return [.. Enumerable.Range(0, model.Rows.Length)
            .Where(row => model.Rows[row].Kind == SeatKind.Ai)
            .Select(row => new CommanderSeed(new SeatId(row + 1), model.CommanderAt(row) with { HasKey = Keys.KeyOf(row) is not null }, Keys.KeyOf(row)))];
    }

    /// <summary>Remembers a change made during a match.</summary>
    /// <remarks>
    /// <para>Purpose: A change also updates what the next game copies: the commanders of the last game and the first AI side's key.</para>
    /// <para>When to use: After a commander's popover applied a change.</para>
    /// <para>Expected outcome: The key file and the settings file are up to date, and the new-game screen offers the new commanders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="last">The commanders as they now are.</param>
    /// <param name="firstKey">The first AI side's key, or null.</param>
    /// <param name="lobby">The new-game screen.</param>
    public void Remember(LastGameCommanders last, ApiKey? firstKey, LobbyScreen lobby)
    {
        ArgumentNullException.ThrowIfNull(last);
        ArgumentNullException.ThrowIfNull(lobby);
        Keys.RememberKey(firstKey);
        _settings.SaveLastGame(last.ToText());
        lobby.Commanders.LastGame = last;
    }

    /// <summary>Stops the list and closes the shelf.</summary>
    /// <remarks>
    /// <para>Purpose: The client is closing.</para>
    /// <para>When to use: When the client exits.</para>
    /// <para>Expected outcome: No load runs on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => List.Dispose();
}
