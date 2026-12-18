using AgentWars.Presentation.Names;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>What the names of a map are made from, read off the main thread.</summary>
/// <remarks>
/// <para>Purpose: The name pack and the table of named city cells are read and built once, on a worker, so that a match never waits for them.</para>
/// <para>When to use: <see cref="Read"/> on a worker when the map is built.</para>
/// <para>Expected outcome: The pack and the table.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class PlaceNameData
{
    /// <summary>Wraps what was read.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the two parts together.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The data.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pack">The named places.</param>
    /// <param name="cities">The named city cells.</param>
    private PlaceNameData(PlaceNamePack pack, CityNameTable cities)
    {
        Pack = pack;
        Cities = cities;
        CityEntries = cities.Entries.ToDictionary(entry => entry.Key, StringComparer.Ordinal);
    }

    /// <summary>The named places.</summary>
    /// <remarks>
    /// <para>Purpose: The features of the frames.</para>
    /// <para>When to use: By the layer.</para>
    /// <para>Expected outcome: The pack's features.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlaceNamePack Pack { get; }

    /// <summary>The named city cells.</summary>
    /// <remarks>
    /// <para>Purpose: The city names of the detail view.</para>
    /// <para>When to use: By the layer.</para>
    /// <para>Expected outcome: The table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CityNameTable Cities { get; }

    /// <summary>The named city cells by their id.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the world place of a city name that a frame returned.</para>
    /// <para>When to use: By the layer.</para>
    /// <para>Expected outcome: One entry for each cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<string, CityNameEntry> CityEntries { get; }

    /// <summary>Reads the pack and builds the table.</summary>
    /// <remarks>
    /// <para>Purpose: The work of a worker.</para>
    /// <para>When to use: Once for a map.</para>
    /// <para>Expected outcome: The data.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when the pack is missing or wrong, and <see cref="OperationCanceledException"/> when the match is left.</para>
    /// </remarks>
    /// <param name="source">What to read.</param>
    /// <param name="frame">The surface frame.</param>
    /// <param name="cancellation">Stops the work.</param>
    public static PlaceNameData Read(MapDetailSource source, SurfaceFrame frame, CancellationToken cancellation)
    {
        PlaceNamePack pack = PlaceNamePack.Read(Path.Combine(source.PackFolder, "basemap", "vectors", "map_labels.json.zip"));
        cancellation.ThrowIfCancellationRequested();
        return new PlaceNameData(pack, new CityNameTable(source.Map, frame, source.Battle?.Cells));
    }
}
