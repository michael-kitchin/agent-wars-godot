using AgentWars.Host.Protocol;

namespace AgentWars.Host.Clients;

/// <summary>The state of a connection to a host.</summary>
/// <remarks>
/// <para>Purpose: Gives the screens one value to draw the connection from: the stage, the attempt number while reconnecting, why it ended, the host's goodbye and a sentence for the console.</para>
/// <para>When to use: Read from <see cref="RemoteConnection.State"/> or <see cref="RemoteConnection.TryReadState"/>.</para>
/// <para>Expected outcome: The message holds no address and nothing that the host sent.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Stage">Where the connection stands.</param>
/// <param name="Attempt">The attempt in progress, from 1, while reconnecting, otherwise 0.</param>
/// <param name="End">Why it ended, or <see cref="RemoteEnd.None"/>.</param>
/// <param name="Goodbye">The host's reason when it said goodbye, otherwise null.</param>
/// <param name="Message">A sentence for the console, or an empty text.</param>
public sealed record RemoteState(RemoteStage Stage, int Attempt, RemoteEnd End, GoodbyeReason? Goodbye, string Message)
{
    /// <summary>The stage of the host that the last sign-in found.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the client whether to open the lobby or the match.</para>
    /// <para>When to use: Read when the stage is <see cref="RemoteStage.SignedIn"/>.</para>
    /// <para>Expected outcome: Null before the first sign-in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SignInStage? HostStage { get; init; }

    /// <summary>The reason of a refusal, when the host refused the sign-in.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the join screen mark the field that was wrong.</para>
    /// <para>When to use: Read when <see cref="End"/> is <see cref="RemoteEnd.Refused"/>.</para>
    /// <para>Expected outcome: Null otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RefusalReason? Refusal { get; init; }

    /// <summary>Whether the player may ask for another round of attempts.</summary>
    /// <remarks>
    /// <para>Purpose: Shows a Retry button after the last attempt.</para>
    /// <para>When to use: Read when the stage is <see cref="RemoteStage.Ended"/>.</para>
    /// <para>Expected outcome: True only after every attempt failed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanRetry => End == RemoteEnd.GaveUp;
}
