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
    /// <summary>The shared reader for the <c>H3Golden</c> folder.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the folder name in one place and shares the hash and count checks with the other golden sets.</para>
    /// <para>When to use: By the methods below.</para>
    /// <para>Expected outcome: A reader for the folder beside the test assembly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GoldenFile Files = new("H3Golden");

    /// <summary>Lists the function names that the manifest knows.</summary>
    /// <remarks>
    /// <para>Purpose: Lets one test check that every golden file has tests.</para>
    /// <para>When to use: In the coverage test.</para>
    /// <para>Expected outcome: The names, in manifest order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string[] ManifestNames() => Files.ManifestNames();

    /// <summary>Reads and checks one golden file.</summary>
    /// <remarks>
    /// <para>Purpose: Decompresses the file, checks the SHA-256 of its text and its case count, and parses each line.</para>
    /// <para>When to use: At the start of a golden test.</para>
    /// <para>Expected outcome: All cases of the function.</para>
    /// </remarks>
    /// <param name="function">The h3-js function name, such as <c>gridDisk</c>.</param>
    /// <exception cref="InvalidDataException">The hash or the case count differs from the manifest.</exception>
    public static IReadOnlyList<GoldenCase> Read(string function) => Files.Read(function);
}
