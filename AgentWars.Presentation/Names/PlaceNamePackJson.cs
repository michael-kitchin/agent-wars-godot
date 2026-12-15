namespace AgentWars.Presentation.Names;

/// <summary>The JSON of the name pack, as the zip stores it.</summary>
/// <remarks>
/// <para>Purpose: Mirrors <c>basemap/vectors/map_labels.json</c>.</para>
/// <para>When to use: Only through <see cref="PlaceNamePack"/>.</para>
/// <para>Expected outcome: The fields as stored, with no checks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SchemaVersion">The schema, <c>1.0.0</c> for a pack the client reads.</param>
/// <param name="Kind">What the document holds, <c>map_labels</c> here.</param>
/// <param name="Features">The named places.</param>
public sealed record PlaceNamePackJson(string SchemaVersion, string Kind, List<PlaceNameFeatureJson> Features);
