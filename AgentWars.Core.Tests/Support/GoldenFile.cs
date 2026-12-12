using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads one folder of golden files that the reference exported, and checks each against its manifest.</summary>
/// <remarks>
/// <para>Purpose: Shares the manifest lookup, decompression, hash check and case count check between the h3 and the scenario golden sets.</para>
/// <para>When to use: Make one for a folder name, then call <see cref="Read"/> for each file.</para>
/// <para>Expected outcome: Every case of the file, in file order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class GoldenFile
{
    /// <summary>The folder that holds the files and <c>manifest.json</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the path for the methods below.</para>
    /// <para>When to use: By <see cref="ManifestNames"/> and <see cref="Read"/>.</para>
    /// <para>Expected outcome: A folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly string _folder;

    /// <summary>Makes a reader for a folder beside the test assembly.</summary>
    /// <remarks>
    /// <para>Purpose: Points the reader at one golden set.</para>
    /// <para>When to use: Once for each set, in a static field.</para>
    /// <para>Expected outcome: A reader that has not touched the disk yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folderName">The folder name that the test project's link gives, such as <c>H3Golden</c>.</param>
    public GoldenFile(string folderName) => _folder = Path.Combine(AppContext.BaseDirectory, folderName);

    /// <summary>Lists the file names that the manifest knows.</summary>
    /// <remarks>
    /// <para>Purpose: Lets one test check that every golden file has tests.</para>
    /// <para>When to use: In a coverage test.</para>
    /// <para>Expected outcome: The names, in manifest order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string[] ManifestNames()
    {
        using JsonDocument manifest = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(_folder, "manifest.json")));
        return [.. manifest.RootElement.GetProperty("files").EnumerateObject().Select(file => file.Name)];
    }

    /// <summary>Reads and checks one golden file.</summary>
    /// <remarks>
    /// <para>Purpose: Decompresses the file, checks the SHA-256 of its text and its case count, and parses each line.</para>
    /// <para>When to use: At the start of a golden test.</para>
    /// <para>Expected outcome: All cases of the file.</para>
    /// </remarks>
    /// <param name="name">The manifest name, such as <c>gridDisk</c> or <c>maps</c>.</param>
    /// <exception cref="InvalidDataException">The hash or the case count differs from the manifest.</exception>
    public IReadOnlyList<GoldenCase> Read(string name)
    {
        using JsonDocument manifest = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(_folder, "manifest.json")));
        JsonElement entry = manifest.RootElement.GetProperty("files").GetProperty(name);
        byte[] text = Decompress(Path.Combine(_folder, name + ".jsonl.gz"));
        string hash = Convert.ToHexStringLower(SHA256.HashData(text));
        if (hash != entry.GetProperty("sha256").GetString())
        {
            throw new InvalidDataException($"{name}: the file text does not match the manifest hash.");
        }

        List<GoldenCase> cases = [];
        foreach (string line in Encoding.UTF8.GetString(text).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            using JsonDocument document = JsonDocument.Parse(line);
            JsonElement root = document.RootElement;
            cases.Add(new GoldenCase(
                root.GetProperty("args").Clone(),
                root.TryGetProperty("result", out JsonElement result) ? result.Clone() : null,
                root.TryGetProperty("errorCode", out JsonElement code) ? code.GetInt32() : null));
        }

        return cases.Count == entry.GetProperty("cases").GetInt32()
            ? cases
            : throw new InvalidDataException($"{name}: {cases.Count} cases, not {entry.GetProperty("cases").GetInt32()}.");
    }

    /// <summary>Decompresses a gzip file into memory.</summary>
    /// <remarks>
    /// <para>Purpose: The hash covers the uncompressed text.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The bytes of the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The file path.</param>
    private static byte[] Decompress(string path)
    {
        using FileStream file = File.OpenRead(path);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var buffer = new MemoryStream();
        gzip.CopyTo(buffer);
        return buffer.ToArray();
    }
}
