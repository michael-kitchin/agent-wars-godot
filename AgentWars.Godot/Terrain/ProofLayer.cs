using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The sample coins and the sample route of the map proof.</summary>
/// <remarks>
/// <para>Purpose: Holds the two layers that only the proof draws, so a match shares the terrain, the looks, the picking and the trees without them.</para>
/// <para>When to use: Make one for a scene whose content has proof data, and add it with <see cref="MapScene.AddLayer"/>.</para>
/// <para>Expected outcome: Coins and a route on the ground that follow the relief.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ProofLayer : Node3D, IGroundLayer
{
    /// <summary>The coins.</summary>
    private readonly TokenLayer _tokens = new();

    /// <summary>The terrain that the route is drawn on.</summary>
    private readonly TerrainView _terrain;

    /// <summary>The route.</summary>
    private readonly RouteLayer _route;

    /// <summary>The route's cells.</summary>
    private readonly ProofContent _proof;

    /// <summary>Builds the coins and the route.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the nodes under the scene and its terrain columns.</para>
    /// <para>When to use: Once, on the main thread, after the terrain is built.</para>
    /// <para>Expected outcome: The proof's coins and route are drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The built terrain.</param>
    /// <param name="proof">The sample content.</param>
    public ProofLayer(TerrainView terrain, ProofContent proof)
    {
        _terrain = terrain;
        _proof = proof;
        _tokens.Build(terrain, proof.Coins, proof.SideColors);
        _route = new RouteLayer { Name = "Route" };
        AddChild(_route);
        _route.Build(terrain, RouteLine.Build(terrain.Ground!, proof.Route));
    }

    /// <summary>Turns the coins to the camera and sizes their badges and symbols for it.</summary>
    /// <remarks>
    /// <para>Purpose: The coins follow the same camera rules as a match's coins.</para>
    /// <para>When to use: Each frame, from <see cref="MapScene"/>.</para>
    /// <para>Expected outcome: Nothing is written when nothing changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="yawDegrees">The camera's turn.</param>
    /// <param name="distance">The camera's distance from its target.</param>
    /// <param name="viewportHeight">The viewport's height in pixels.</param>
    public void Update(double yawDegrees, double distance, double viewportHeight) => _tokens.Update(yawDegrees, distance, viewportHeight);

    /// <summary>Puts the coins and the route on the new ground.</summary>
    /// <remarks>
    /// <para>Purpose: The coins move, and the route is built again.</para>
    /// <para>When to use: After the relief changes.</para>
    /// <para>Expected outcome: Both follow the ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    public void Refresh(DrawnGround ground)
    {
        _tokens.Refresh(ground);
        _route.Build(_terrain, RouteLine.Build(ground, _proof.Route));
    }
}
