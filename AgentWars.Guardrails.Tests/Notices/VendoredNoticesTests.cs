using AgentWars.Guardrails.Tests.Support;

namespace AgentWars.Guardrails.Tests.Notices;

/// <summary>Checks the engine's and the runtime's notices that the repository vendors under <c>licenses/</c>.</summary>
/// <remarks>
/// <para>Purpose: Every export carries these files, and a Godot or .NET upgrade that leaves the old folder behind would ship the wrong notices.</para>
/// <para>When to use: Runs with the guardrail tests. The runtime's patch version is checked by the export itself, because the build machine's SDK decides it.</para>
/// <para>Expected outcome: One Godot folder at the client's SDK version and one runtime folder at the client's target framework, each with its two non-empty files.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class VendoredNoticesTests
{
    private static string LicensesFolder() => Path.Combine(RepositoryFiles.Root(), "licenses");

    private static string OnlyFolder(string prefix)
    {
        string[] folders = [.. Directory.GetDirectories(LicensesFolder(), prefix + "*").Select(path => Path.GetFileName(path))];
        Assert.True(folders.Length == 1, $"licenses/ must hold exactly one {prefix}* folder, and holds {folders.Length}.");
        return folders[0];
    }

    private static void AssertFilled(string folder, params string[] names)
    {
        foreach (string name in names)
        {
            string file = Path.Combine(LicensesFolder(), folder, name);
            Assert.True(File.Exists(file) && new FileInfo(file).Length > 0, $"licenses/{folder}/{name} must exist and not be empty.");
        }
    }

    /// <summary>The engine folder matches the client's Godot SDK.</summary>
    [Fact]
    public void GodotNoticesAreForTheSdkVersion()
    {
        string folder = OnlyFolder("godot-");
        Assert.Equal("godot-" + ShippedPackages.GodotSdkVersion(), folder);
        AssertFilled(folder, "COPYRIGHT.txt", "LICENSE.txt");
    }

    /// <summary>The runtime folder matches the client's target framework by major and minor version.</summary>
    [Fact]
    public void RuntimeNoticesAreForTheTargetFramework()
    {
        string folder = OnlyFolder("dotnet-runtime-");
        string project = File.ReadAllText(Path.Combine(RepositoryFiles.Root(), "AgentWars.Godot", "AgentWars.Godot.csproj"));
        System.Text.RegularExpressions.Match target = System.Text.RegularExpressions.Regex.Match(project, @"<TargetFramework>net(?<version>\d+\.\d+)</TargetFramework>");
        Assert.True(target.Success, "The client project names no TargetFramework such as net10.0.");
        Assert.StartsWith("dotnet-runtime-" + target.Groups["version"].Value + ".", folder, StringComparison.Ordinal);
        AssertFilled(folder, "THIRD-PARTY-NOTICES.TXT", "LICENSE.TXT");
    }
}
