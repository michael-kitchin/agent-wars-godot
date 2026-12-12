using System.Collections.Immutable;
using AgentWars.Guardrails.Tests.Support;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AgentWars.Guardrails.Tests.Projects;

/// <summary>Keeps the hex library behind <c>AgentWars.Core/Geometry</c>.</summary>
/// <remarks>
/// <para>Purpose: The H3 package reaches every project that references the core, so the compiler does not stop another folder from using it. This check does. Only the geometry folder may name the <c>H3</c> namespace, so a change of library touches one folder.</para>
/// <para>When to use: Runs with the guardrail tests.</para>
/// <para>Expected outcome: No file outside the folder has a <c>using</c> for <c>H3</c> or below, including global, static and alias forms, or a qualified name that starts with <c>H3.</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class GeometryLibraryTests
{
    /// <summary>The folder that may use the library.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that wraps H3.</para>
    /// <para>When to use: By the repository check.</para>
    /// <para>Expected outcome: The path with a trailing slash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string GeometryFolder = "AgentWars.Core/Geometry/";

    /// <summary>Finds the uses of the <c>H3</c> namespace in one source.</summary>
    /// <remarks>
    /// <para>Purpose: Reads names with Roslyn, so comments and text never count.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The text of each directive or name that uses the namespace.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="source">The C# source text.</param>
    internal static ImmutableArray<string> H3Uses(string source)
    {
        SyntaxNode root = CSharpSyntaxTree.ParseText(source).GetRoot();
        IEnumerable<string> usings = root.DescendantNodes().OfType<UsingDirectiveSyntax>()
            .Where(directive => directive.Name is not null && IsH3(directive.Name.ToString()))
            .Select(directive => directive.ToString());
        IEnumerable<string> qualified = root.DescendantNodes().OfType<QualifiedNameSyntax>()
            .Where(name => name.Parent is not QualifiedNameSyntax && name.Parent is not UsingDirectiveSyntax && IsH3(name.ToString()))
            .Select(name => name.ToString());
        IEnumerable<string> members = root.DescendantNodes().OfType<MemberAccessExpressionSyntax>()
            .Where(access => access.Parent is not MemberAccessExpressionSyntax && IsH3(access.ToString()))
            .Select(access => access.ToString());
        return [.. usings, .. qualified, .. members];
    }

    /// <summary>Tells whether a dotted name is the <c>H3</c> namespace or below it.</summary>
    /// <remarks>
    /// <para>Purpose: Matches <c>H3</c> and <c>H3.Model</c>, but not <c>H3Index</c> or <c>AgentWars.H3</c>.</para>
    /// <para>When to use: By <see cref="H3Uses"/>.</para>
    /// <para>Expected outcome: True for the library's namespace.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The dotted name, which may start with <c>global::</c> or hold an alias.</param>
    private static bool IsH3(string name)
    {
        string trimmed = name.Replace("global::", string.Empty, StringComparison.Ordinal);
        return trimmed == "H3" || trimmed.StartsWith("H3.", StringComparison.Ordinal);
    }

    /// <summary>No file outside the geometry folder uses the library.</summary>
    /// <remarks>
    /// <para>Purpose: The repository check of the library boundary.</para>
    /// <para>When to use: Run it after adding code that works with cells.</para>
    /// <para>Expected outcome: No file outside the folder names the <c>H3</c> namespace.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheGeometryFolderUsesTheLibrary()
    {
        IReadOnlyList<(string Relative, string Absolute)> files = RepositoryFiles.SourceFiles();
        ImmutableArray<string> breaches =
        [
            .. files.Where(file => !file.Relative.StartsWith(GeometryFolder, StringComparison.Ordinal))
                .SelectMany(file => H3Uses(File.ReadAllText(file.Absolute)).Select(use => $"{file.Relative}: {use}")),
        ];

        Assert.Contains(files, file => file.Relative.StartsWith(GeometryFolder, StringComparison.Ordinal));
        Assert.True(breaches.IsEmpty, string.Join(Environment.NewLine, breaches));
    }

    /// <summary>The check finds every form of use, and ignores comments and look-alikes.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the check fires, so it cannot pass by accident.</para>
    /// <para>When to use: Run it after a change to the check.</para>
    /// <para>Expected outcome: One use for each bad source, and none for the good one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCheckFindsEveryFormOfUse()
    {
        Assert.Single(H3Uses("using H3;"));
        Assert.Single(H3Uses("using H3.Model;"));
        Assert.Single(H3Uses("global using H3;"));
        Assert.Single(H3Uses("using static H3.Extensions.H3Extensions;"));
        Assert.Single(H3Uses("using Grid = H3.Model.H3Index;"));
        Assert.Single(H3Uses("class A { void M() { var x = H3.Extensions.H3Extensions.ToString(); } }"));
        Assert.Single(H3Uses("class A { H3.H3Index Value; }"));
        Assert.Empty(H3Uses("// using H3;\nclass A { string Text = \"H3.Model\"; H3Index Other; }\nnamespace AgentWars.Core.Geometry { }"));
        Assert.Empty(H3Uses("using AgentWars.Core.Geometry;\nclass A { }"));
    }
}
