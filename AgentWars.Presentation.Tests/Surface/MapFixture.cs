using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Loads each committed map at most once for a group of tests.</summary>
/// <remarks>
/// <para>Purpose: Loading the global map takes seconds, so the tests that need a map share one fixture instead of loading it again.</para>
/// <para>When to use: Add <c>[Collection(LoadedMapsGroup.Name)]</c> to a test class and take a <see cref="MapFixture"/> in its constructor.</para>
/// <para>Expected outcome: The same <see cref="GameMap"/> for the same ID.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapFixture
{
    /// <summary>The maps loaded so far.</summary>
    /// <remarks>
    /// <para>Purpose: Caches each map by ID.</para>
    /// <para>When to use: By <see cref="Map"/>.</para>
    /// <para>Expected outcome: Lazy loads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<string, Lazy<GameMap>> _maps = [];

    /// <summary>The Miller surfaces built so far.</summary>
    /// <remarks>
    /// <para>Purpose: Building the global surface takes about 16 seconds, so tests that need one share it.</para>
    /// <para>When to use: By <see cref="MillerSurface"/>.</para>
    /// <para>Expected outcome: Lazy builds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<string, Lazy<MapSurface>> _surfaces = [];

    /// <summary>The lock around the cache.</summary>
    /// <remarks>
    /// <para>Purpose: Tests of one collection run one after the other, but the lock keeps the fixture safe if that changes.</para>
    /// <para>When to use: By <see cref="Map"/>.</para>
    /// <para>Expected outcome: One lock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly object _gate = new();

    /// <summary>Gives the Miller surface of a map, building it the first time.</summary>
    /// <remarks>
    /// <para>Purpose: Real heights, cells and borders for tests of tokens, trees and routes.</para>
    /// <para>When to use: In a test that needs a whole map's surface.</para>
    /// <para>Expected outcome: The same surface for the same ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    public MapSurface MillerSurface(string mapId)
    {
        Lazy<MapSurface> lazy;
        lock (_gate)
        {
            if (!_surfaces.TryGetValue(mapId, out Lazy<MapSurface>? found))
            {
                found = new Lazy<MapSurface>(() => PickingChecker.BuildSurface(Map(mapId), new MillerProjection()));
                _surfaces[mapId] = found;
            }

            lazy = found;
        }

        return lazy.Value;
    }

    /// <summary>Gives a map, loading it the first time.</summary>
    /// <remarks>
    /// <para>Purpose: Shares loaded maps between tests.</para>
    /// <para>When to use: At the start of a test that needs a real map.</para>
    /// <para>Expected outcome: The loaded map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    public GameMap Map(string mapId)
    {
        Lazy<GameMap> lazy;
        lock (_gate)
        {
            if (!_maps.TryGetValue(mapId, out Lazy<GameMap>? found))
            {
                found = new Lazy<GameMap>(() => GameMapLoader.Load(PackFolder.Root(), mapId));
                _maps[mapId] = found;
            }

            lazy = found;
        }

        return lazy.Value;
    }
}

/// <summary>The xunit collection that shares one <see cref="MapFixture"/>.</summary>
/// <remarks>
/// <para>Purpose: Lets several test classes use the same loaded maps.</para>
/// <para>When to use: Name it in the <c>[Collection]</c> attribute of a test class.</para>
/// <para>Expected outcome: One fixture for the run.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[CollectionDefinition(Name)]
public sealed class LoadedMapsGroup : ICollectionFixture<MapFixture>
{
    /// <summary>The collection's name.</summary>
    /// <remarks>
    /// <para>Purpose: One string that the attribute and the definition share.</para>
    /// <para>When to use: In the <c>[Collection]</c> attribute.</para>
    /// <para>Expected outcome: A fixed name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Name = "Loaded maps";
}
