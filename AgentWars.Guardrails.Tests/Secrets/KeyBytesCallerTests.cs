using System.Collections.Immutable;
using AgentWars.Guardrails.Tests.Support;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AgentWars.Guardrails.Tests.Secrets;

/// <summary>Keeps the key's bytes with the key file.</summary>
/// <remarks>
/// <para>Purpose: <c>ApiKey.EncryptWith</c> and <c>ApiKey.DecryptWith</c> are public, because the core shows its internals only to its tests, and they hand the key's bytes to whoever calls them. This check makes sure only <c>KeyFile</c> does.</para>
/// <para>When to use: Runs with the guardrail tests.</para>
/// <para>Expected outcome: No source except the key file, the key's own file and the test projects calls either method.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class KeyBytesCallerTests
{
    /// <summary>The files that may call the two methods.</summary>
    /// <remarks>
    /// <para>Purpose: The key file is the one caller, and the key's own file defines them.</para>
    /// <para>When to use: By the repository check.</para>
    /// <para>Expected outcome: Paths relative to the repository root.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] Allowed = ["AgentWars.Host/Keys/KeyFile.cs", "AgentWars.Core/ModelCalls/ApiKey.cs"];

    /// <summary>Finds the calls of the two methods in one source.</summary>
    /// <remarks>
    /// <para>Purpose: Reads names with Roslyn, so comments and text never count.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The text of each call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="source">The C# source text.</param>
    internal static ImmutableArray<string> Calls(string source) =>
    [.. CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes().OfType<MemberAccessExpressionSyntax>()
        .Where(access => access.Name.Identifier.ValueText is "EncryptWith" or "DecryptWith")
        .Select(access => access.ToString())];

    /// <summary>Checks every source of the repository.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that nothing else reaches the key's bytes.</para>
    /// <para>When to use: Runs with the guardrail tests.</para>
    /// <para>Expected outcome: No caller outside the allowed files and the test projects.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheKeyFileCallsTheKeyBytes()
    {
        string[] offenders =
        [.. RepositoryFiles.SourceFiles()
            .Where(file => !file.Relative.Split('/')[0].EndsWith(".Tests", StringComparison.Ordinal) && !Allowed.Contains(file.Relative, StringComparer.Ordinal))
            .Where(file => !Calls(File.ReadAllText(file.Absolute)).IsEmpty)
            .Select(file => file.Relative)];

        Assert.Empty(offenders);
    }

    /// <summary>Checks the check itself.</summary>
    /// <remarks>
    /// <para>Purpose: A check that finds nothing could be broken, so it must find a call in a sample.</para>
    /// <para>When to use: Runs with the guardrail tests.</para>
    /// <para>Expected outcome: Both calls are found, and a comment or a string is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCheckFindsTheCallsAndNothingElse()
    {
        const string sample = "class A { void M(ApiKey key, byte[] b) { key.EncryptWith(x => x); var k = ApiKey.DecryptWith(b, x => x); } }";
        const string quiet = "// key.EncryptWith(x)\nclass B { string s = \"key.DecryptWith(x)\"; void EncryptWith() { } }";

        Assert.Equal(2, Calls(sample).Length);
        Assert.Empty(Calls(quiet));
    }
}
