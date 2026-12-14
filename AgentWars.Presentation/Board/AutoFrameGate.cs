using AgentWars.Core.State;

namespace AgentWars.Presentation.Board;

/// <summary>The facts that decide whether the camera frames the units on its own.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>AutomaticUnitFrameGate</c>, without battles.</para>
/// <para>When to use: Passed to <see cref="MapFraming.ShouldAutoFrame"/> each time a view arrives or playback ends.</para>
/// <para>Expected outcome: An immutable set of facts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Observing">Whether this client observes.</param>
/// <param name="AutoAdvance">Whether the next-turn checkbox is ticked.</param>
/// <param name="Phase">The phase of the match.</param>
/// <param name="PlaybackRunning">Whether a playback is on the screen.</param>
/// <param name="TurnNumber">The turn of the view on the screen.</param>
/// <param name="FramedTurnNumber">The turn that the camera last framed, or null.</param>
public sealed record AutoFrameGate(bool Observing, bool AutoAdvance, MatchPhase Phase, bool PlaybackRunning, int TurnNumber, int? FramedTurnNumber);
