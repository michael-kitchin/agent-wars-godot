using System.Collections.Immutable;
using AgentWars.Guardrails.Tests.Support;

namespace AgentWars.Guardrails.Tests.Notices;

/// <summary>Checks <c>THIRD-PARTY-NOTICES.md</c> against what ships and the credits that data requires.</summary>
/// <remarks>
/// <para>Purpose: The notices file is written by hand, so a dropped section or an old version would ship unseen. A vendored file or a new dataset needs an entry in <see cref="Credits"/>, and so does a license sentence that the file must keep. The vendored files are the six Noto Sans fonts of the place names.</para>
/// <para>When to use: Runs with the guardrail tests, after the projects are built.</para>
/// <para>Expected outcome: Each shipped package has a section with its version and the word <c>Copyright</c>, and each credit is in its own section.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class NoticesTests
{
    /// <summary>The credits that the file must hold, by heading.</summary>
    /// <remarks>
    /// <para>Purpose: Dataset credits and the license sentences of the data-generation tools.</para>
    /// <para>When to use: By the checks. Add a row for a new dataset or a vendored file.</para>
    /// <para>Expected outcome: Eleven headings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly (string Heading, string[] Snippets)[] Credits =
    [
        ("Natural Earth", ["Made with Natural Earth."]),
        ("GMTED2010", ["courtesy of the U.S. Geological Survey"]),
        ("EarthEnv Consensus Land Cover", ["Creative Commons Attribution-NonCommercial 4.0 International License", "https://www.earthenv.org/landcover"]),
        ("EarthEnv Topography", ["10.1038/sdata.2018.40"]),
        ("CHELSA", ["Creative Commons Zero 1.0 (CC0 1.0)"]),
        ("country-flags", ["no LICENSE file", "c09927e63705529bbf59ca6684cd9b23225dddad"]),
        ("iso3166-flags", ["Copyright (c) 2021 AJ McKenna"]),
        ("Bootstrap Icons", ["Copyright (c) 2019-2024 The Bootstrap Authors", "airplane-fill"]),
        ("Material Symbols", ["Copyright Google LLC", "Apache-2.0"]),
        ("Noto Sans", ["Copyright 2022 The Noto Project Authors", "SIL Open Font License, Version 1.1"]),
        (
            "Data-generation tools",
            [
                "psycopg is LGPL-3.0-only.",
                "rasterio is BSD-3-Clause.",
                "Python package h3 is Apache-2.0.",
                "shapely is BSD-3-Clause.",
                "fiona is BSD 3-Clause.",
                "pyproj is MIT.",
                "PostgreSQL is under the PostgreSQL License.",
                "PostGIS is GPL-2.0-or-later.",
            ]
        ),
    ];

    /// <summary>Lists what is missing from a notices text.</summary>
    /// <remarks>
    /// <para>Purpose: The check itself, apart from the repository, so that it can be tested.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: One line for each missing section, version, copyright line or credit. An empty list means the text is complete.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The notices markdown.</param>
    /// <param name="packages">The shipped packages.</param>
    internal static ImmutableArray<string> Gaps(string text, IEnumerable<(string Name, string Version)> packages)
    {
        ImmutableDictionary<string, string> sections = NoticesFile.Parse(text);
        List<string> gaps = [];
        foreach ((string name, string version) in packages)
        {
            if (!sections.TryGetValue(name, out string? body))
            {
                gaps.Add($"No section for package {name}.");
                continue;
            }

            if (!body.Contains(version, StringComparison.Ordinal))
            {
                gaps.Add($"Section {name} does not name version {version}.");
            }

            if (!body.Contains("Copyright", StringComparison.Ordinal))
            {
                gaps.Add($"Section {name} has no copyright line.");
            }
        }

        foreach ((string heading, string[] snippets) in Credits)
        {
            sections.TryGetValue(heading, out string? body);
            gaps.AddRange(snippets.Where(snippet => body is null || !body.Contains(snippet, StringComparison.Ordinal))
                .Select(snippet => $"Section {heading} lacks: {snippet}"));
        }

        return [.. gaps];
    }

    /// <summary>Builds a notices text that holds every credit.</summary>
    /// <remarks>
    /// <para>Purpose: A complete text for the tests of the check itself.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The credit sections, and one section for the package <c>Example</c> at version 1.2.3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exampleVersion">The version the <c>Example</c> section names.</param>
    private static string CompleteText(string exampleVersion) =>
        string.Join('\n', Credits.Select(credit => $"## {credit.Heading}\n\n{string.Join('\n', credit.Snippets)}\n"))
        + $"\n## Example\n\nVersion {exampleVersion}. Copyright (c) Someone.\n";

    /// <summary>The notices file covers every shipped package and every credit.</summary>
    /// <remarks>
    /// <para>Purpose: The repository check of the notices.</para>
    /// <para>When to use: Run it after adding a package, a vendored file or a dataset. Build first, so that the assets files exist.</para>
    /// <para>Expected outcome: No gaps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <summary>Every dataset of the notices file has a credit line in the About tab's source.</summary>
    /// <remarks>
    /// <para>Purpose: The title footer points to the map data credits in Settings, About, so a dataset added to the notices must be added there too.</para>
    /// <para>When to use: Runs with the guardrail tests.</para>
    /// <para>Expected outcome: <c>AboutTexts.cs</c> holds an entry named by each dataset heading.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryDatasetHasACreditInTheAboutTab()
    {
        string about = File.ReadAllText(Path.Combine(RepositoryFiles.Root(), "AgentWars.Presentation", "Settings", "AboutTexts.cs"));
        string[] datasets = [.. Credits.Take(7).Select(credit => credit.Heading)];

        string[] missing = [.. datasets.Where(name => !about.Contains($"new(\"{name}\"", StringComparison.Ordinal))];

        Assert.Empty(missing);
    }

    [Fact]
    public void NoticesCoverWhatShips()
    {
        ImmutableArray<(string Name, string Version)> packages = ShippedPackages.Find();
        string text = File.ReadAllText(Path.Combine(RepositoryFiles.Root(), "THIRD-PARTY-NOTICES.md"));

        Assert.Contains(packages, package => package.Name == "pocketken.H3");
        Assert.Contains(packages, package => package.Name == "GodotSharp");
        Assert.True(Gaps(text, packages).IsEmpty, string.Join(Environment.NewLine, Gaps(text, packages)));
    }

    /// <summary>A complete text passes, a missing section fails, and an old version fails.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the check fires, so it cannot pass by accident.</para>
    /// <para>When to use: Run it after a change to the check.</para>
    /// <para>Expected outcome: No gaps, then a gap for each fault.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCheckFindsMissingSectionsAndOldVersions()
    {
        (string, string)[] shipped = [("Example", "1.2.3")];

        Assert.Empty(Gaps(CompleteText("1.2.3"), shipped));
        Assert.Single(Gaps(CompleteText("1.2.3"), [("Other", "1.0.0")]));
        Assert.Single(Gaps(CompleteText("1.0.0"), shipped));
        Assert.Single(Gaps(CompleteText("1.2.3").Replace("Copyright (c) Someone", "Notice", StringComparison.Ordinal), shipped));
        Assert.NotEmpty(Gaps(CompleteText("1.2.3").Replace("Made with Natural Earth.", "Natural", StringComparison.Ordinal), shipped));
    }

    /// <summary>A heading inside a code fence does not start a section.</summary>
    /// <remarks>
    /// <para>Purpose: License texts hold their own <c>##</c> lines.</para>
    /// <para>When to use: Run it after a change to the parser.</para>
    /// <para>Expected outcome: The fenced line stays in the body of the section that holds it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FencedHeadingsAreNotSections()
    {
        ImmutableDictionary<string, string> sections = NoticesFile.Parse("## A\n```text\n## B\n```\n## C\nbody");

        Assert.Equal(["A", "C"], sections.Keys.Order(StringComparer.Ordinal));
        Assert.Contains("## B", sections["A"], StringComparison.Ordinal);
    }
}
