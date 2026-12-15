namespace AgentWars.Presentation.Lobby;

/// <summary>What the preview should do next.</summary>
/// <remarks>
/// <para>Purpose: The answer of <see cref="PreviewChoice"/> to a tick of the clock.</para>
/// <para>When to use: By the client's preview.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Load">The map to start loading now, or null.</param>
/// <param name="Cancel">Whether the load that runs should be cancelled.</param>
public readonly record struct PreviewStep(string? Load, bool Cancel);
