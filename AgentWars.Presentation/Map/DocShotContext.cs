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

    /// <summary>A saved match opened with <c>load=</c>, with its map drawn.</summary>
    LoadedMatch,

    /// <summary>The lobby of a hosted match, opened with <c>host=on</c>.</summary>
    HostLobby,

    /// <summary>An opened recording of the Electron game.</summary>
    RecordedMatch,

    /// <summary>A match that the client has just started with <c>match=</c>.</summary>
    StartedMatch,
}
