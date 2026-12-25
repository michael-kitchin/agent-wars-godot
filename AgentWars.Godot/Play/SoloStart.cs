using AgentWars.Core.Maps;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Terrain;
using AgentWars.Host.Runner;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Progress;
using AgentWars.Presentation.Splash;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>What the start of a new match needs from the client.</summary>
/// <remarks>
/// <para>Purpose: Groups the client's screens and state, so the start takes one value.</para>
/// <para>When to use: Made once by the client, after its screens exist.</para>
/// <para>Expected outcome: A plain record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record SoloStartParts
{
    /// <summary>Gets the node that the start curtain is added to.</summary>
    public required Node Host { get; init; }

    /// <summary>Gets the root of the interface.</summary>
    public required Control InterfaceRoot { get; init; }

    /// <summary>Gets the tips' layer, or null.</summary>
    public required Func<TooltipLayer?> Tips { get; init; }

    /// <summary>Gets the new-game screen.</summary>
    public required LobbyScreen Lobby { get; init; }

    /// <summary>Gets the loading screen.</summary>
    public required LoadingScreen Loading { get; init; }

    /// <summary>Gets the preview, which hands its map to the start.</summary>
    public required LobbyPreview Preview { get; init; }

    /// <summary>Gets the client's start work.</summary>
    public required BackgroundLoad<Started> Start { get; init; }

    /// <summary>Gets the engine gate that the map load shares.</summary>
    public required EngineGate Gate { get; init; }

    /// <summary>Gets this computer's settings.</summary>
    public required ClientSettings Settings { get; init; }

    /// <summary>Gets the commanders' desk.</summary>
    public required CommanderDesk Commanders { get; init; }

    /// <summary>Gets the launch options.</summary>
    public required Func<MapLaunchOptions> Options { get; init; }

    /// <summary>Gets the folder of the map packs.</summary>
    public required Func<string> Packs { get; init; }

    /// <summary>Frees the match that runs, before the new one loads.</summary>
    public required Action FreeMatch { get; init; }

    /// <summary>Forgets that the last start was a load of a saved match.</summary>
    public required Action ResetLoad { get; init; }

    /// <summary>Gets whether the match's first picture is drawn.</summary>
    public required Func<bool> IsDrawn { get; init; }

    /// <summary>Gets whether a match is on screen.</summary>
    public required Func<bool> HasMatch { get; init; }
}

/// <summary>Starts a new match from the new-game screen, behind the loading screen or a still picture of the preloaded map.</summary>
/// <remarks>
/// <para>Purpose: Keeps the start out of the client's main class and owns the start curtain.</para>
/// <para>When to use: One for the client, made when its screens exist.</para>
/// <para>Expected outcome: The old match is freed, then the new one loads on a worker. A start on the drawn global map shows no loading screen.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SoloStart
{
    /// <summary>The client's parts.</summary>
    private readonly SoloStartParts _parts;

    /// <summary>The curtain of the start under way, or null.</summary>
    private StartCurtain? _curtain;

    /// <summary>Keeps the parts.</summary>
    /// <remarks>
    /// <para>Purpose: Ready for the first start.</para>
    /// <para>When to use: When the client's screens exist.</para>
    /// <para>Expected outcome: Nothing starts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The client's parts.</param>
    public SoloStart(SoloStartParts parts) => _parts = parts;

    /// <summary>Stops the old match, if any, and starts loading the chosen one.</summary>
    /// <remarks>
    /// <para>Purpose: Two matches' maps are never held together, and the global map alone takes about 1.9 GB.</para>
    /// <para>When to use: When Start is pressed and the question, if there was one, is answered.</para>
    /// <para>Expected outcome: The old match is freed, then the new one loads. Nothing happens while an earlier curtain has not yet let its start go on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The choices.</param>
    /// <param name="summary">The chosen map.</param>
    public void Begin(LobbyModel model, MapSummary summary)
    {
        if (_curtain is { IsArmed: true })
        {
            return;
        }

        _parts.FreeMatch();
        _parts.ResetLoad();
        if (!StartCurtainRule.SkipsLoading(summary.Id, _parts.Preview.HasDrawn(summary.Id)))
        {
            Load(model, summary, curtained: false);
            return;
        }

        var curtain = new StartCurtain { Name = "StartCurtain", IsDrawn = _parts.IsDrawn, HasMatch = _parts.HasMatch, IsStarting = () => _parts.Start.IsRunning, Stranded = ShowFailure };
        curtain.TreeExiting += () =>
        {
            if (_curtain == curtain)
            {
                _curtain = null;
            }
        };
        _curtain = curtain;
        _parts.Host.AddChild(curtain);
        curtain.Arm(new CurtainTargets(_parts.InterfaceRoot, _parts.Tips()), () => Load(model, summary, curtained: true));
    }

    /// <summary>Brings back the loading screen for a failed start.</summary>
    /// <remarks>
    /// <para>Purpose: The failure's sentence and Back are on the loading screen.</para>
    /// <para>When to use: Before the loading screen is told of a failure, and by the curtain when the start ended with no match.</para>
    /// <para>Expected outcome: No curtain, and the loading screen shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ShowFailure()
    {
        _curtain?.Lift();
        _curtain = null;
        _parts.Loading.Visible = true;
    }

    /// <summary>Takes the preview's map, hides the new-game screen and starts the match on a worker.</summary>
    /// <remarks>
    /// <para>Purpose: Loads the map once, then starts the host's match with the same map and takes the seat.</para>
    /// <para>When to use: At once, or when the curtain has its picture.</para>
    /// <para>Expected outcome: The start runs. The loading screen is ready either way, so a failure can show it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The choices.</param>
    /// <param name="summary">The chosen map.</param>
    /// <param name="curtained">Whether a curtain covers the screen, so the loading screen stays hidden.</param>
    private void Load(LobbyModel model, MapSummary summary, bool curtained)
    {
        MapLaunchOptions launch = _parts.Options();
        PreviewTake? take = _parts.Preview.Take(summary.Id);
        _parts.Lobby.Visible = false;
        _parts.Loading.Visible = !curtained;
        _parts.Loading.Begin(summary.DisplayName);
        MapLaunchOptions options = launch with { MapId = summary.Id, Relief = ReliefChoice.NameFor(launch, _parts.Settings) };
        LocalMatchRequest request = _parts.Commanders.Equip(new LocalMatchRequest(model.ToSeatRequests(), launch.Seed ?? (uint)System.Security.Cryptography.RandomNumberGenerator.GetInt32(int.MaxValue), launch.Matches) { Settings = model.Options.ToMatchSettings(model.ObserveOnly), FullDetail = launch.FullDetail }, model);
        var plan = new StartPlan(_parts.Packs(), options, request, model.ObserveOnly, take);
        EngineGate gate = _parts.Gate;
        _parts.Start.Begin(LoadSteps.ReadingMapData, (token, step) => MatchStarter.RunAsync(plan, gate, step, token));
    }
}
