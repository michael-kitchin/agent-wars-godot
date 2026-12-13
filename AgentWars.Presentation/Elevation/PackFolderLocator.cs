namespace AgentWars.Presentation.Elevation;

/// <summary>Finds the <c>data/generated</c> folder.</summary>
/// <remarks>
/// <para>Purpose: The client runs from the editor, from a build folder and from an export, so it walks up from where it starts until it finds the pack folder.</para>
/// <para>When to use: When the map screen starts loading.</para>
/// <para>Expected outcome: The absolute path of <c>data/generated</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PackFolderLocator
{
    /// <summary>Walks up from each start folder until <c>data/generated/SHA256SUMS</c> exists.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the packs without a configured path. An export under <c>dist/</c> that has no packs of its own finds the repository's, so tests of an export start it outside the repository.</para>
    /// <para>When to use: Once, with the folders to try in order.</para>
    /// <para>Expected outcome: The first match. A blank start folder is skipped, because an exported program has no project folder to give.</para>
    /// </remarks>
    /// <param name="startFolders">The folders to walk up from, in order of preference.</param>
    /// <exception cref="DirectoryNotFoundException">No start folder has a pack folder above it. The message lists what was tried.</exception>
    public static string Find(IEnumerable<string> startFolders)
    {
        List<string> tried = [];
        foreach (string start in startFolders.Where(folder => !string.IsNullOrWhiteSpace(folder)))
        {
            tried.Add(start);
            for (DirectoryInfo? folder = new(start); folder is not null; folder = folder.Parent)
            {
                string candidate = Path.Combine(folder.FullName, "data", "generated");
                if (File.Exists(Path.Combine(candidate, "SHA256SUMS")))
                {
                    return candidate;
                }
            }
        }

        throw new DirectoryNotFoundException($"No data/generated/SHA256SUMS was found above: {string.Join(", ", tried)}.");
    }
}
