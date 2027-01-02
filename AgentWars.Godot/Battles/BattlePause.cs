using AgentWars.Core.Views;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Battles;

namespace AgentWars.Godot.Battles;

/// <summary>What the pause of a live battle reads and moves, which its host gives it.</summary>
internal sealed record BattlePauseLinks
{
    /// <summary>What the match offers battles.</summary>
    public required BattleHostParts Host { get; init; }

    /// <summary>The header, orders and tips of the battle.</summary>
    public required BattleWiring Wiring { get; init; }

    /// <summary>The loads of the scene, which hold the world map's view from before the battle.</summary>
    public required BattleLoading Loading { get; init; }

    /// <summary>The watching of a battle of other sides.</summary>
    public required BattleWatching Watching { get; init; }

    /// <summary>The world around the battle.</summary>
    public required BattleWorld World { get; init; }

    /// <summary>Gives the battle's scene, or null when none is open.</summary>
    public required Func<BattleMap?> Map { get; init; }

    /// <summary>Gives the view that the scene shows.</summary>
    public required Func<BattleView?> Shown { get; init; }

    /// <summary>Gives whether the battle stands still: no beat plays, no ending shows, no update waits and Ready was not pressed.</summary>
    public required Func<bool> Still { get; init; }

    /// <summary>Tells the host that the battle is back, so that it draws its Ready state again.</summary>
    public required Action Resumed { get; init; }
}

/// <summary>Sets the battle on screen aside while playback shows the history of the match, and brings it back.</summary>
/// <remarks>
/// <para>Purpose: Playback draws past beats on a scene of its own, so the live scene is only hidden and stopped. Its camera, selection and drafted orders stay as they are.</para>
/// <para>When to use: By the playback that was opened inside a battle.</para>
/// <para>Expected outcome: While <see cref="Suspended"/> is true the battle draws nothing, plays nothing, closes nothing and takes no key, and <see cref="Resume"/> shows it as it was.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="links">What the host gives it.</param>
internal sealed class BattlePause(BattlePauseLinks links)
{
    /// <summary>Gets whether the live battle is set aside for playback.</summary>
    public bool Suspended { get; private set; }

    /// <summary>Gets the battle view on screen, or null when no battle scene is open.</summary>
    public BattleView? OnScreen => links.Map() is null ? null : links.Shown();

    /// <summary>Gets whether playback may open over the battle.</summary>
    public bool CanPlayback => links.Still();

    /// <summary>Gets the world map's view from before the battle, which the battle gives back when it closes.</summary>
    public (CameraState Camera, float Shifted)? HomeView => links.Loading.Saved;

    /// <summary>Gets the camera of the battle's scene, or null when no scene is open.</summary>
    public (CameraState Camera, float Shifted)? Pose => links.Map()?.Viewpoint.Capture();

    /// <summary>Hides and stops the live scene and gives the screen back to the world map.</summary>
    /// <remarks>
    /// <para>Purpose: A past scene or a past turn takes the screen from here.</para>
    /// <para>When to use: When playback's first picture is ready. Nothing happens with no scene open.</para>
    /// <para>Expected outcome: The scene, its orders, its tips and its header are off the screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Suspend()
    {
        if (Suspended || links.Map() is not { } map)
        {
            return;
        }

        Suspended = true;
        map.Visible = false;
        map.ProcessMode = global::Godot.Node.ProcessModeEnum.Disabled;
        links.Wiring.Suspend();
        links.Host.Theater.Suspended = true;
    }

    /// <summary>Puts the live scene back on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving playback returns to the battle as it was.</para>
    /// <para>When to use: After the world map's camera and selection were restored. Nothing happens when the battle is not suspended.</para>
    /// <para>Expected outcome: The scene, its camera, selection and drafts are back, with its header and tips.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Resume()
    {
        if (!Suspended || links.Map() is not { } map)
        {
            return;
        }

        Suspended = false;
        map.Visible = true;
        map.ProcessMode = global::Godot.Node.ProcessModeEnum.Inherit;
        links.Wiring.Resume(map);
        map.SetRelief(links.Host.Relief);
        if (links.Shown() is { } view && links.World.View is { } strategic)
        {
            BattleScreen.Dress(map, links.Host.Map, strategic, view);
        }

        links.Host.Theater.Suspended = false;
        links.Resumed();
    }

    /// <summary>Tells a watched battle that playback used the Escape key, so that the same press does not leave the battle too.</summary>
    public void EscapeUsed() => links.Watching.EscapeUsed();
}
