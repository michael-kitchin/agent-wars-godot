using System.Xml.Linq;
using AgentWars.Guardrails.Tests.Support;

namespace AgentWars.Guardrails.Tests.Projects;

/// <summary>Checks which projects each project may reference.</summary>
/// <remarks>
/// <para>Purpose: Keeps the layers of the architecture apart. The core references nothing, the host and presentation reference the core, and only the client reaches the host and presentation together. The Godot check in <c>Directory.Build.targets</c> covers the Godot assembly itself.</para>
/// <para>When to use: Runs with the guardrail tests.</para>
/// <para>Expected outcome: Every project is in the table, with exactly the listed references.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ProjectReferenceTests
{
    /// <summary>The project references that each project may have.</summary>
    /// <remarks>
    /// <para>Purpose: The fixed table of the architecture. Each other test project references only the project it tests. A new project must be added here on purpose.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: One row for each project of the solution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<string, string[]> Allowed = new(StringComparer.Ordinal)
    {
        ["AgentWars.Core"] = [],
        ["AgentWars.Host"] = ["AgentWars.Core"],
        ["AgentWars.Presentation"] = ["AgentWars.Core"],
        ["AgentWars.Godot"] = ["AgentWars.Host", "AgentWars.Presentation"],
        ["AgentWars.Core.Tests"] = ["AgentWars.Core"],
        ["AgentWars.Host.Tests"] = ["AgentWars.Host"],
        ["AgentWars.Presentation.Tests"] = ["AgentWars.Presentation"],
        ["AgentWars.Guardrails.Tests"] = [],
    };

    /// <summary>Reads the project references of every project file.</summary>
    /// <remarks>
    /// <para>Purpose: Reads only the <c>AgentWars.*</c> folders of the root, so a second checkout below the root, such as a worktree, does not count.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The project name and the sorted names of the projects it references.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Dictionary<string, string[]> Actual() =>
        Directory.EnumerateDirectories(RepositoryFiles.Root(), "AgentWars.*")
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.csproj"))
            .ToDictionary(
                path => Path.GetFileNameWithoutExtension(path),
                path => XDocument.Load(path).Descendants("ProjectReference")
                    .Select(reference => Path.GetFileNameWithoutExtension((reference.Attribute("Include")?.Value ?? string.Empty).Replace('\\', '/')))
                    .Order(StringComparer.Ordinal)
                    .ToArray(),
                StringComparer.Ordinal);

    /// <summary>Every project is in the table, and has only the listed references.</summary>
    /// <remarks>
    /// <para>Purpose: The repository check of the project graph.</para>
    /// <para>When to use: Run it after adding a project or a reference.</para>
    /// <para>Expected outcome: No project outside the table, and no reference outside its row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryProjectHasOnlyTheListedReferences()
    {
        Dictionary<string, string[]> actual = Actual();

        Assert.Equal(Allowed.Keys.Order(StringComparer.Ordinal), actual.Keys.Order(StringComparer.Ordinal));
        foreach ((string project, string[] references) in actual)
        {
            Assert.Equal(Allowed[project].Order(StringComparer.Ordinal), references);
        }
    }
}
