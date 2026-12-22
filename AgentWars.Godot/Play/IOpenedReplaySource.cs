using AgentWars.Presentation.Replay;

namespace AgentWars.Godot.Play;

/// <summary>A source of replay frames that must be opened before the replay can start.</summary>
/// <remarks>
/// <para>Purpose: The host's source asks for the list of turns over the connection, and the file's source reads it from the match file. Both answer later, so the replay waits for the list before it builds its player.</para>
/// <para>When to use: By <see cref="LiveReplay"/>.</para>
/// <para>Expected outcome: After <see cref="OpenAsync"/> ends without a sentence, <see cref="IReplayFrameSource.Turns"/> is fixed.</para>
/// <para>Exceptions: None from the members. A failure ends the task in a fault.</para>
/// </remarks>
internal interface IOpenedReplaySource : IReplayFrameSource
{
    /// <summary>Reads the list of turns that can be replayed.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes <see cref="IReplayFrameSource.Turns"/>.</para>
    /// <para>When to use: Once, when the replay is turned on.</para>
    /// <para>Expected outcome: A task that ends with null, or with the sentence for the player when the host refused the replay.</para>
    /// <para>Exceptions: The task faults when the list cannot be read.</para>
    /// </remarks>
    Task<string?> OpenAsync();

    /// <summary>Gives up every read that waits.</summary>
    /// <remarks>
    /// <para>Purpose: A replay that is left must not wait for an answer that will never be shown.</para>
    /// <para>When to use: When the replay closes.</para>
    /// <para>Expected outcome: Pending tasks are canceled, and a late answer is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    void Close();
}
