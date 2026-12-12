using System.Collections.Immutable;

namespace AgentWars.Guardrails.Tests.Naming;

/// <summary>Proves that each naming rule catches what it should, and passes what it should.</summary>
/// <remarks>
/// <para>Purpose: A rule that never fires would pass the repository check without protecting anything, so each rule has a small source that breaks it.</para>
/// <para>When to use: Runs with the guardrail tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class NamingRulesTests
{
    /// <summary>The path that the test sources claim to have.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the namespace and file name rules something to compare with.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A file <c>Thing.cs</c> in <c>AgentWars.Core.Seats</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Path = "AgentWars.Core/Seats/Thing.cs";

    /// <summary>Finds the rules that a source breaks.</summary>
    /// <remarks>
    /// <para>Purpose: Wraps a body in the right namespace and type, so each test states only the member.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The rule names, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The members of the type <c>Thing</c>.</param>
    private static ImmutableArray<string> Rules(string body) =>
        [.. NamingRules.Check(Path, $"namespace AgentWars.Core.Seats;\npublic class Thing\n{{\n{body}\n}}").Select(violation => violation.Rule)];

    /// <summary>A clean type has no violations.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the rules do not fire on the accepted styles.</para>
    /// <para>When to use: Run it after a change to a rule.</para>
    /// <para>Expected outcome: No violations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CleanTypePasses() => Assert.Empty(Rules(
        "private int _turnNumber;\npublic const int MaxSeats = 6;\nprivate static readonly int Limit = 1;\n"
        + "public int SeatCount { get; }\npublic void Submit(int seatId) { int count = seatId; _ = count; }\n"
        + "public System.Threading.Tasks.Task SaveAsync() => System.Threading.Tasks.Task.CompletedTask;\n"
        + "public override string ToString() => string.Empty;\nint System.IComparable.CompareTo(object? other) => 0;"));

    /// <summary>A bad casing is caught for each kind of name.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the casing rules for fields, members, parameters and locals.</para>
    /// <para>When to use: Run it after a change to a rule.</para>
    /// <para>Expected outcome: One Casing violation for each source.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The members of the type.</param>
    [Theory]
    [InlineData("private int turnNumber;")]
    [InlineData("public int seatCount { get; }")]
    [InlineData("public void submit() { }")]
    [InlineData("public void Submit(int SeatId) { }")]
    [InlineData("public void Submit() { int Count = 1; _ = Count; }")]
    [InlineData("public const int max_seats = 6;")]
    public void BadCasingIsCaught(string body) => Assert.Equal(["Casing"], Rules(body));

    /// <summary>A task method needs the Async suffix, and a test does not.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the Async rule and its test exemption.</para>
    /// <para>When to use: Run it after a change to a rule.</para>
    /// <para>Expected outcome: One Async violation for the plain method, none for the test.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TaskMethodsNeedTheAsyncSuffix()
    {
        Assert.Equal(["Async"], Rules("public System.Threading.Tasks.Task Save() => System.Threading.Tasks.Task.CompletedTask;"));
        Assert.Empty(Rules("[Fact]\npublic System.Threading.Tasks.Task Saves() => System.Threading.Tasks.Task.CompletedTask;"));
    }

    /// <summary>A banned suffix, a plan number and a bad interface name are caught.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the type rules and the numbered-name rule.</para>
    /// <para>When to use: Run it after a change to a rule.</para>
    /// <para>Expected outcome: BannedSuffix, Numbers and Interface violations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TypeRulesAreCaught()
    {
        Assert.Equal(["BannedSuffix"], Rules("public class SeatManager { }"));
        Assert.Equal(["Numbers"], Rules("public int Tool2Names;"));
        Assert.Equal(["Numbers"], Rules("public int Res4Cells;"));
        Assert.Equal(["Numbers"], Rules("private int _res1Cells;"));
        Assert.Equal(["Numbers"], Rules("public int FirstStep2;"));
        Assert.Empty(Rules("private int _scores1;"));
        Assert.Equal(["Interface"], Rules("public interface Transport { }"));
    }

    /// <summary>A namespace that differs from the folder, and a file without its type, are caught.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the namespace and file name rules, and the exemption of a file with top-level statements.</para>
    /// <para>When to use: Run it after a change to a rule.</para>
    /// <para>Expected outcome: Namespace and FileName violations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NamespaceAndFileNameAreCaught()
    {
        Assert.Equal(["Namespace"], NamingRules.Check(Path, "namespace AgentWars.Core;\npublic class Thing { }").Select(violation => violation.Rule));
        Assert.Equal(["FileName"], NamingRules.Check(Path, "namespace AgentWars.Core.Seats;\npublic class Other { }").Select(violation => violation.Rule));
        Assert.Empty(NamingRules.Check("AgentWars.Host/Program.cs", "var x = 1;\ninternal sealed class Runner { }"));
    }

    /// <summary>The line number points at the name.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that a violation names the right line.</para>
    /// <para>When to use: Run it after a change to a rule.</para>
    /// <para>Expected outcome: Line 4 for the field on the fourth line of the source.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ViolationNamesTheLine() =>
        Assert.Equal(4, NamingRules.Check(Path, "namespace AgentWars.Core.Seats;\npublic class Thing\n{\npublic int bad;\n}").Single().Line);
}
