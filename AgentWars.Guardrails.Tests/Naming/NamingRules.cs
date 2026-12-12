using System.Collections.Immutable;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AgentWars.Guardrails.Tests.Naming;

/// <summary>Checks the C# source against the naming contract in <c>doc/naming-conventions.md</c>.</summary>
/// <remarks>
/// <para>Purpose: Turns the contract into a check, so that a wrong name fails the build's tests instead of waiting for a reviewer. It reads C# syntax with Roslyn, so comments and text never count.</para>
/// <para>When to use: Call <see cref="Check"/> with one file's path and text. The repository test runs it on every file, and the unit tests run it on small sources.</para>
/// <para>Expected outcome: The violations of the file, in source order. Members marked <c>override</c> and explicit interface implementations are exempt, because their names come from elsewhere.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class NamingRules
{
    /// <summary>The rule for a namespace that differs from its folder path.</summary>
    /// <remarks>
    /// <para>Purpose: Names the rule in a violation.</para>
    /// <para>When to use: By the rules and the exemptions.</para>
    /// <para>Expected outcome: The text <c>Namespace</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal const string NamespaceRule = "Namespace";

    /// <summary>The rule for a file that has no type of its own name.</summary>
    /// <remarks>
    /// <para>Purpose: Names the rule in a violation.</para>
    /// <para>When to use: By the rules and the exemptions.</para>
    /// <para>Expected outcome: The text <c>FileName</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal const string FileNameRule = "FileName";

    /// <summary>The suffixes that no type may end in.</summary>
    /// <remarks>
    /// <para>Purpose: Name a type after what it does or holds, not a vague role.</para>
    /// <para>When to use: By the walker.</para>
    /// <para>Expected outcome: Six suffixes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly ImmutableArray<string> BannedSuffixes = ["Utils", "Impl", "Manager", "Service", "Processor", "Controller"];

    /// <summary>The files that are exempt from some rules, and why.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every exemption in one commented place. A real violation is fixed by renaming, never added here.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: <c>AgentWars.Host/Program.cs</c> has top-level statements, so it has no namespace and no type named after the file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableDictionary<string, ImmutableArray<string>> Exemptions =
        ImmutableDictionary<string, ImmutableArray<string>>.Empty
            .Add("AgentWars.Host/Program.cs", [NamespaceRule, FileNameRule]);

    /// <summary>Matches a PascalCase name with digits and no underscore.</summary>
    /// <remarks>
    /// <para>Purpose: The casing of types, methods, properties, events, enum members, constants and public fields.</para>
    /// <para>When to use: By the walker.</para>
    /// <para>Expected outcome: A match for <c>HexCell</c> and <c>H3Index</c>, none for <c>hexCell</c> or <c>Hex_Cell</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("^[A-Z][A-Za-z0-9]*$")]
    internal static partial Regex PascalCase();

    /// <summary>Matches a camelCase name with digits and no underscore.</summary>
    /// <remarks>
    /// <para>Purpose: The casing of parameters and locals.</para>
    /// <para>When to use: By the walker.</para>
    /// <para>Expected outcome: A match for <c>seatId</c>, none for <c>SeatId</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("^[a-z][A-Za-z0-9]*$")]
    internal static partial Regex CamelCase();

    /// <summary>Matches a private field name, <c>_camelCase</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The casing of private instance fields.</para>
    /// <para>When to use: By the walker.</para>
    /// <para>Expected outcome: A match for <c>_turnNumber</c>, none for <c>turnNumber</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("^_[a-z][A-Za-z0-9]*$")]
    internal static partial Regex UnderscoreCamelCase();

    /// <summary>Matches a name that carries a plan number or a map layer number.</summary>
    /// <remarks>
    /// <para>Purpose: Identifiers say strategic or tactical, never <c>Res1</c> or <c>Res4</c>, and never <c>Phase</c>, <c>Step</c>, <c>Tool</c> or <c>Milestone</c> followed by a digit.</para>
    /// <para>When to use: By the walker.</para>
    /// <para>Expected outcome: A match for <c>Tool2Names</c>, <c>Res4Cells</c> and <c>res1Cells</c>, where the word starts the name or a capital starts it. None for <c>scores1</c>, which only ends in the letters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex("(Tool|Milestone|Phase|Step)[0-9]|Res[14]|(?<![A-Za-z])((tool|milestone|phase|step)[0-9]|res[14])")]
    internal static partial Regex NumberedName();

    /// <summary>Finds the violations in one file.</summary>
    /// <remarks>
    /// <para>Purpose: Applies every rule of the contract to one file.</para>
    /// <para>When to use: For each source file, and for the test sources of each rule.</para>
    /// <para>Expected outcome: The violations in source order, or an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="relativePath">The path relative to the repository root, with forward slashes.</param>
    /// <param name="source">The text of the file.</param>
    public static ImmutableArray<NamingViolation> Check(string relativePath, string source)
    {
        SyntaxNode root = CSharpSyntaxTree.ParseText(source).GetRoot();
        ImmutableArray<string> skipped = Exemptions.GetValueOrDefault(relativePath, []);
        var walker = new NamingWalker(relativePath);
        walker.Visit(root);
        return [.. walker.Violations.Where(violation => !skipped.Contains(violation.Rule, StringComparer.Ordinal)).OrderBy(violation => violation.Line)];
    }
}
