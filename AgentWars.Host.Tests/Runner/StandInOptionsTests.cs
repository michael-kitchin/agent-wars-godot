using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Runner;

namespace AgentWars.Host.Tests.Runner;

/// <summary>The console options of the stand-in commander.</summary>
/// <remarks>
/// <para>Purpose: Proves that the options are read for the host mode only, that the key comes only from its own variable, and that a bad line is refused with a sentence that holds no key.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StandInOptionsTests
{
    private const string Key = "stand-in-key-not-real";

    private static string? Environment(string name) => name == StandInOptions.KeyVariable ? Key : null;

    private static RunnerOptions Read(string line, Func<string, string?>? environment = null) =>
        RunnerOptions.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries), environment ?? Environment);

    /// <summary>With no option there is no stand-in, and no key is read.</summary>
    [Fact]
    public void NoOptionMeansNoStandIn()
    {
        RunnerOptions options = Read("host --seats human,human");

        Assert.False(options.StandIn.UsesModel);
        Assert.Null(options.StandInKey);
    }

    /// <summary>The model, the effort, the sort and the doctrine are read, and the key comes from its own variable.</summary>
    [Fact]
    public void TheOptionsAreReadAndTheKeyComesFromItsOwnVariable()
    {
        RunnerOptions options = Read("host --seats human,human --stand-in-model openai/gpt-4o --stand-in-effort high --stand-in-sort price --stand-in-doctrine cautious");

        Assert.Equal(("openai/gpt-4o", "high", ProviderSort.Price, DoctrineChoice.Cautious), (options.StandIn.Model, options.StandIn.Effort, options.StandIn.Sort, options.StandIn.Doctrine));
        Assert.NotNull(options.StandInKey);
        Assert.NotNull(options.StandIn.SetupFor(options.StandInKey));
    }

    /// <summary>The key of the AI seats is never taken for the stand-in.</summary>
    [Fact]
    public void TheKeyOfTheAiSeatsIsNotUsed()
    {
        string? OnlyAiKey(string name) => name == RunnerOptions.KeyVariable ? "ai-key-not-real" : null;

        FormatException problem = Assert.Throws<FormatException>(() => Read("host --seats human,human --stand-in-model openai/gpt-4o", OnlyAiKey));

        Assert.Contains(StandInOptions.KeyVariable, problem.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("ai-key-not-real", problem.Message, StringComparison.Ordinal);
    }

    /// <summary>The options belong to the host mode only.</summary>
    [Theory]
    [InlineData("local --seats human,human --stand-in-model openai/gpt-4o")]
    [InlineData("join --seat 2 --stand-in-model openai/gpt-4o")]
    public void OnlyTheHostTakesThem(string line) => Assert.Throws<FormatException>(() => Read(line));

    /// <summary>An option with no model, or a value that is not offered, is refused with the stand-in's own names.</summary>
    [Theory]
    [InlineData("host --seats human,human --stand-in-effort high", "--stand-in-model")]
    [InlineData("host --seats human,human --stand-in-model openai/gpt-4o --stand-in-sort cheapest", "--stand-in-sort")]
    [InlineData("host --seats human,human --stand-in-model scripted", "--stand-in-model")]
    public void ABadLineIsRefused(string line, string named)
    {
        FormatException problem = Assert.Throws<FormatException>(() => Read(line));

        Assert.Contains(named, problem.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(Key, problem.Message, StringComparison.Ordinal);
    }

    /// <summary>A key that holds nothing is refused, and the sentence holds no key.</summary>
    [Fact]
    public void AnEmptyKeyIsRefused()
    {
        FormatException problem = Assert.Throws<FormatException>(() => Read("host --seats human,human --stand-in-model openai/gpt-4o", _ => " "));

        Assert.Contains(StandInOptions.KeyVariable, problem.Message, StringComparison.Ordinal);
    }
}
