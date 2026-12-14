namespace AgentWars.Presentation.Playback;

/// <summary>What a playback line shows.</summary>
/// <remarks>
/// <para>Purpose: Chooses the look of a line: dotted, dashed, solid, or in a seat's color.</para>
/// <para>When to use: In <see cref="PlaybackLine.Kind"/>.</para>
/// <para>Expected outcome: One of four values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum PlaybackLineKind
{
    /// <summary>A missile on its dotted crimson line.</summary>
    Launch,

    /// <summary>An air unit flying out on the dashed crimson arrow.</summary>
    Outbound,

    /// <summary>An air unit flying home on a line in its seat's color.</summary>
    Return,

    /// <summary>The solid crimson arrow of ground fire, or the dashed one when only air units fired.</summary>
    Shot,
}
