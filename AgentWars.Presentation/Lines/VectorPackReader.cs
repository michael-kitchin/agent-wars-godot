using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Lines;

/// <summary>Reads the border pack and turns its stored integers back into latitudes and longitudes.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>decodePart</c> and <c>parseAdminBorderPack</c> of the reference's <c>vectorPackDecode.ts</c>. The Python writer stores each part as a first point and then steps, in whole units of <c>quantum_deg</c>.</para>
/// <para>When to use: When a map's lines are loaded, on a worker.</para>
/// <para>Expected outcome: The four border groups, each with its levels of detail and its decoded lines.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> when the schema, the kind or a group id is wrong, or the pack cannot be read.</para>
/// </remarks>
public static class VectorPackReader
{
    /// <summary>The schema that the client reads.</summary>
    /// <remarks>
    /// <para>Purpose: A pack of another schema is refused.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: <c>1.0.0</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string SchemaVersion = "1.0.0";

    /// <summary>The ids of the four border groups, in the order the reader lists them.</summary>
    /// <remarks>
    /// <para>Purpose: An unknown id fails the read, and a group the document leaves out is empty.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: The four ids.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<string> GroupIds { get; } = ["country", "country_disputed", "state", "state_disputed"];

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

    /// <summary>Turns one stored part into points.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>decodePart</c>. A part has a first latitude and longitude and then a step in each for every next point.</para>
    /// <para>When to use: For each part of a cell.</para>
    /// <para>Expected outcome: The points in degrees. A part with fewer than two points, or with an odd number of values, gives none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="part">The stored values.</param>
    /// <param name="quantumDeg">The size of one stored step in degrees.</param>
    public static ImmutableArray<LatLng> DecodePart(IReadOnlyList<long> part, double quantumDeg)
    {
        if (part.Count < 4 || part.Count % 2 != 0)
        {
            return [];
        }

        ImmutableArray<LatLng>.Builder points = ImmutableArray.CreateBuilder<LatLng>(part.Count / 2);
        double latitude = part[0] * quantumDeg;
        double longitude = part[1] * quantumDeg;
        points.Add(new LatLng(latitude, longitude));
        for (int index = 2; index < part.Count; index += 2)
        {
            latitude += part[index] * quantumDeg;
            longitude += part[index + 1] * quantumDeg;
            points.Add(new LatLng(latitude, longitude));
        }

        return points.MoveToImmutable();
    }

    /// <summary>Reads the border pack of a text.</summary>
    /// <remarks>
    /// <para>Purpose: The text form of <see cref="Read"/>, for tests and tools.</para>
    /// <para>When to use: When the JSON is already in memory.</para>
    /// <para>Expected outcome: The pack, checked.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> as <see cref="Check"/> says, and for text that is not the pack's JSON.</para>
    /// </remarks>
    /// <param name="json">The JSON text.</param>
    public static BorderPack Parse(string json)
    {
        try
        {
            return Check(JsonSerializer.Deserialize<BorderPackJson>(json, Options) ?? throw new InvalidDataException("The border document is empty."));
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The border document is not valid: " + exception.Message, exception);
        }
    }

    /// <summary>Reads the border pack from its zip.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the zip with the core's reader and checks the document.</para>
    /// <para>When to use: Once for a map, on a worker.</para>
    /// <para>Expected outcome: The pack, checked.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> naming the pack when it is missing, damaged or of another schema.</para>
    /// </remarks>
    /// <param name="zipPath">The path of <c>admin_borders.json.zip</c>.</param>
    public static BorderPack Read(string zipPath)
    {
        BorderPackJson json = PackReader.Read<BorderPackJson>(zipPath);
        try
        {
            return Check(json);
        }
        catch (InvalidDataException exception)
        {
            throw new InvalidDataException($"{Path.GetFileName(zipPath)}: {exception.Message}", exception);
        }
    }

    /// <summary>Checks a border document and lists its groups in order.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>parseAdminBorderPack</c>. A missing disputed group is normal, and an unknown id is not.</para>
    /// <para>When to use: By <see cref="Parse"/> and <see cref="Read"/>.</para>
    /// <para>Expected outcome: All four groups in the order of <see cref="GroupIds"/>, a group the document leaves out having no levels.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> naming <c>schema_version</c>, <c>kind</c> or <c>id</c>.</para>
    /// </remarks>
    /// <param name="json">The document.</param>
    private static BorderPack Check(BorderPackJson json)
    {
        if (!string.Equals(json.SchemaVersion, SchemaVersion, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"schema_version {json.SchemaVersion} is not {SchemaVersion}.");
        }

        if (!string.Equals(json.Kind, "admin_borders", StringComparison.Ordinal))
        {
            throw new InvalidDataException($"kind {json.Kind} is not admin_borders.");
        }

        foreach (BorderGroupJson group in json.Groups)
        {
            if (!GroupIds.Contains(group.Id, StringComparer.Ordinal))
            {
                throw new InvalidDataException($"id {group.Id} is not a border group.");
            }
        }

        ImmutableArray<BorderGroup> groups =
        [
            .. GroupIds.Select(id => new BorderGroup(
                id,
                [.. json.Groups.Where(group => string.Equals(group.Id, id, StringComparison.Ordinal)).SelectMany(group => group.Lods).Select(lod => Decode(lod, json.QuantumDeg))])),
        ];
        return new BorderPack(json.QuantumDeg, groups);
    }

    /// <summary>Decodes every part of one level of detail.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the cells into plain lines. The cells' keys only matter to a reader that draws part of a map, and this reader draws all of it.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: The lines of the level, in the order of the cells and parts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lod">The level.</param>
    /// <param name="quantumDeg">The size of one stored step in degrees.</param>
    private static BorderLod Decode(BorderLodJson lod, double quantumDeg) =>
        new(lod.MinZoom, lod.MaxZoom, lod.CellDeg, [.. lod.Cells.OrderBy(pair => pair.Key, StringComparer.Ordinal).SelectMany(pair => pair.Value).Select(part => DecodePart(part, quantumDeg)).Where(points => !points.IsDefaultOrEmpty)]);
}
