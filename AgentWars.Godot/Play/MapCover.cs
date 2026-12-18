using AgentWars.Godot.Terrain;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Covers the world map while a battle shows.</summary>
/// <remarks>
/// <para>Purpose: While a battle shows, the map keeps its state and its camera but draws nothing and takes no input. The map's node itself stays visible, because the lights are its children. A disabled node gets no input either. The details leave the loading group, so that a screenshot of a battle does not wait for them. Uncovering makes the map's camera the current one again.</para>
/// <para>When to use: One for a <see cref="MatchMap"/>, set when a battle opens and when it closes.</para>
/// <para>Expected outcome: Covered, nothing of the map shows or runs. Uncovered, as before.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="scene">The terrain scene and everything drawn on it.</param>
/// <param name="inspection">The inspection layer, which is a child of the map and not of the scene.</param>
/// <param name="rig">The map's camera rig.</param>
/// <param name="input">The map's input node.</param>
/// <param name="details">The lines and names of the map.</param>
internal sealed class MapCover(MapScene scene, Node3D inspection, CameraRig rig, Node input, MapDetails details)
{
    /// <summary>Tells whether a battle covers the map.</summary>
    /// <remarks>
    /// <para>Purpose: The map's per-frame step stops while it is true.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: False until <see cref="Set"/> covers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsCovered { get; private set; }

    /// <summary>Covers the map or uncovers it.</summary>
    /// <remarks>
    /// <para>Purpose: Switches everything that draws or listens.</para>
    /// <para>When to use: When a battle opens and when it closes.</para>
    /// <para>Expected outcome: As described on the class. Nothing happens when the state does not change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="covered">Whether a battle covers the map.</param>
    public void Set(bool covered)
    {
        if (covered == IsCovered)
        {
            return;
        }

        IsCovered = covered;
        scene.Visible = !covered;
        inspection.Visible = !covered;
        Node.ProcessModeEnum mode = covered ? Node.ProcessModeEnum.Disabled : Node.ProcessModeEnum.Inherit;
        scene.ProcessMode = mode;
        rig.ProcessMode = mode;
        input.ProcessMode = mode;
        details.ProcessMode = mode;
        if (covered)
        {
            details.Release();
        }
        else
        {
            rig.GetNode<Camera3D>("Camera").MakeCurrent();
        }
    }
}
