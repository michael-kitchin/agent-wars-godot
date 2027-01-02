using AgentWars.Core.Recordings;
using AgentWars.Core.Views;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Replay;

namespace AgentWars.Godot.Replay;

/// <summary>What a finished open hands to the main thread.</summary>
/// <remarks>
/// <para>Purpose: Holds the recording, its loaded map, the frames that read its steps and the first frame, so the screen can draw at once.</para>
/// <para>When to use: Made by <see cref="RecordingLoader"/> on a worker and taken by the game client on the main thread.</para>
/// <para>Expected outcome: The loaded map owns the open elevation pack, which the screen disposes when it is closed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Recording">The open recording.</param>
/// <param name="Loaded">The loaded map.</param>
/// <param name="Frames">Reads the steps of the recording.</param>
/// <param name="Step">The step that opens first, counted from 0.</param>
/// <param name="First">The frame of that step.</param>
/// <param name="Final">The newest view of the match, which holds its result also when the last step is a beat.</param>
internal sealed record OpenedRecording(MatchRecording Recording, LoadedMap Loaded, ReplayFrames Frames, int Step, ReplayFrame First, MatchView Final);

/// <summary>The result of opening a recording.</summary>
/// <remarks>
/// <para>Purpose: Either the opened recording or one sentence that says why not. A refusal is an answer and not an error, so nothing about the file is logged.</para>
/// <para>When to use: Returned by <see cref="RecordingLoader.Load"/>.</para>
/// <para>Expected outcome: Exactly one of the two is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Opened">The opened recording, or null.</param>
/// <param name="Refusal">The sentence for the loading screen, or null.</param>
internal sealed record RecordingOpening(OpenedRecording? Opened, string? Refusal);
