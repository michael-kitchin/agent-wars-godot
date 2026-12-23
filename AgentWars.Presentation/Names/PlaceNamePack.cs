using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Names;

/// <summary>The named places of the map, read from the name pack.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>parseMapLabelPack</c> of the reference's <c>mapLabelPack.ts</c>. It checks the schema and the kind, requires an id and a name, makes at least one anchor of each feature, and takes the bounds from the anchors.</para>
/// <para>When to use: Once for a map, on a worker, with <see cref="Read"/>. <see cref="Parse"/> serves tests and tools.</para>
/// <para>Expected outcome: The features in the pack's order.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> on a wrong schema or kind, a missing field, a kind outside the six, or a feature with no usable anchor.</para>
/// </remarks>
/// <param name="Features">The features, in the pack's order.</param>
public sealed record PlaceNamePack(ImmutableArray<PlaceNameFeature> Features)
{
    /// <summary>The schema that the client reads.</summary>
    /// <remarks>
    /// <para>Purpose: A pack of another schema is refused.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: <c>1.0.0</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string SchemaVersion = "1.0.0";

    /// <summary>The options that read the JSON of a pack held as text.</summary>
    /// <remarks>
    /// <para>Purpose: The same naming and required fields as <c>PackReader</c>.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: One options object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    /// <summary>Reads the name pack from its zip.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the zip with the core's reader and checks the document.</para>
    /// <para>When to use: Once for a map, on a worker.</para>
    /// <para>Expected outcome: The pack, checked.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> naming the pack when it is missing, damaged or wrong.</para>
    /// </remarks>
    /// <param name="zipPath">The path of <c>map_labels.json.zip</c>.</param>
    public static PlaceNamePack Read(string zipPath)
    {
        PlaceNamePackJson json = PackReader.Read<PlaceNamePackJson>(zipPath);
        try
        {
            return Check(json);
        }
        catch (InvalidDataException exception)
        {
            throw new InvalidDataException($"{Path.GetFileName(zipPath)}: {exception.Message}", exception);
        }
    }

    /// <summary>Reads the name pack from a text.</summary>
    /// <remarks>
    /// <para>Purpose: The text form of <see cref="Read"/>, for tests and tools.</para>
    /// <para>When to use: When the JSON is already in memory.</para>
    /// <para>Expected outcome: The pack, checked.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> as <see cref="Check"/> says, and for text that is not the pack's JSON.</para>
    /// </remarks>
    /// <param name="json">The JSON text.</param>
    public static PlaceNamePack Parse(string json)
    {
        try
        {
            return Check(JsonSerializer.Deserialize<PlaceNamePackJson>(json, Options) ?? throw new InvalidDataException("The name document is empty."));
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The name document is not valid: " + exception.Message, exception);
        }
    }

    /// <summary>Checks a document and turns its features into records.</summary>
    /// <remarks>
    /// <para>Purpose: Port of the checks of <c>parseMapLabelPack</c>, with the messages naming the field.</para>
    /// <para>When to use: By <see cref="Parse"/> and <see cref="Read"/>.</para>
    /// <para>Expected outcome: The pack.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> naming <c>schema_version</c>, <c>kind</c>, or the feature's index and field.</para>
    /// </remarks>
    /// <param name="json">The document.</param>
    private static PlaceNamePack Check(PlaceNamePackJson json)
    {
        if (!string.Equals(json.SchemaVersion, SchemaVersion, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"schema_version is not {SchemaVersion}.");
        }

        if (!string.Equals(json.Kind, "map_labels", StringComparison.Ordinal))
        {
            throw new InvalidDataException("kind is not map_labels.");
        }

        return new PlaceNamePack([.. json.Features.Select(Feature)]);
    }

    /// <summary>Turns one stored feature into a record.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>parseFeature</c> and <c>parseAnchors</c>.</para>
    /// <para>When to use: By <see cref="Check"/>, for each feature.</para>
    /// <para>Expected outcome: The feature, with bounds taken from its anchors.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown kind, an empty id or name, no anchors, or an anchor that is not a triple of finite numbers.</para>
    /// </remarks>
    /// <param name="json">The stored feature.</param>
    /// <param name="index">The feature's place in the pack, for the message.</param>
    private static PlaceNameFeature Feature(PlaceNameFeatureJson json, int index)
    {
        PlaceNameKind kind = KindOf(json.Kind) ?? throw new InvalidDataException($"features {index} kind is not a place-name kind.");
        if (string.IsNullOrEmpty(json.Id) || string.IsNullOrEmpty(json.Name))
        {
            throw new InvalidDataException($"features {index} id or name is not a string.");
        }

        if (!double.IsFinite(json.Rank) || !double.IsFinite(json.MinZoom))
        {
            throw new InvalidDataException($"features {index} rank or min_zoom is not a number.");
        }

        if (json.Anchors.Count == 0)
        {
            throw new InvalidDataException($"features {index} anchors is empty.");
        }

        ImmutableArray<PlaceNameAnchor>.Builder anchors = ImmutableArray.CreateBuilder<PlaceNameAnchor>(json.Anchors.Count);
        for (int anchor = 0; anchor < json.Anchors.Count; anchor++)
        {
            List<double> triple = json.Anchors[anchor];
            if (triple.Count < 3 || triple.Take(3).Any(value => !double.IsFinite(value)))
            {
                throw new InvalidDataException($"features {index} anchors {anchor} is not a triple.");
            }

            anchors.Add(new PlaceNameAnchor(triple[0], triple[1], triple[2]));
        }

        ImmutableArray<PlaceNameAnchor> all = anchors.MoveToImmutable();
        PlaceNameBounds bounds = new(all.Min(a => a.Longitude), all.Min(a => a.Latitude), all.Max(a => a.Longitude), all.Max(a => a.Latitude));
        return new PlaceNameFeature { Id = json.Id, Kind = kind, Name = json.Name, Rank = json.Rank, MinZoom = json.MinZoom, Anchors = all, Narrow = json.Narrow, Bounds = bounds };
    }

    /// <summary>Finds the kind that a stored word names.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>isLabelKind</c>. A river, a city or any other word is not a place-name kind.</para>
    /// <para>When to use: By <see cref="Feature"/>.</para>
    /// <para>Expected outcome: The kind, or null for an unknown word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="word">The stored word.</param>
    private static PlaceNameKind? KindOf(string word) => word switch
    {
        "continent" => PlaceNameKind.Continent,
        "country" => PlaceNameKind.Country,
        "state" => PlaceNameKind.State,
        "ocean" => PlaceNameKind.Ocean,
        "major_water" => PlaceNameKind.MajorWater,
        "minor_water" => PlaceNameKind.MinorWater,
        _ => null,
    };
}
