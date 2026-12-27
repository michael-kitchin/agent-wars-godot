using AgentWars.Core.Maps;
using AgentWars.Godot.Terrain;
using AgentWars.Host.Runner;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Progress;

namespace AgentWars.Godot.Play;

/// <summary>What a finished start hands to the main thread.</summary>
/// <remarks>
/// <para>Purpose: Keeps the loaded map and the running match together until the main thread takes them.</para>
/// <para>When to use: <see cref="MatchStarter.Run"/> returns one, and <see cref="GameClient"/> hands it to a <see cref="PlayedMatch"/>.</para>
/// <para>Expected outcome: The pack stays open until the match on screen frees it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Loaded">The loaded map, which owns the open elevation pack.</param>
/// <param name="Session">The running match.</param>
internal sealed record Started(LoadedMap Loaded, IMatchSession Session, EngineGate Gate)
{
    /// <summary>The commanders of a loaded match for the cards, or none for a new one, whose seeds come from the new-game screen.</summary>
    public System.Collections.Immutable.ImmutableArray<CommanderSeed> Seeds { get; init; }

    /// <summary>Whether a saved match is being played on, which opens its console on Command.</summary>
    public bool Resumed { get; init; }
}

/// <summary>What a start needs.</summary>
/// <remarks>
/// <para>Purpose: Keeps the arguments of one start together.</para>
/// <para>When to use: <see cref="GameClient"/> makes one when Start is pressed.</para>
/// <para>Expected outcome: Immutable values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Packs">The folder that holds the packs.</param>
/// <param name="Options">The launch options, with the map and relief set.</param>
/// <param name="Request">The match's seats, seed and folder.</param>
/// <param name="Observe">Whether every seat is played by the host.</param>
internal sealed record StartPlan(string Packs, MapLaunchOptions Options, LocalMatchRequest Request, bool Observe, PreviewTake? Preview = null);

/// <summary>Loads a map and starts a match on it, on a worker.</summary>
/// <remarks>
/// <para>Purpose: Holds the work that runs off the main thread when Start is pressed.</para>
/// <para>When to use: From the body that <see cref="BackgroundLoad{T}"/> runs.</para>
/// <para>Expected outcome: A <see cref="Started"/>, or an exception with the pack closed.</para>
/// <para>Exceptions: <see cref="OperationCanceledException"/> when the load is cancelled.</para>
/// </remarks>
internal static class MatchStarter
{
    /// <summary>Loads the map once with its terrain, then starts the host's match with the same map.</summary>
    /// <remarks>
    /// <para>Purpose: One map load serves the match and the screen.</para>
    /// <para>When to use: On a worker.</para>
    /// <para>Expected outcome: The started match.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when cancelled.</para>
    /// </remarks>
    /// <param name="plan">What to start.</param>
    /// <param name="gate">The gate for engine calls.</param>
    /// <param name="step">Reports the step that runs.</param>
    /// <param name="token">Cancels the start.</param>
    internal static async Task<Started> RunAsync(StartPlan plan, EngineGate gate, Action<string> step, CancellationToken token)
    {
        LoadedMap loaded = await LoadAsync(plan, gate, step, token).ConfigureAwait(false) ?? throw new OperationCanceledException(token);
        try
        {
            step("Starting the match");
            MatchSession session = await MatchSession.StartAsync(plan.Request, loaded.Map, plan.Observe, token).ConfigureAwait(false);
            return new Started(loaded, session, gate);
        }
        catch
        {
            loaded.Pack.Dispose();
            throw;
        }
    }

    /// <summary>Takes the preview's map, or loads the map.</summary>
    /// <remarks>
    /// <para>Purpose: Start reuses the loaded map, or the load that still runs, and loads only when the preview has nothing.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: The map, or null when the start was cancelled. A map that fails to arrive disposes nothing twice.</para>
    /// <para>Exceptions: Whatever the preview's load threw.</para>
    /// </remarks>
    /// <param name="plan">The plan.</param>
    /// <param name="gate">The engine gate.</param>
    /// <param name="step">Where the step's name goes.</param>
    /// <param name="token">The start's cancellation.</param>
    /// <returns>The map, or null.</returns>
    private static async Task<LoadedMap?> LoadAsync(StartPlan plan, EngineGate gate, Action<string> step, CancellationToken token)
    {
        if (plan.Preview is not { } taken)
        {
            return MapLoader.Load(plan.Packs, plan.Options, gate, token, proof: false, step: step);
        }

        step(LoadSteps.BuildingTerrain);
        LoadedMap? loaded = await taken.Load.ConfigureAwait(false);
        if (loaded is null)
        {
            return null;
        }

        if (token.IsCancellationRequested)
        {
            loaded.Pack.Dispose();
            return null;
        }

        return taken.NeedsImages ? PreviewMaps.Remake(loaded, gate, token) : loaded;
    }
}
