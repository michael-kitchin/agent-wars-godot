namespace AgentWars.Presentation.Playback;

/// <summary>What a marked hex shows.</summary>
/// <remarks>
/// <para>Purpose: Combat is marked in yellow, a loss in red.</para>
/// <para>When to use: In <see cref="PlaybackMark.Kind"/>.</para>
/// <para>Expected outcome: One of two values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum PlaybackMarkKind
{
    /// <summary>Something was fired at or fought over here.</summary>
    Combat,

    /// <summary>A unit was lost here.</summary>
    Loss,
}
