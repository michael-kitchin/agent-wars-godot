using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Runner;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests the options that name the models of the AI seats.</summary>
/// <remarks>
/// <para>Purpose: Proves the lists of models, efforts, sorts and doctrines, the consultation mode, and that the key comes only from the environment and only when a model is named.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ModelOptionsTests
{
    private const string FakeKey = "test-key-not-real";

    private static string? Environment(string name) => name == RunnerOptions.KeyVariable ? FakeKey : null;

    private static string? NoEnvironment(string name) => null;

    [Fact]
    public void ADefaultLineKeepsEverySeatScriptedAndReadsNoKey()
    {
        RunnerOptions options = RunnerOptions.Parse(["local", "--seats", "human,ai,ai"], NoEnvironment);

        Assert.False(options.Ai.UsesModel);
        Assert.Null(options.AiKey);
        Assert.Equal(ConsultMode.Events, options.Ai.Consult);
    }

    [Fact]
    public void OneEntryAppliesToEveryAiSeatAndAListFillsThemInOrder()
    {
        RunnerOptions options = RunnerOptions.Parse(["local", "--seats", "human,ai,ai", "--ai-models", "a/b,scripted", "--ai-efforts", "high", "--ai-sorts", "price,latency", "--ai-doctrines", "cautious", "--consult", "every-turn"], Environment);

        Assert.Equal(["a/b", null], options.Ai.Models);
        Assert.Equal(["high", "high"], options.Ai.Efforts);
        Assert.Equal([ProviderSort.Price, ProviderSort.Latency], options.Ai.Sorts);
        Assert.Equal([DoctrineChoice.Cautious, DoctrineChoice.Cautious], options.Ai.Doctrines);
        Assert.Equal(ConsultMode.EveryTurn, options.Ai.Consult);
        Assert.NotNull(options.AiKey);
    }

    [Theory]
    [InlineData("--ai-models", "a/b,c/d,e/f")]
    [InlineData("--ai-efforts", "loud")]
    [InlineData("--ai-sorts", "cheap")]
    [InlineData("--ai-doctrines", "reckless")]
    [InlineData("--consult", "sometimes")]
    public void ABadValueIsRejected(string name, string value)
    {
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["local", "--seats", "human,ai,ai", name, value], Environment));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ANamedModelWithoutAKeyIsRejectedWithoutShowingAKey(string? value)
    {
        FormatException problem = Assert.Throws<FormatException>(() => RunnerOptions.Parse(["local", "--seats", "human,ai", "--ai-models", "a/b"], name => value));

        Assert.Contains(RunnerOptions.KeyVariable, problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AKeyIsNeverShownByTheOptions()
    {
        RunnerOptions options = RunnerOptions.Parse(["local", "--seats", "human,ai", "--ai-models", "a/b"], Environment);

        Assert.DoesNotContain(FakeKey, options.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void AJoinerTakesNoModelOptions()
    {
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["join", "--seat", "2", "--ai-models", "a/b"], Environment));
    }
}
