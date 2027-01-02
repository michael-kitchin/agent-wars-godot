using AgentWars.Core.Geometry;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Play;

/// <summary>The saved views of the map, which a battle's scene glides away from and back to.</summary>
internal sealed partial class MatchMap
{
    /// <summary>Saves the camera and the console shift that it holds.</summary>
    /// <remarks>
    /// <para>Purpose: A battle glides this camera toward its hex, and closing brings the world map back as it was.</para>
    /// <para>When to use: Before the glide.</para>
    /// <para>Expected outcome: The state that <see cref="RestoreView"/> and <see cref="GlideBack"/> take.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal (CameraState Camera, float Shifted) CaptureView() => (_rig.Capture(), _pan.Shifted);

    /// <summary>Brings back the camera that <see cref="CaptureView"/> saved.</summary>
    /// <remarks>
    /// <para>Purpose: The console's shift is part of the pose, so it is kept with it and not applied twice.</para>
    /// <para>When to use: When a battle closes.</para>
    /// <para>Expected outcome: The camera stands as it did.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal void RestoreView((CameraState Camera, float Shifted) saved)
    {
        _rig.Restore(saved.Camera);
        _pan.Shifted = saved.Shifted;
    }

    /// <summary>Glides the camera back to a view that <see cref="CaptureView"/> saved.</summary>
    /// <remarks>
    /// <para>Purpose: Playback returns from a battle's map with the same move that took it there, and ends at the same camera as <see cref="RestoreView"/>.</para>
    /// <para>When to use: When a past battle's scene goes away.</para>
    /// <para>Expected outcome: The camera glides to the saved view, or cuts there with reduced motion.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="saved">The saved view.</param>
    internal void GlideBack((CameraState Camera, float Shifted) saved)
    {
        _pan.Shifted = saved.Shifted;
        _rig.GlideBack(saved.Camera);
    }

    /// <summary>Puts the camera where <see cref="GlideToward"/> ends, at once.</summary>
    /// <remarks>
    /// <para>Purpose: A glide back from a battle starts at the battle's hex, also when the camera never glided there.</para>
    /// <para>When to use: Before <see cref="GlideBack"/>.</para>
    /// <para>Expected outcome: The camera stands at the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public void StandAt(HexCell cell)
    {
        GlideToward(cell);
        _rig.Settle();
    }

    /// <summary>Sets the season of the shared look back to the board's.</summary>
    /// <remarks>
    /// <para>Purpose: A past battle's scene shares the look with this map and sets its own season.</para>
    /// <para>When to use: When such a scene goes away.</para>
    /// <para>Expected outcome: The light follows the board on the map. Nothing happens before the first board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal void RestoreSeason()
    {
        if (_board is not null)
        {
            _bands.SetSeason(_board.YearShare);
        }
    }
}
