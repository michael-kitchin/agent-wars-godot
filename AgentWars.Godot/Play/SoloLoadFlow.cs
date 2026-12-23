using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Terrain;
using AgentWars.Host.Saving;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Players;

namespace AgentWars.Godot.Play;

/// <summary>What the load of a saved match needs from the client.</summary>
/// <remarks>
/// <para>Purpose: Groups the client's screens and state, so the flow takes one value.</para>
/// <para>When to use: Made once by the client, after its screens exist.</para>
/// <para>Expected outcome: A plain record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record SoloLoadParts
{
    /// <summary>Gets the new-game screen, which hides while a load starts.</summary>
    public required LobbyScreen Lobby { get; init; }

    /// <summary>Gets the loading screen.</summary>
    public required LoadingScreen Loading { get; init; }

    /// <summary>Gets the client's start work, which runs the load.</summary>
    public required BackgroundLoad<Started> Start { get; init; }

    /// <summary>Gets the engine gate that the map load shares.</summary>
    public required EngineGate Gate { get; init; }

    /// <summary>Gets this computer's settings.</summary>
    public required ClientSettings Settings { get; init; }

    /// <summary>Gets the commanders' desk, which holds the models' shelf and the remembered key.</summary>
    public required CommanderDesk Commanders { get; init; }

    /// <summary>Gets the launch options.</summary>
    public required Func<MapLaunchOptions> Options { get; init; }

    /// <summary>Gets the folder of the map packs.</summary>
    public required Func<string> Packs { get; init; }

    /// <summary>Gets the installed maps.</summary>
    public required Func<ImmutableArray<MapSummary>> Maps { get; init; }

    /// <summary>Gets the facts of the match under the new-game screen.</summary>
    public required Func<SaveLoadInput> Facts { get; init; }

    /// <summary>Frees the match that runs, before a saved one loads.</summary>
    public required Action FreeMatch { get; init; }

    /// <summary>Gets what opens the lobby of a saved match when this computer hosts the running match.</summary>
    public required Action<string, LoadHandover> HostedLoad { get; init; }
}

/// <summary>Loads a saved match for solo play, for <c>load=</c> and for the Load game flow.</summary>
/// <remarks>
/// <para>Purpose: Keeps the loading of a saved match out of the client's main class: the flow's dialogs, the plan, and the loading screen.</para>
/// <para>When to use: One for the client, made when its screens exist.</para>
/// <para>Expected outcome: The old match is freed, then the loading screen shows until the client's start work ends. Planning stays off until the player presses Start.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SoloLoadFlow
{
    /// <summary>The client's parts.</summary>
    private readonly SoloLoadParts _parts;

    /// <summary>The name of the file that the match being started was loaded from.</summary>
    private string? _loadedName;

    /// <summary>Sets the flow up.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the Load game flow and connects the new-game bar to it.</para>
    /// <para>When to use: When the client's screens exist.</para>
    /// <para>Expected outcome: <see cref="Flow"/> is ready to be added to the tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The client's parts.</param>
    public SoloLoadFlow(SoloLoadParts parts)
    {
        _parts = parts;
        Flow = new LoadGameFlow(parts.Settings, parts.Facts, () => SavedMatch.FolderOf(parts.Options().Matches), parts.Maps);
        Flow.LoadChosen += Begin;
        parts.Lobby.LoadRequested += Flow.Open;
    }

    /// <summary>Gets the Load game flow, which the client adds to its tree.</summary>
    public LoadGameFlow Flow { get; }

    /// <summary>Gets whether the start that runs or ran loads a saved match.</summary>
    public bool IsLoading { get; private set; }

    /// <summary>Gives the links that a played match uses to open Load game… and to toast its file.</summary>
    /// <remarks>
    /// <para>Purpose: The played match opens the flow and shows "Loaded {file}." once.</para>
    /// <para>When to use: When a match is shown.</para>
    /// <para>Expected outcome: The name is given only for a match that was loaded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchFileLinks Links() => new(Flow.Open, IsLoading ? _loadedName : null);

    /// <summary>Forgets a load, when another kind of start begins.</summary>
    /// <remarks>
    /// <para>Purpose: A new match is worded and remembered as a new match.</para>
    /// <para>When to use: When Start is pressed.</para>
    /// <para>Expected outcome: <see cref="IsLoading"/> is false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reset() => IsLoading = false;

    /// <summary>Loads a saved match, replacing the match that runs.</summary>
    /// <remarks>
    /// <para>Purpose: The old match is freed first, so two maps are never held together.</para>
    /// <para>When to use: When a file and the seats to hand over are chosen, or <c>load=</c> was given.</para>
    /// <para>Expected outcome: The loading screen shows, and the match follows from the client's start work.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="file">The file to load.</param>
    /// <param name="handover">The seats to hand to the AI and to give back.</param>
    public void Begin(string file, LoadHandover handover)
    {
        if (_parts.Start.IsRunning)
        {
            return;
        }

        if (_parts.Facts().Hosted)
        {
            _parts.FreeMatch();
            _parts.HostedLoad(file, handover);
            return;
        }

        _parts.FreeMatch();
        IsLoading = true;
        _loadedName = Path.GetFileName(file);
        MapLaunchOptions options = _parts.Options();
        var plan = new SavedMatchPlan(_parts.Packs(), options with { Relief = options.ReliefGiven ? options.Relief : ClientSettings.NameOf(_parts.Settings.Relief) }, _parts.Commanders.List.Shelf, _parts.Commanders.Keys.Remembered)
        {
            File = file,
            ToAi = handover.ToAi,
            ToHuman = handover.ToHuman,
        };
        _parts.Lobby.Visible = false;
        _parts.Loading.Visible = true;
        _parts.Loading.Begin("the saved game", AgentWars.Presentation.Progress.LoadKind.SavedGame);
        EngineGate gate = _parts.Gate;
        _parts.Start.Begin("Reading the saved game", (token, step) => SavedMatchStarter.RunAsync(plan, gate, step, token));
    }
}
