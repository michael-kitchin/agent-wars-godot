using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests of the check of the map packs at the start of the host program.</summary>
/// <remarks>
/// <para>Purpose: Proves that a pack whose summary cannot be read is a bad start with a sentence that names the type of the failure and no path, in place of a crash.</para>
/// <para>When to use: Run them after a change to <see cref="PackFolders"/>.</para>
/// <para>Expected outcome: The damaged copy is made in a temporary folder, never in the repository's data.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PackFoldersTests
{
    /// <summary>A damaged naming pack is refused at startup with the type of the failure and no path.</summary>
    [Fact]
    public void ADamagedSummaryIsABadStartThatNamesNoPath()
    {
        using var folder = new TemporaryFolder();
        string packs = Path.Combine(folder.Path, "packs");
        string naming = Path.Combine(packs, "terrain_res1_naming.json.zip");
        Directory.CreateDirectory(packs);
        File.WriteAllText(naming, "this is not a zip file");
        string settings = Path.Combine(folder.Path, "dedicated.json");
        File.WriteAllText(settings, """{ "map": "global", "seats": [{ "kind": "human" }, { "kind": "ai" }] }""");
        RunnerOptions options = RunnerOptions.Parse(["dedicated", "--settings", settings, "--data", packs], _ => null);

        FormatException refused = Assert.Throws<FormatException>(() => PackFolders.Check(options));

        Assert.StartsWith("The packs of global cannot be read (", refused.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(folder.Path, refused.Message, StringComparison.Ordinal);
    }
}
