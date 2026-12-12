namespace AgentWars.Guardrails.Tests.Naming;

/// <summary>One name that breaks the naming contract.</summary>
/// <remarks>
/// <para>Purpose: Tells a developer which file, line, rule and name to fix.</para>
/// <para>When to use: Returned by <see cref="NamingRules.Check"/>.</para>
/// <para>Expected outcome: Prints as <c>file:line rule name</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="File">The path of the file, relative to the repository root.</param>
/// <param name="Line">The line number, from 1.</param>
/// <param name="Rule">The rule that the name breaks.</param>
/// <param name="Name">The name, or a description of what is wrong.</param>
public sealed record NamingViolation(string File, int Line, string Rule, string Name)
{
    /// <summary>Prints the violation on one line.</summary>
    /// <returns>The file, line, rule and name.</returns>
    public override string ToString() => $"{File}:{Line} {Rule} {Name}";
}
