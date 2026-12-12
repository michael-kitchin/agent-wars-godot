using System.Collections.Immutable;
using AgentWars.Guardrails.Tests.Support;

namespace AgentWars.Guardrails.Tests.Naming;

/// <summary>Runs the naming rules on every C# file of the port.</summary>
/// <remarks>
/// <para>Purpose: Fails the tests when a name breaks the contract in <c>doc/naming-conventions.md</c>, and prints every violation, so one run shows them all.</para>
/// <para>When to use: Runs with the guardrail tests.</para>
/// <para>Expected outcome: No violations. Fix a real violation by renaming. Do not add an exemption for it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RepositoryNamingTests
{
    /// <summary>Every source file follows the naming contract.</summary>
    /// <remarks>
    /// <para>Purpose: The repository check of the naming rules.</para>
    /// <para>When to use: Run it after adding or renaming a type, member or file.</para>
    /// <para>Expected outcome: An empty list of violations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EverySourceFileFollowsTheContract()
    {
        IReadOnlyList<(string Relative, string Absolute)> files = RepositoryFiles.SourceFiles();
        ImmutableArray<NamingViolation> violations =
            [.. files.SelectMany(file => NamingRules.Check(file.Relative, File.ReadAllText(file.Absolute)))];

        Assert.True(files.Count > 50, "The repository files were not found.");
        Assert.True(violations.IsEmpty, string.Join(Environment.NewLine, violations.Select(violation => violation.ToString())));
    }
}
