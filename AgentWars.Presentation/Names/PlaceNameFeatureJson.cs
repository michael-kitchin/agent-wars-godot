namespace AgentWars.Presentation.Names;

/// <summary>One feature of the name pack, as the zip stores it.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a feature of <c>basemap/vectors/map_labels.json</c> so that <c>PackReader</c> can deserialize it. <see cref="PlaceNamePack"/> checks it.</para>
/// <para>When to use: Only through <see cref="PlaceNamePack"/>.</para>
/// <para>Expected outcome: The fields as stored, with no checks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The id.</param>
/// <param name="Kind">The kind as a word, such as <c>major_water</c>.</param>
/// <param name="Name">The name.</param>
/// <param name="Rank">The rank.</param>
/// <param name="MinZoom">The smallest zoom.</param>
/// <param name="Anchors">Triples of latitude, longitude and radius in meters.</param>
/// <param name="Narrow">The strait flag, which older documents leave out.</param>
public sealed record PlaceNameFeatureJson(string Id, string Kind, string Name, double Rank, double MinZoom, List<List<double>> Anchors, bool Narrow = false);
