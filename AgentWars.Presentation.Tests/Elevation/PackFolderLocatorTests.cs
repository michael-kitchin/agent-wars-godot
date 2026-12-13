using AgentWars.Presentation.Elevation;

namespace AgentWars.Presentation.Tests.Elevation;

/// <summary>Tests the search for the pack folder.</summary>
/// <remarks>
/// <para>Purpose: Checks that the search walks up, takes the first match, skips blank starts and names what it tried.</para>
/// <para>When to use: Run after a change to <see cref="PackFolderLocator"/>.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PackFolderLocatorTests
{
    /// <summary>A blank start is skipped and a later start that holds the packs is found.</summary>
    /// <remarks>
    /// <para>Purpose: An exported program has no project folder, so its first start folder is empty.</para>
    /// <para>When to use: Run after a change to the locator.</para>
    /// <para>Expected outcome: The pack folder above the second start, and an error that lists only real folders when none matches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BlankStartsAreSkippedAndAncestorsAreSearched()
    {
        string root = Path.Combine(Path.GetTempPath(), "aw-locator-" + Guid.NewGuid().ToString("N"));
        string packs = Path.Combine(root, "data", "generated");
        string deep = Path.Combine(root, "a", "b");
        Directory.CreateDirectory(packs);
        Directory.CreateDirectory(deep);
        File.WriteAllText(Path.Combine(packs, "SHA256SUMS"), "x");
        try
        {
            Assert.Equal(packs, PackFolderLocator.Find(["", "  ", deep]));
            var error = Assert.Throws<DirectoryNotFoundException>(() => PackFolderLocator.Find(["", Path.Combine(Path.GetTempPath(), "aw-none-" + Guid.NewGuid().ToString("N"))]));
            Assert.Contains("aw-none-", error.Message, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
