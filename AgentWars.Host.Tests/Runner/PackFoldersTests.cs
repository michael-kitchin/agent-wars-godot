using AgentWars.Host.Runner;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests the checks that run before a match starts.</summary>
/// <remarks>
/// <para>Purpose: Proves a missing pack folder, a seat list that is too long for the map and a joiner without packs are refused as usage errors, and that valid lines pass.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PackFoldersTests
{
    /// <summary>A line that the packs and the map allow passes the check.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the check does not refuse a good line, and that the global map takes six seats.</para>
    /// <para>When to use: Run it after a change to the check.</para>
    /// <para>Expected outcome: No exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The command line.</param>
    [Theory]
    [InlineData("local --seats human,ai,human,ai --map western_europe")]
    [InlineData("local --seats human,ai,human,ai,human,ai")]
    [InlineData("host --seats human,human --map caribbean --port 0")]
    [InlineData("join --seat 2")]
    public void GoodLinePasses(string line) => PackFolders.Check(RunnerOptions.Parse(line.Split(' ')));

    /// <summary>A line that cannot be played is refused with a format error.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the program can end with its usage line before it starts the match.</para>
    /// <para>When to use: Run it after a change to the check.</para>
    /// <para>Expected outcome: A format exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The command line.</param>
    [Theory]
    [InlineData("local --seats human,ai,human,ai,ai --map western_europe")]
    [InlineData("host --seats human,ai,human,ai,ai,ai --map caribbean --port 0")]
    [InlineData("local --data /no/such/folder/anywhere")]
    [InlineData("join --seat 2 --data /no/such/folder/anywhere")]
    public void BadLineIsRefused(string line) =>
        Assert.Throws<FormatException>(() => PackFolders.Check(RunnerOptions.Parse(line.Split(' '))));
}
