using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests of the search for the map packs by the host program.</summary>
/// <remarks>
/// <para>Purpose: Proves that a host program in a download finds the packs beside the download's program, that <c>--data</c> still wins, and that a failed search names no folder.</para>
/// <para>When to use: Run them after a change to <see cref="PackFolders"/> or to the pack folder search.</para>
/// <para>Expected outcome: Every layout is made in a temporary folder, so nothing in the repository is read.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PackFoldersFindTests
{
    /// <summary>The layout of a download: the packs in the top folder and the program in a data folder below it.</summary>
    [Fact]
    public void ADownloadsPacksAreFoundFromTheProgramsDataFolder()
    {
        using var folder = new TemporaryFolder();
        string packs = MakePacks(folder.Path);
        string program = Path.Combine(folder.Path, "data_AgentWars.Godot_x");
        Directory.CreateDirectory(program);

        Assert.Equal(packs, PackFolders.Find(Parse([]), program));
    }

    /// <summary>The <c>--data</c> folder wins over a pack folder that the walk would find.</summary>
    [Fact]
    public void TheDataOptionWinsOverAFoundFolder()
    {
        using var folder = new TemporaryFolder();
        MakePacks(folder.Path);
        string given = Path.Combine(folder.Path, "elsewhere");

        Assert.Equal(given, PackFolders.Find(Parse(["--data", given]), folder.Path));
    }

    /// <summary>With no packs above the program, the sentence is the same and holds no folder.</summary>
    [Fact]
    public void AFailedSearchNamesNoFolder()
    {
        using var folder = new TemporaryFolder();
        string program = Path.Combine(folder.Path, "program");
        Directory.CreateDirectory(program);

        DirectoryNotFoundException error = Assert.Throws<DirectoryNotFoundException>(() => PackFolders.Find(Parse([]), program));

        Assert.Equal("The map packs were not found. Give the folder with --data.", error.Message);
        Assert.DoesNotContain(folder.Path, error.Message, StringComparison.Ordinal);
    }

    /// <summary>Makes <c>data/generated/SHA256SUMS</c> under a folder and returns the pack folder.</summary>
    /// <param name="top">The folder to make it in.</param>
    private static string MakePacks(string top)
    {
        string packs = Path.Combine(top, "data", "generated");
        Directory.CreateDirectory(packs);
        File.WriteAllText(Path.Combine(packs, "SHA256SUMS"), "x");
        return packs;
    }

    /// <summary>Parses a local command line with two seats and the given extra arguments.</summary>
    /// <param name="extra">The arguments to add.</param>
    private static RunnerOptions Parse(string[] extra) => RunnerOptions.Parse(["local", "--seats", "human,ai", .. extra], _ => null);
}
