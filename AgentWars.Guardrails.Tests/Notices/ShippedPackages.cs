using System.Collections.Immutable;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AgentWars.Guardrails.Tests.Support;

namespace AgentWars.Guardrails.Tests.Notices;

/// <summary>Finds the packages that ship with the game.</summary>
/// <remarks>
/// <para>Purpose: Each shipped package needs a notice. The core, host and presentation projects report their packages, indirect ones included, in <c>obj/project.assets.json</c>. The client reports <c>GodotSharp</c> at the version of its SDK, plus its own package references.</para>
/// <para>When to use: Call <see cref="Find"/> from the notices check. A project must be built (restored) first, and the check fails when its assets file is missing.</para>
/// <para>Expected outcome: The name and version of each package, with no repeats. <c>GodotSharpEditor</c> and <c>Godot.SourceGenerators</c> do not ship.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class ShippedPackages
{
    /// <summary>The projects whose packages ship.</summary>
    /// <remarks>
    /// <para>Purpose: Test projects ship nothing, so they are left out.</para>
    /// <para>When to use: By <see cref="Find"/>.</para>
    /// <para>Expected outcome: Three projects.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] AssetProjects = ["AgentWars.Core", "AgentWars.Host", "AgentWars.Presentation"];

    /// <summary>Matches the SDK version in a project file's <c>Sdk</c> attribute.</summary>
    /// <remarks>
    /// <para>Purpose: Reads <c>4.7.2</c> out of <c>Godot.NET.Sdk/4.7.2</c>.</para>
    /// <para>When to use: By <see cref="Find"/>.</para>
    /// <para>Expected outcome: A group named <c>version</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"Godot\.NET\.Sdk/(?<version>[^\s""]+)")]
    private static partial Regex GodotSdk();

    private static string ClientProjectFile(string root) => Path.Combine(root, "AgentWars.Godot", "AgentWars.Godot.csproj");

    /// <summary>Reads the Godot SDK version of the client project.</summary>
    /// <remarks>
    /// <para>Purpose: One reading of the version for the package list and for the check of the vendored engine notices.</para>
    /// <para>When to use: From <see cref="Find"/> and from the vendored notices check.</para>
    /// <para>Expected outcome: A version such as <c>4.7.2</c>.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">The client's project file names no Godot SDK version.</exception>
    public static string GodotSdkVersion()
    {
        string clientFile = ClientProjectFile(RepositoryFiles.Root());
        Match sdk = GodotSdk().Match(File.ReadAllText(clientFile));
        return sdk.Success ? sdk.Groups["version"].Value : throw new InvalidDataException($"{clientFile} names no Godot.NET.Sdk version.");
    }

    /// <summary>Lists the shipped packages of the repository.</summary>
    /// <remarks>
    /// <para>Purpose: The input of the notices check.</para>
    /// <para>When to use: From the repository notices test.</para>
    /// <para>Expected outcome: Pairs of package name and version, in ordinal order.</para>
    /// </remarks>
    /// <exception cref="FileNotFoundException">A project has no <c>obj/project.assets.json</c>, because it was not built.</exception>
    /// <exception cref="InvalidDataException">The client's project file names no Godot SDK version.</exception>
    public static ImmutableArray<(string Name, string Version)> Find()
    {
        string root = RepositoryFiles.Root();
        HashSet<(string, string)> packages = [];
        foreach (string project in AssetProjects)
        {
            string assets = Path.Combine(root, project, "obj", "project.assets.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(assets));
            foreach (JsonProperty library in document.RootElement.GetProperty("libraries").EnumerateObject())
            {
                if (library.Value.GetProperty("type").GetString() == "package")
                {
                    string[] parts = library.Name.Split('/');
                    packages.Add((parts[0], parts[1]));
                }
            }
        }

        string clientText = File.ReadAllText(ClientProjectFile(root));
        packages.Add(("GodotSharp", GodotSdkVersion()));
        foreach (XElement reference in XDocument.Parse(clientText).Descendants("PackageReference"))
        {
            packages.Add((reference.Attribute("Include")?.Value ?? string.Empty, reference.Attribute("Version")?.Value ?? string.Empty));
        }

        return [.. packages.OrderBy(package => package.Item1, StringComparer.Ordinal)];
    }
}
