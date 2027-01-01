using AgentWars.Core.Timelines;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Clients;

/// <summary>The requests that a client makes of the host's replay.</summary>
/// <remarks>
/// <para>Purpose: Gives the replay of the turns and the replay of a battle's beats one place for their four requests.</para>
/// <para>When to use: Through <see cref="SeatClient.Replay"/>, when the player turns replay on and steps through it.</para>
/// <para>Expected outcome: Each method sends one request and returns when it is written. The host answers every one with a replay message that carries its request number. A closed connection drops the request without an error.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="send">Sends one message over the client's connection.</param>
public sealed class ReplayAsks(Func<ClientMessage, Task> send)
{
    /// <summary>Asks for the steps of the playback.</summary>
    /// <remarks>
    /// <para>Purpose: Opens a playback.</para>
    /// <para>When to use: When the playback turns on.</para>
    /// <para>Expected outcome: A <see cref="ReplayTimelineArrived"/> with the number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request's number.</param>
    public Task TimelineAsync(int request) => send(new ReplayTimelineRequest(request));

    /// <summary>Asks the host for the turns that a replay can show.</summary>
    /// <remarks>
    /// <para>Purpose: Opens a replay of the match in progress.</para>
    /// <para>When to use: When the player turns replay on.</para>
    /// <para>Expected outcome: A <see cref="ReplayTurnsArrived"/> with the same request number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request number, which the client counts up.</param>
    public Task TurnsAsync(int request) => send(new ReplayTurnsRequest(request));

    /// <summary>Asks the host for one recorded turn.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the replay one picture, as this seat may see it.</para>
    /// <para>When to use: After the turns were answered, one request at a time.</para>
    /// <para>Expected outcome: A <see cref="ReplayStepArrived"/> with the same request number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request number, which the client counts up.</param>
    /// <param name="step">The turn to show.</param>
    public Task StepAsync(int request, TimelineStep step) => send(new ReplayStepRequest(request, step));

    /// <summary>Asks the host for the beats of the open battle that a replay can show.</summary>
    /// <remarks>
    /// <para>Purpose: Opens a replay of the battle on screen.</para>
    /// <para>When to use: When the player turns replay on inside a battle that the client shows.</para>
    /// <para>Expected outcome: A <see cref="ReplayBeatsArrived"/> with the same request number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request number, which the client counts up.</param>
    /// <param name="battle">The id of the battle.</param>
    public Task BeatsAsync(int request, string battle) => send(new ReplayBeatsRequest(request, battle));

    /// <summary>Asks the host for one recorded beat of the open battle.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the beat replay one picture, as this seat may see the battle.</para>
    /// <para>When to use: After the beats were answered, one request at a time.</para>
    /// <para>Expected outcome: A <see cref="ReplayBeatArrived"/> with the same request number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request number, which the client counts up.</param>
    /// <param name="battle">The id of the battle.</param>
    /// <param name="beat">The beat to show, counted from 1.</param>
    public Task BeatAsync(int request, string battle, int beat) => send(new ReplayBeatRequest(request, battle, beat));
}
