using Godot;

namespace AgentWars.Godot.DocShots;

/// <summary>Stages one documentation picture's state in the client.</summary>
/// <remarks>
/// <para>Purpose: The <c>docshot=</c> option puts the client into a named state through the same methods that a player's input calls. Each shot implements this interface, on the pattern of <see cref="LaunchPanelOpener"/>. A scene only stages presentation state and never changes a rule.</para>
/// <para>When to use: <see cref="DocShotDirector"/> asks <see cref="CanTry"/> each frame, then <see cref="TryStage"/> until it returns true, then <see cref="CropRect"/> once for the picture.</para>
/// <para>Expected outcome: <see cref="CropRect"/> comes from the client's own controls, so a layout change never silently cuts a picture.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal interface IDocShotScene
{
    /// <summary>Tells whether the screen or match that the shot starts from is shown.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing can be staged before the screen has been built.</para>
    /// <para>When to use: Each frame, until it is true.</para>
    /// <para>Expected outcome: True once the controls the shot needs exist.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tree">The scene tree.</param>
    bool CanTry(SceneTree tree);

    /// <summary>Puts the client into the shot's state.</summary>
    /// <remarks>
    /// <para>Purpose: Presses, picks or hovers what a player would.</para>
    /// <para>When to use: Each frame after <see cref="CanTry"/> is true, until it returns true.</para>
    /// <para>Expected outcome: True once the state stands. A step that is taken once is never taken twice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tree">The scene tree.</param>
    bool TryStage(SceneTree tree);

    /// <summary>The rectangle of the picture in window pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Names the control the picture shows, so the driver crops it.</para>
    /// <para>When to use: Once, after the state has settled.</para>
    /// <para>Expected outcome: A rectangle inside the window, or null for the whole window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tree">The scene tree.</param>
    Rect2I? CropRect(SceneTree tree);
}
