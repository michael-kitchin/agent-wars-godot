using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>Reads the recorded h3-js answers in <c>reference/h3</c>.</summary>
/// <remarks>
/// <para>Purpose: Gives the geometry tests the reference's own answers, and refuses a damaged file by checking its case count and SHA-256 against <c>manifest.json</c>.</para>
/// <para>When to use: One call to <see cref="Read"/> for each function under test.</para>
/// <para>Expected outcome: Every case of the file, in file order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class H3GoldenFile
{
    /// <summary>The folder that the test build copies the golden files to.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the path in one place.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: A folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "H3Golden");

    /// <summary>Lists the function names that the manifest knows.</summary>
    /// <remarks>
    /// <para>Purpose: Lets one test check that every golden file has tests.</para>
    /// <para>When to use: In the coverage test.</para>
    /// <para>Expected outcome: The names, in manifest order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string[] ManifestNames()
    {
        using JsonDocument manifest = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Folder, "manifest.json")));
        return [.. manifest.RootElement.GetProperty("files").EnumerateObject().Select(file => file.Name)];
    }

    /// <summary>Reads and checks one golden file.</summary>
    /// <remarks>
    /// <para>Purpose: Decompresses the file, checks the SHA-256 of its text and its case count, and parses each line.</para>
    /// <para>When to use: At the start of a golden test.</para>
    /// <para>Expected outcome: All cases of the function.</para>
    /// </remarks>
    /// <param name="function">The h3-js function name, such as <c>gridDisk</c>.</param>
    /// <exception cref="InvalidDataException">The hash or the case count differs from the manifest.</exception>
    public static IReadOnlyList<GoldenCase> Read(string function)
    {
        using JsonDocument manifest = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Folder, "manifest.json")));
        JsonElement entry = manifest.RootElement.GetProperty("files").GetProperty(function);
        byte[] text = Decompress(Path.Combine(Folder, function + ".jsonl.gz"));
        string hash = Convert.ToHexStringLower(SHA256.HashData(text));
        if (hash != entry.GetProperty("sha256").GetString())
        {
            throw new InvalidDataException($"{function}: the file text does not match the manifest hash.");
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
            : throw new InvalidDataException($"{function}: {cases.Count} cases, not {entry.GetProperty("cases").GetInt32()}.");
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
