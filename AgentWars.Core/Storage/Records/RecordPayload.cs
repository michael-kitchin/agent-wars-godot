using System.IO.Compression;
using System.Text.Json;
using AgentWars.Core.Views;

namespace AgentWars.Core.Storage.Records;

/// <summary>Turns a payload into compressed JSON and back.</summary>
/// <remarks>
/// <para>Purpose: One form for every record's payload: JSON with the view converters and enum names, deflated with the base library.</para>
/// <para>When to use: By the table that writes records and by the reader.</para>
/// <para>Expected outcome: <see cref="Unpack{T}"/> gives back what <see cref="Pack"/> was given. A payload of a version this build does not know is refused.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for an unknown version or a payload that cannot be read.</para>
/// </remarks>
public static class RecordPayload
{
    /// <summary>The version of the payload form.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a later build change the form.</para>
    /// <para>When to use: Stored in <c>record_version</c>.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int Version = 1;

    /// <summary>Makes the compressed JSON of a payload.</summary>
    /// <remarks>
    /// <para>Purpose: Writes a record's payload.</para>
    /// <para>When to use: When a record is written.</para>
    /// <para>Expected outcome: The deflated JSON bytes of the payload's own type.</para>
    /// <para>Exceptions: Whatever the serializer throws for a payload that has no JSON form.</para>
    /// </remarks>
    /// <param name="payload">The payload.</param>
    public static byte[] Pack(object payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        return Compress(JsonSerializer.SerializeToUtf8Bytes(payload, payload.GetType(), ViewJson.Options));
    }

    /// <summary>Makes the compressed form of ready JSON.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a frame, which is built as JSON, use the same compression.</para>
    /// <para>When to use: When a frame is written.</para>
    /// <para>Expected outcome: The deflated bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="json">The UTF-8 JSON.</param>
    public static byte[] Compress(ReadOnlySpan<byte> json)
    {
        using var output = new MemoryStream();
        using (var deflate = new DeflateStream(output, CompressionLevel.Fastest, leaveOpen: true))
        {
            deflate.Write(json);
        }

        return output.ToArray();
    }

    /// <summary>Reads a payload of a known type.</summary>
    /// <remarks>
    /// <para>Purpose: Reads a record back.</para>
    /// <para>When to use: When a record's payload is needed.</para>
    /// <para>Expected outcome: The payload.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for an unknown version or a payload that does not read.</para>
    /// </remarks>
    /// <typeparam name="T">The payload's type.</typeparam>
    /// <param name="bytes">The stored bytes.</param>
    /// <param name="version">The stored version.</param>
    public static T Unpack<T>(byte[] bytes, int version)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(Decompress(bytes, version), ViewJson.Options) ?? throw new MatchStorageException("A record in the match file holds no payload.");
        }
        catch (JsonException exception)
        {
            throw new MatchStorageException("A record in the match file does not read.", exception);
        }
    }

    /// <summary>Reads the JSON text of a payload.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a frame be read as a document.</para>
    /// <para>When to use: When a frame is read.</para>
    /// <para>Expected outcome: The parsed document, which the caller disposes.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> for an unknown version or bytes that do not read.</para>
    /// </remarks>
    /// <param name="bytes">The stored bytes.</param>
    /// <param name="version">The stored version.</param>
    public static JsonDocument Document(byte[] bytes, int version)
    {
        try
        {
            return JsonDocument.Parse(Decompress(bytes, version));
        }
        catch (JsonException exception)
        {
            throw new MatchStorageException("A record in the match file does not read.", exception);
        }
    }

    /// <summary>Undoes the compression of a payload.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the version first, because another version could be packed in another way.</para>
    /// <para>When to use: By both ways to read a payload.</para>
    /// <para>Expected outcome: The JSON bytes.</para>
    /// <para>Exceptions: A storage exception for another version and for damaged bytes.</para>
    /// </remarks>
    private static byte[] Decompress(byte[] bytes, int version)
    {
        if (version != Version)
        {
            throw new MatchStorageException("A record in the match file has a form that this version does not know.");
        }

        try
        {
            using var input = new MemoryStream(bytes);
            using var deflate = new DeflateStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            deflate.CopyTo(output);
            return output.ToArray();
        }
        catch (InvalidDataException exception)
        {
            throw new MatchStorageException("A record in the match file does not read.", exception);
        }
    }
}
