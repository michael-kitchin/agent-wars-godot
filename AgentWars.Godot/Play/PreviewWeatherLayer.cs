using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Draws the starting month's weather on the new-game preview.</summary>
/// <remarks>
/// <para>Purpose: The reference's preview shows each strategic hex's weather icon for the starting month and repaints it when the month or the weather option changes. This draws the same icons with the match's inspection layer, so they look as they do on the world map.</para>
/// <para>When to use: One for each preview scene. <see cref="Set"/> follows the new-game screen's choices, and <see cref="Update"/> runs each frame.</para>
/// <para>Expected outcome: One icon on each strategic hex while the weather option is on. Nothing is rebuilt when the map, the month and the option are the same as before.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "The layer belongs to the scene tree, which frees it with the preview.")]
internal sealed class PreviewWeatherLayer
{
    private readonly InspectionLayer _layer;

    private (string Map, int Month, BonusLevel Weather)? _drawn;

    /// <summary>Makes the layer and adds it to the scene.</summary>
    /// <remarks>
    /// <para>Purpose: The inspection layer is a ground layer, so the scene redraws it when the ground changes.</para>
    /// <para>When to use: When the preview's scene is built.</para>
    /// <para>Expected outcome: An empty layer in the scene.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parent">The node that holds the layer.</param>
    /// <param name="scene">The preview's scene.</param>
    public PreviewWeatherLayer(Node parent, MapScene scene)
    {
        _layer = new InspectionLayer(scene.Terrain) { Name = "PreviewWeather" };
        parent.AddChild(_layer);
        scene.AddLayer(_layer);
    }

    /// <summary>Draws the icons for the choices, when they changed.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the month and the weather option.</para>
    /// <para>When to use: When the preview's model changes.</para>
    /// <para>Expected outcome: The icons match the choices.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="options">The new-game screen's options.</param>
    public void Set(GameMap map, LobbyOptions options)
    {
        (string, int, BonusLevel) key = (map.Profile.Id, options.StartMonth, options.Weather);
        if (_drawn == key)
        {
            return;
        }

        _drawn = key;
        _layer.SetOverlays(PreviewWeather.Overlays(map, options));
    }

    /// <summary>Places the icons for the camera.</summary>
    /// <remarks>
    /// <para>Purpose: The layer keeps its icons the same size on the screen.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The icons follow the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="camera">The camera.</param>
    /// <param name="rig">The preview's camera rig.</param>
    public void Update(Camera3D camera, CameraRig rig) => _layer.Update(camera, rig.Pose, rig.Aspect);
}
