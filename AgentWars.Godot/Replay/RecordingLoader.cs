using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Replay;

namespace AgentWars.Godot.Replay;

/// <summary>What the loader needs to open one recording.</summary>
/// <remarks>
/// <para>Purpose: Keeps the loader's parameters together.</para>
/// <para>When to use: Made on the main thread when a recording is chosen.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Path">The file, which is never logged or shown.</param>
/// <param name="Packs">The folder of the map packs.</param>
/// <param name="Options">The launch options, with the relief that applies.</param>
/// <param name="Installed">The installed maps, which the check of the map reads.</param>
/// <param name="WantedTurn">The turn number to open on, or null for the last.</param>
internal sealed record RecordingRequest(string Path, string Packs, MapLaunchOptions Options, ImmutableArray<MapSummary> Installed, int? WantedTurn);

/// <summary>Opens a recording and its map on a worker.</summary>
/// <remarks>
/// <para>Purpose: Reads the file, checks that its map is installed before anything big is loaded, loads the map, checks that the recording fits it and reads the first frame. A recording that cannot be watched gives one sentence from <see cref="RecordingMessages"/>.</para>
/// <para>When to use: On a worker, through a background load.</para>
/// <para>Expected outcome: A <see cref="RecordingOpening"/>. Only a cancellation throws.</para>
/// <para>Exceptions: <see cref="OperationCanceledException"/> when the token ends the load.</para>
/// </remarks>
internal static class RecordingLoader
{
    /// <summary>Opens the recording and loads its map.</summary>
    /// <remarks>
    /// <para>Purpose: Does the whole open. A damaged file or a map that does not fit is a refusal. Any other failure logs only the type of the error, because its message can hold the path.</para>
    /// <para>When to use: On a worker.</para>
    /// <para>Expected outcome: The opening, with the pack closed again when it is a refusal.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when the token ends the load.</para>
    /// </remarks>
    /// <param name="request">What to open.</param>
    /// <param name="gate">The gate for engine calls from workers.</param>
    /// <param name="step">Receives the text of each step.</param>
    /// <param name="token">Ends the load.</param>
    public static RecordingOpening Load(RecordingRequest request, EngineGate gate, Action<string> step, CancellationToken token)
    {
        LoadedMap? loaded = null;
        try
        {
            step("Reading the recording");
            MatchRecording recording = MatchRecording.Open(request.Path, token);
            if (!request.Installed.Any(map => string.Equals(map.Id, recording.MapId, StringComparison.Ordinal)))
            {
                GameLog.Info("A recording needs the map {0}, which is not installed", recording.MapId);
                return new RecordingOpening(null, RecordingMessages.MapNotInstalled(recording.MapId));
            }

            MapLaunchOptions options = request.Options with { MapId = recording.MapId };
            loaded = MapLoader.Load(request.Packs, options, gate, token, proof: false, step: step) ?? throw new OperationCanceledException(token);
            try
            {
                recording.CheckMap(loaded.Map);
            }
            catch (RecordingException exception) when (exception.Problem == RecordingProblem.MapDiffers)
            {
                GameLog.Info("A recording does not fit the installed map {0}", recording.MapId);
                loaded.Pack.Dispose();
                return new RecordingOpening(null, RecordingMessages.MapDiffers(recording.MapId));
            }

            step("Reading the battles");
            recording = recording.WithBattles(loaded.Map, token);
            step("Reading the first turn");
            var frames = new ReplayFrames(recording, loaded.Map);
            int index = StepOf(recording, request.WantedTurn);
            return new RecordingOpening(new OpenedRecording(recording, loaded, frames, index, frames.Read(index), recording.FinalView(loaded.Map)), null);
        }
        catch (RecordingException exception)
        {
            loaded?.Pack.Dispose();
            GameLog.Info("A recording was refused: {0}", exception.Problem);
            return new RecordingOpening(null, RecordingMessages.For(exception.Problem));
        }
        catch (OperationCanceledException)
        {
            loaded?.Pack.Dispose();
            throw;
        }
        catch (Exception exception)
        {
            // The message of a file reader can hold the path, so only the type is logged.
            loaded?.Pack.Dispose();
            GameLog.Info("A recording could not be read ({0})", exception.GetType().Name);
            return new RecordingOpening(null, RecordingMessages.For(RecordingProblem.Damaged));
        }
    }

    /// <summary>Finds the step that opens first.</summary>
    /// <remarks>
    /// <para>Purpose: The wanted turn number gives its step. A turn that the recording lacks is noted and the last step is used.</para>
    /// <para>When to use: By <see cref="Load"/>.</para>
    /// <para>Expected outcome: A step of the recording.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="recording">The open recording.</param>
    /// <param name="wanted">The wanted turn number, or null.</param>
    private static int StepOf(MatchRecording recording, int? wanted)
    {
        int index = OpeningStep.OfTurn(recording.Steps, wanted);
        if (wanted is int turn && recording.Steps[index].Turn != turn)
        {
            GameLog.Info("The recording has no turn {0}. Its last step is used", turn);
        }

        return index;
    }
}
