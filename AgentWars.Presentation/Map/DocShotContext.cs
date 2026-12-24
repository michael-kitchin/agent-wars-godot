namespace AgentWars.Presentation.Map;

/// <summary>What a documentation shot needs the client to have started.</summary>
/// <remarks>
/// <para>Purpose: Says which screen or match a <see cref="DocShot"/> is staged on, so that <see cref="DocShots.Check"/> can refuse options that start something else.</para>
/// <para>When to use: In the catalog of <see cref="DocShots"/>.</para>
/// <para>Expected outcome: One value for each shot.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum DocShotContext
{
    /// <summary>The title screen, with no match, recording or lobby.</summary>
    TitleScreen,

    /// <summary>The new-game screen, with no match, recording or lobby.</summary>
    NewGameScreen,
}
