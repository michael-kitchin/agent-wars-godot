using System.IO.Compression;
using System.Text.Json;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Maps;

/// <summary>Reads one zipped map pack.</summary>
/// <remarks>
/// <para>Purpose: Deserializes the JSON inside a pack's zip straight from the zip, because the unpacked files are git-ignored and a fresh clone has only the zips.</para>
/// <para>When to use: For every pack file. The record type states which fields are required.</para>
/// <para>Expected outcome: The deserialized value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PackReader
{
    /// <summary>The JSON options shared by every pack.</summary>
    /// <remarks>
    /// <para>Purpose: Reads snake_case names, and treats a record parameter without a default as a required field.</para>
    /// <para>When to use: By <see cref="Read{T}"/>.</para>
    /// <para>Expected outcome: One options object for the process.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    /// <summary>Reads the one JSON entry of a zip.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the zip, requires exactly one entry, and deserializes its stream without unpacking it to disk.</para>
    /// <para>When to use: Once for each pack file.</para>
    /// <para>Expected outcome: The deserialized value.</para>
    /// </remarks>
    /// <typeparam name="T">The record that mirrors the JSON.</typeparam>
    /// <param name="zipPath">The path of the <c>.json.zip</c> file.</param>
    /// <exception cref="InvalidDataException">The file is missing, is not a zip with one entry, or holds bad JSON. The message names the map's folder and the file.</exception>
    public static T Read<T>(string zipPath)
        where T : class
    {
        string name = PackPaths.Label(zipPath);
        GameLog.Debug("Reading pack {0}", name);
        try
        {
            using ZipArchive archive = ZipFile.OpenRead(zipPath);
            if (archive.Entries.Count != 1)
            {
                throw new InvalidDataException($"The zip has {archive.Entries.Count} entries, not 1.");
            }

            using Stream stream = archive.Entries[0].Open();
            return JsonSerializer.Deserialize<T>(stream, Options) ?? throw new InvalidDataException("The pack is empty.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            // The message of a file error holds the full path, so only the inner exception keeps it.
            string reason = exception is JsonException or InvalidDataException ? exception.Message : "The file is missing or cannot be opened.";
            // One line with no stack: a damaged pack is a start problem that the host program and the client each report in one sentence.
            GameLog.Error("Pack {0} could not be read ({1}). {2}", name, exception.GetType().Name, reason);
            throw new InvalidDataException($"{name}: the pack could not be read. {reason}", exception);
        }
    }

    /// <summary>Reads a value from JSON text with the pack options.</summary>
    /// <remarks>
    /// <para>Purpose: Lets tests build small packs in code with the same naming and required-field rules.</para>
    /// <para>When to use: In tests and in readers that already hold text.</para>
    /// <para>Expected outcome: The deserialized value.</para>
    /// </remarks>
    /// <typeparam name="T">The record that mirrors the JSON.</typeparam>
    /// <param name="json">The JSON text.</param>
    /// <param name="label">A name for error messages.</param>
    /// <exception cref="InvalidDataException">The JSON is bad or a required field is missing. The message names the label.</exception>
    internal static T Parse<T>(string json, string label)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, Options) ?? throw new InvalidDataException($"{label}: the pack is empty.");
        }
        catch (JsonException exception)
        {
            GameLog.Error("Pack {0} could not be read ({1}). {2}", label, exception.GetType().Name, exception.Message);
            throw new InvalidDataException($"{label}: the pack could not be read. {exception.Message}", exception);
        }
    }
}
