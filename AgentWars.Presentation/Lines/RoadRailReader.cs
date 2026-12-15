using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Lines;

/// <summary>Reads the display-only road and railway lines of a map.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>parseTerrainTacticalRoadRailVectorsJson</c> of the reference's <c>terrainRoadRailVectorsLoad.ts</c>. The lines are for drawing only and change no rule.</para>
/// <para>When to use: When a map's lines are loaded, on a worker.</para>
/// <para>Expected outcome: Only rows with a known kind and two or more valid points.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> when the envelope is wrong.</para>
/// </remarks>
public static class RoadRailReader
{
    /// <summary>The schema of the pack, when the document names one.</summary>
    /// <remarks>
    /// <para>Purpose: A pack of another schema is refused, and one with no schema is read.</para>
    /// <para>When to use: By <see cref="FromPack"/>.</para>
    /// <para>Expected outcome: <c>0.1.0</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string SupportedSchema = "0.1.0";

    /// <summary>The options that read the JSON of a pack held as text.</summary>
    /// <remarks>
    /// <para>Purpose: The same naming as <c>PackReader</c>.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: One options object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    /// <summary>Reads the lines of a text.</summary>
    /// <remarks>
    /// <para>Purpose: The text form of <see cref="Read"/>, for tests and tools.</para>
    /// <para>When to use: When the JSON is already in memory.</para>
    /// <para>Expected outcome: The valid lines, roads as <see cref="GroundLineKind.Road"/> and railways as <see cref="GroundLineKind.Railway"/>.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when the root is not an object, the rows are missing or the schema is not supported.</para>
    /// </remarks>
    /// <param name="json">The JSON text.</param>
    public static ImmutableArray<GroundLine> Parse(string json)
    {
        try
        {
            return FromPack(JsonSerializer.Deserialize<RoadRailPackJson>(json, Options) ?? throw new InvalidDataException("terrain road/rail vectors: root must be an object."));
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("terrain road/rail vectors: root must be an object. " + exception.Message, exception);
        }
    }

    /// <summary>Reads the lines of a zip.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the zip with the core's reader and keeps the valid rows.</para>
    /// <para>When to use: Once for a map, on a worker.</para>
    /// <para>Expected outcome: The valid lines.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> naming the pack when it is missing, damaged or of an unsupported schema.</para>
    /// </remarks>
    /// <param name="zipPath">The path of the road and railway zip.</param>
    public static ImmutableArray<GroundLine> Read(string zipPath)
    {
        RoadRailPackJson json = PackReader.Read<RoadRailPackJson>(zipPath);
        try
        {
            return FromPack(json);
        }
        catch (InvalidDataException exception)
        {
            throw new InvalidDataException($"{Path.GetFileName(zipPath)}: {exception.Message}", exception);
        }
    }

    /// <summary>Keeps the valid rows of a document.</summary>
    /// <remarks>
    /// <para>Purpose: Drops a row that has no known kind, or fewer than two valid points, and a point that is not two finite numbers inside the globe.</para>
    /// <para>When to use: By <see cref="Parse"/> and <see cref="Read"/>.</para>
    /// <para>Expected outcome: The lines in the order of the rows.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unsupported schema or missing rows.</para>
    /// </remarks>
    /// <param name="json">The document.</param>
    private static ImmutableArray<GroundLine> FromPack(RoadRailPackJson json)
    {
        if (json.SchemaVersion is not null && !string.Equals(json.SchemaVersion, SupportedSchema, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"terrain road/rail vectors: unsupported schema_version {json.SchemaVersion}.");
        }

        if (json.Rows is null)
        {
            throw new InvalidDataException("terrain road/rail vectors: rows must be an array.");
        }

        ImmutableArray<GroundLine>.Builder lines = ImmutableArray.CreateBuilder<GroundLine>(json.Rows.Count);
        foreach (JsonElement row in json.Rows)
        {
            if (row.ValueKind != JsonValueKind.Object || !row.TryGetProperty("kind", out JsonElement kindElement) || kindElement.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            GroundLineKind? kind = kindElement.GetString() switch
            {
                "road" => GroundLineKind.Road,
                "rail" => GroundLineKind.Railway,
                _ => null,
            };
            if (kind is null || !row.TryGetProperty("points", out JsonElement pointsElement) || pointsElement.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            ImmutableArray<LatLng>.Builder points = ImmutableArray.CreateBuilder<LatLng>(pointsElement.GetArrayLength());
            foreach (JsonElement pointElement in pointsElement.EnumerateArray())
            {
                if (TryPoint(pointElement, out LatLng point))
                {
                    points.Add(point);
                }
            }

            if (points.Count >= 2)
            {
                lines.Add(new GroundLine(kind.Value, points.DrainToImmutable()));
            }
        }

        return lines.ToImmutable();
    }

    /// <summary>Reads one latitude and longitude pair.</summary>
    /// <remarks>
    /// <para>Purpose: The checks of <c>parsePointTuple</c>: two numbers, finite, with the latitude within 90 and the longitude within 180.</para>
    /// <para>When to use: By <see cref="FromPack"/>.</para>
    /// <para>Expected outcome: True with the point, or false for a bad pair.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="element">The element of the points array.</param>
    /// <param name="point">The point when the pair is good.</param>
    private static bool TryPoint(JsonElement element, out LatLng point)
    {
        point = default;
        if (element.ValueKind != JsonValueKind.Array || element.GetArrayLength() != 2)
        {
            return false;
        }

        JsonElement first = element[0];
        JsonElement second = element[1];
        if (first.ValueKind != JsonValueKind.Number || second.ValueKind != JsonValueKind.Number)
        {
            return false;
        }

        double latitude = first.GetDouble();
        double longitude = second.GetDouble();
        if (!double.IsFinite(latitude) || !double.IsFinite(longitude) || Math.Abs(latitude) > 90.0 || Math.Abs(longitude) > 180.0)
        {
            return false;
        }

        point = new LatLng(latitude, longitude);
        return true;
    }
}
