using AgentWars.Core.Maps;
using AgentWars.Godot.Terrain;

namespace AgentWars.Godot.Play;

/// <summary>Lets the measurement time a real match.</summary>
/// <remarks>
/// <para>Purpose: <c>measure=</c> with <c>match=</c> times the frames of a running match at the wide, middle and close views. The match's turns advance by themselves while it is measured.</para>
/// <para>When to use: <see cref="GameClient"/> makes one for the match on screen and hands it to <see cref="MapMeasurement"/>.</para>
/// <para>Expected outcome: The camera of the match's map moves to the test places.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MeasuredMatch : IMeasuredScreen
{
    /// <summary>The game that owns the match.</summary>
    private readonly GameClient _client;

    /// <summary>The match's map on screen.</summary>
    private readonly MatchMap _map;

    /// <summary>The game map.</summary>
    private readonly GameMap _gameMap;

    /// <summary>Joins the measurement to a match.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what the measurement reads in one place.</para>
    /// <para>When to use: Once, when the match's map is built.</para>
    /// <para>Expected outcome: A measurable screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The game.</param>
    /// <param name="map">The map on screen.</param>
    /// <param name="gameMap">The game map.</param>
    internal MeasuredMatch(GameClient client, MatchMap map, GameMap gameMap)
    {
        _client = client;
        _map = map;
        _gameMap = gameMap;
    }

    /// <summary>Tells whether the match's map is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: The measurement begins when it is true.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True once the first board is drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsLoaded => _client.IsDrawn;

    /// <summary>Tells whether the match could not be started.</summary>
    /// <remarks>
    /// <para>Purpose: The measurement stops instead of waiting.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: False while the match runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasFailed => _client.HasFailed;

    /// <summary>The camera of the match's map.</summary>
    /// <remarks>
    /// <para>Purpose: The measurement nudges it every frame.</para>
    /// <para>When to use: After <see cref="IsLoaded"/> is true.</para>
    /// <para>Expected outcome: The rig.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CameraRig Camera => _map.Rig;

    /// <summary>Moves the camera to a named test place.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the camera at the wide, middle or close view.</para>
    /// <para>When to use: At the start of each measured view.</para>
    /// <para>Expected outcome: The camera moves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="command">The place: steep, flat, meridian, middle or widest.</param>
    public void OnCommand(string command) => _map.Place(command, _gameMap);
}
