using AgentWars.Presentation.Map;

namespace AgentWars.Godot.DocShots;

/// <summary>Picks the staging of a documentation shot.</summary>
/// <remarks>
/// <para>Purpose: One place that maps each <see cref="DocShot"/> to the scene class that stages it.</para>
/// <para>When to use: By <see cref="DocShotDirector"/>.</para>
/// <para>Expected outcome: A scene for every shot of the catalog.</para>
/// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for <see cref="DocShot.None"/>.</para>
/// </remarks>
internal static class DocShotScenes
{
    /// <summary>Makes the scene of a shot.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the class by the shot's context.</para>
    /// <para>When to use: Once, by the director.</para>
    /// <para>Expected outcome: A scene that has staged nothing.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for <see cref="DocShot.None"/>.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public static IDocShotScene For(DocShot shot) => shot switch
    {
        DocShot.TitleScreen or DocShot.NewGameGlobal or DocShot.StartButton or DocShot.NoModelButton or DocShot.ModelPopover or DocShot.RegionalPreview or DocShot.NetworkLobby => new ScreenDocShots(shot),
        DocShot.CommandTab or DocShot.ReadyDoneOpen or DocShot.SaveLoadMenu or DocShot.MatchOpener => new MatchDocShots(shot),
        _ => throw new ArgumentOutOfRangeException(nameof(shot), shot, "There is no shot to stage."),
    };
}
