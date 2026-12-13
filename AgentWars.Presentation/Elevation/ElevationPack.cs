using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.IO.Compression;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Elevation;

/// <summary>An open elevation pack of one map.</summary>
/// <remarks>
/// <para>Purpose: Reads the manifest of <c>data/generated/elevation/&lt;map&gt;</c> and decodes tiles from its partition zips on demand, keeping each decoded tile until the pack is disposed.</para>
/// <para>When to use: Once for each map that the client draws. Only the client reads these packs, and the host never loads them.</para>
/// <para>Expected outcome: Tiles for covered addresses, the shared sea tile for an ocean tile, and null for a tile that the pack does not cover.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ElevationPack : IDisposable
{
    /// <summary>The manifest schema that this reader accepts.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses a pack that a newer pipeline wrote.</para>
    /// <para>When to use: By <see cref="Open"/>.</para>
    /// <para>Expected outcome: <c>1.0.0</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string SchemaVersion = "1.0.0";

    /// <summary>The folder of the pack, below <c>elevation</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Where the partition zips are.</para>
    /// <para>When to use: When opening a partition.</para>
    /// <para>Expected outcome: A folder path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly string _folder;

    /// <summary>The stored tiles.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a stored tile from an uncovered one without opening a zip.</para>
    /// <para>When to use: By <see cref="TileAt"/>.</para>
    /// <para>Expected outcome: Every address of the manifest's tile list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<TileAddress> _stored;

    /// <summary>The covered tiles that are all sea.</summary>
    /// <remarks>
    /// <para>Purpose: These tiles are not stored, and read as the shared sea tile.</para>
    /// <para>When to use: By <see cref="TileAt"/>.</para>
    /// <para>Expected outcome: Every address of the manifest's ocean list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<TileAddress> _ocean;

    /// <summary>The decoded tiles.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each tile once, for the life of the pack.</para>
    /// <para>When to use: By <see cref="TileAt"/>, from any thread.</para>
    /// <para>Expected outcome: Decoded tiles by address.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ConcurrentDictionary<TileAddress, ElevationTile> _decoded = new();

    /// <summary>The open partition zips.</summary>
    /// <remarks>
    /// <para>Purpose: Opens each partition once. A <see cref="ZipArchive"/> is not safe for several threads, so every read goes through <see cref="gate"/>.</para>
    /// <para>When to use: By <see cref="ReadPayload"/>.</para>
    /// <para>Expected outcome: Archives by partition key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<string, ZipArchive> _archives = [];

    /// <summary>The lock around reading bytes from the zips.</summary>
    /// <remarks>
    /// <para>Purpose: Lets decoding run outside the lock.</para>
    /// <para>When to use: By <see cref="ReadPayload"/> and <see cref="Dispose"/>.</para>
    /// <para>Expected outcome: One lock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly object _gate = new();

    /// <summary>Whether <see cref="Dispose"/> has run.</summary>
    /// <remarks>
    /// <para>Purpose: Stops a read after the archives are closed.</para>
    /// <para>When to use: By <see cref="ReadPayload"/>.</para>
    /// <para>Expected outcome: False until disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _disposed;

    /// <summary>Builds a pack from a checked manifest.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps construction private, so that every pack passed the schema and map checks.</para>
    /// <para>When to use: By <see cref="Open"/>.</para>
    /// <para>Expected outcome: A pack with its tile lists parsed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The pack folder.</param>
    /// <param name="manifest">The manifest.</param>
    private ElevationPack(string folder, ElevationPackJson manifest)
    {
        _folder = folder;
        Manifest = manifest;
        _stored = [.. manifest.Tiles.Select(TileAddress.Parse)];
        _ocean = [.. manifest.OceanTiles.Select(TileAddress.Parse)];
    }

    /// <summary>The manifest that the pack was opened from.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the zooms and the map to callers.</para>
    /// <para>When to use: When choosing which zoom to sample.</para>
    /// <para>Expected outcome: The checked manifest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ElevationPackJson Manifest { get; }

    /// <summary>Opens the pack of one map.</summary>
    /// <remarks>
    /// <para>Purpose: Reads <c>elevation/&lt;map&gt;/elevation_pack.json.zip</c> and checks its schema and map. It does not check the SHA-256 of the zips, which <c>generated_packs verify</c> does.</para>
    /// <para>When to use: When a map is loaded, off the main thread.</para>
    /// <para>Expected outcome: An open pack that the caller disposes.</para>
    /// </remarks>
    /// <param name="packFolder">The <c>data/generated</c> folder.</param>
    /// <param name="mapId">The map ID.</param>
    /// <exception cref="InvalidDataException">The manifest is missing or bad, has another schema, or belongs to another map. The message names the map, not the path.</exception>
    public static ElevationPack Open(string packFolder, string mapId)
    {
        string folder = Path.Combine(packFolder, "elevation", mapId);
        string manifestPath = Path.Combine(folder, "elevation_pack.json.zip");
        if (!File.Exists(manifestPath))
        {
            throw new InvalidDataException($"The map {mapId} has no elevation pack.");
        }

        ElevationPackJson manifest = PackReader.Read<ElevationPackJson>(manifestPath);
        if (!string.Equals(manifest.SchemaVersion, SchemaVersion, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"The elevation pack of {mapId} has schema {manifest.SchemaVersion}, not {SchemaVersion}.");
        }

        if (!string.Equals(manifest.MapId, mapId, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"The elevation pack in the folder of {mapId} belongs to {manifest.MapId}.");
        }

        return new ElevationPack(folder, manifest);
    }

    /// <summary>Gives a tile, decoding it the first time.</summary>
    /// <remarks>
    /// <para>Purpose: Looks the address up in the manifest, then reads and decodes the member of its partition zip. Reading bytes is under a lock and decoding is not.</para>
    /// <para>When to use: By the sampler, from any thread.</para>
    /// <para>Expected outcome: The tile, the shared sea tile for an ocean tile, or null when the pack does not cover the address.</para>
    /// </remarks>
    /// <param name="address">The tile's address.</param>
    /// <exception cref="InvalidDataException">The partition zip or its member is missing or has the wrong length.</exception>
    /// <exception cref="ObjectDisposedException">The pack was disposed.</exception>
    public ElevationTile? TileAt(TileAddress address)
    {
        if (_ocean.Contains(address))
        {
            return ElevationTile.Ocean;
        }

        if (!_stored.Contains(address))
        {
            return null;
        }

        if (_decoded.TryGetValue(address, out ElevationTile? known))
        {
            return known;
        }

        return _decoded.GetOrAdd(address, ElevationTile.Decode(ReadPayload(address)));
    }

    /// <summary>Closes the open zips.</summary>
    /// <remarks>
    /// <para>Purpose: Releases the file handles. Decoded tiles stay valid for callers that still hold them.</para>
    /// <para>When to use: When the map is left.</para>
    /// <para>Expected outcome: Later <see cref="TileAt"/> calls for tiles that are not decoded throw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            foreach (ZipArchive archive in _archives.Values)
            {
                archive.Dispose();
            }

            _archives.Clear();
        }
    }

    /// <summary>Reads the inflated bytes of one tile.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the partition on first use and copies one member out, under the lock.</para>
    /// <para>When to use: By <see cref="TileAt"/> for a stored tile that is not decoded yet.</para>
    /// <para>Expected outcome: The tile's bytes.</para>
    /// </remarks>
    /// <param name="address">The tile's address.</param>
    /// <exception cref="InvalidDataException">The partition is not in the manifest, or the zip or member is missing.</exception>
    /// <exception cref="ObjectDisposedException">The pack was disposed.</exception>
    private byte[] ReadPayload(TileAddress address)
    {
        string key = address.PartitionKey();
        if (!Manifest.Partitions.ContainsKey(key))
        {
            throw new InvalidDataException($"The elevation pack of {Manifest.MapId} lists tile {address} but not its partition {key}.");
        }

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_archives.TryGetValue(key, out ZipArchive? archive))
            {
                string path = Path.Combine(_folder, key + ".zip");
                if (!File.Exists(path))
                {
                    throw new InvalidDataException($"The elevation pack of {Manifest.MapId} is missing {key}.zip.");
                }

                archive = new ZipArchive(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read), ZipArchiveMode.Read);
                _archives[key] = archive;
            }

            ZipArchiveEntry entry = archive.GetEntry(address + ".bin")
                ?? throw new InvalidDataException($"The elevation pack of {Manifest.MapId} is missing tile {address} in {key}.zip.");
            using Stream stream = entry.Open();
            byte[] payload = new byte[entry.Length];
            stream.ReadExactly(payload);
            return payload;
        }
    }
}
