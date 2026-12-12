using System.IO.Compression;
using System.Text;
using System.Text.Json;
using AgentWars.Presentation.Elevation;

namespace AgentWars.Presentation.Tests.Elevation;

/// <summary>Builds small elevation packs on disk for tests.</summary>
/// <remarks>
/// <para>Purpose: Writes the same layout as <c>elevation_pack.py</c>, from heights that a test chooses, so that no test needs the real packs or the raw data.</para>
/// <para>When to use: In elevation and sampler tests.</para>
/// <para>Expected outcome: A temporary folder holding <c>elevation/&lt;map&gt;</c>, which the caller deletes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TestPackBuilder
{
    /// <summary>Encodes one tile in the pack's layout.</summary>
    /// <remarks>
    /// <para>Purpose: The reverse of <see cref="ElevationTile.Decode"/>, written independently as the Python encoder is.</para>
    /// <para>When to use: When a test needs a payload.</para>
    /// <para>Expected outcome: 139,264 bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="height">Gives the height of the pixel at a column and row.</param>
    /// <param name="water">Gives whether the pixel is water.</param>
    public static byte[] Encode(Func<int, int, int> height, Func<int, int, bool> water)
    {
        byte[] payload = new byte[ElevationTile.PayloadLength];
        for (int row = 0; row < 256; row++)
        {
            for (int column = 0; column < 256; column++)
            {
                int left = column > 0 ? height(column - 1, row) : (row > 0 ? height(0, row - 1) : 0);
                int delta = unchecked((short)(height(column, row) - left));
                int index = (row * 256) + column;
                payload[index] = (byte)(delta & 0xFF);
                payload[65536 + index] = (byte)((delta >> 8) & 0xFF);
                if (water(column, row))
                {
                    payload[131072 + (index >> 3)] |= (byte)(0x80 >> (index & 7));
                }
            }
        }

        return payload;
    }

    /// <summary>Writes a pack with the given tiles into a folder.</summary>
    /// <remarks>
    /// <para>Purpose: Creates the partition zips and the manifest zip.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: The <c>data/generated</c> stand-in folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="root">The folder to write into.</param>
    /// <param name="mapId">The map ID in the manifest and the folder name.</param>
    /// <param name="zooms">The strategic and battle zoom.</param>
    /// <param name="tiles">The stored tiles and their payloads.</param>
    /// <param name="ocean">The ocean tile names.</param>
    /// <param name="schema">The schema text to write.</param>
    public static void Write(string root, string mapId, (int Strategic, int Battle) zooms, IReadOnlyDictionary<string, byte[]> tiles, IEnumerable<string> ocean, string schema = "1.0.0")
    {
        string folder = Path.Combine(root, "elevation", mapId);
        Directory.CreateDirectory(folder);
        Dictionary<string, string> partitions = [];
        foreach (IGrouping<string, KeyValuePair<string, byte[]>> group in tiles.GroupBy(pair => TileAddress.Parse(pair.Key).PartitionKey()))
        {
            using FileStream file = File.Create(Path.Combine(folder, group.Key + ".zip"));
            using ZipArchive archive = new(file, ZipArchiveMode.Create);
            foreach (KeyValuePair<string, byte[]> pair in group)
            {
                using Stream entry = archive.CreateEntry(pair.Key + ".bin").Open();
                entry.Write(pair.Value);
            }

            partitions[group.Key] = new string('0', 64);
        }

        var manifest = new Dictionary<string, object>
        {
            ["schema_version"] = schema,
            ["map_id"] = mapId,
            ["strategic_zoom"] = zooms.Strategic,
            ["battle_zoom"] = zooms.Battle,
            ["settings_hash"] = new string('a', 64),
            ["sources_hash"] = new string('b', 64),
            ["partitions"] = partitions,
            ["tiles"] = tiles.Keys.Order(StringComparer.Ordinal).ToArray(),
            ["ocean_tiles"] = ocean.ToArray(),
        };
        using FileStream manifestFile = File.Create(Path.Combine(folder, "elevation_pack.json.zip"));
        using ZipArchive manifestArchive = new(manifestFile, ZipArchiveMode.Create);
        using Stream manifestEntry = manifestArchive.CreateEntry("elevation_pack.json").Open();
        manifestEntry.Write(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(manifest)));
    }

    /// <summary>Writes a pack that covers the whole world at one zoom.</summary>
    /// <remarks>
    /// <para>Purpose: Gives surface tests a world whose heights and water they define as functions of the world pixel.</para>
    /// <para>When to use: At the start of a test that needs elevation without the real packs.</para>
    /// <para>Expected outcome: A pack whose strategic and battle zoom are both <paramref name="zoom"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="root">The folder to write into.</param>
    /// <param name="mapId">The map ID.</param>
    /// <param name="zoom">The zoom, which should be small because every tile is written.</param>
    /// <param name="height">The height at a world pixel.</param>
    /// <param name="water">Whether a world pixel is water.</param>
    public static void WriteWorld(string root, string mapId, int zoom, Func<int, int, int> height, Func<int, int, bool> water)
    {
        Dictionary<string, byte[]> tiles = [];
        for (int y = 0; y < 1 << zoom; y++)
        {
            for (int x = 0; x < 1 << zoom; x++)
            {
                int tileX = x;
                int tileY = y;
                tiles[$"{zoom}/{x}/{y}"] = Encode((c, r) => height((tileX * 256) + c, (tileY * 256) + r), (c, r) => water((tileX * 256) + c, (tileY * 256) + r));
            }
        }

        Write(root, mapId, (zoom, zoom), tiles, []);
    }

    /// <summary>Makes a new empty folder under the system temp folder.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test its own place to write.</para>
    /// <para>When to use: At the start of a test, with a <c>finally</c> that deletes it.</para>
    /// <para>Expected outcome: The path of a new folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string NewFolder()
    {
        string path = Path.Combine(Path.GetTempPath(), "agentwars-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
