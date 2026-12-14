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
    /// <summary>A key that is not real.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the tests supply a key through the environment and check that it never shows.</para>
    /// <para>When to use: As the value the fake environment returns.</para>
    /// <para>Expected outcome: The string <c>test-key-not-real</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string FakeKey = "test-key-not-real";

    /// <summary>A fake environment that holds only the key.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests from reading the real environment.</para>
    /// <para>When to use: Passed to the option parser when a test wants the key to be present.</para>
    /// <para>Expected outcome: The fake key for the key variable, and none for any other name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name of the environment variable.</param>
    private static string? Environment(string name) => name == RunnerOptions.KeyVariable ? FakeKey : null;

    /// <summary>A fake environment that holds nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Shows that the parser asks for no key when no model is named.</para>
    /// <para>When to use: Passed to the option parser when a test wants no key.</para>
    /// <para>Expected outcome: Always none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name of the environment variable.</param>
    private static string? NoEnvironment(string name) => null;

    /// <summary>A line with no model options leaves every AI seat scripted.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the default: no model, no key, and consultations on events.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No seat uses a model, the key is none, and the consult mode is events.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADefaultLineKeepsEverySeatScriptedAndReadsNoKey()
    {
        RunnerOptions options = RunnerOptions.Parse(["local", "--seats", "human,ai,ai"], NoEnvironment);

        Assert.False(options.Ai.UsesModel);
        Assert.Null(options.AiKey);
        Assert.Equal(ConsultMode.Events, options.Ai.Consult);
    }

    /// <summary>A single value applies to every AI seat, and a list fills the seats in order.</summary>
    /// <remarks>
    /// <para>Purpose: Guards how the model, effort, sort, doctrine and consult options spread over the AI seats, and that the keyed model reads the key.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The seats get their models, efforts, sorts and doctrines in order, with a scripted seat for the word scripted, the consult mode is every turn, and a key is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Each bad option value is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the checks of the option parser: too many models, an unknown effort, sort, doctrine or consult mode.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The parser throws a format exception for each case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The option to give.</param>
    /// <param name="value">The bad value of that option.</param>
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

    /// <summary>A named model needs a key, and the refusal names the variable and not a key.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a missing, empty or blank key stops the start with an explanation.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The parser throws a format exception whose message names the key variable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">What the environment returns for the key: none, empty or blank.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ANamedModelWithoutAKeyIsRejectedWithoutShowingAKey(string? value)
    {
        FormatException problem = Assert.Throws<FormatException>(() => RunnerOptions.Parse(["local", "--seats", "human,ai", "--ai-models", "a/b"], name => value));

        Assert.Contains(RunnerOptions.KeyVariable, problem.Message, StringComparison.Ordinal);
    }

    /// <summary>The text of the options does not hold the key.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that logging the options cannot leak the key.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The options' <c>ToString</c> does not contain the key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKeyIsNeverShownByTheOptions()
    {
        RunnerOptions options = RunnerOptions.Parse(["local", "--seats", "human,ai", "--ai-models", "a/b"], Environment);

        Assert.DoesNotContain(FakeKey, options.ToString(), StringComparison.Ordinal);
    }

    /// <summary>A joining process refuses model options.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that only a host or a local match leads seats with models.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The parser throws a format exception for a join line with <c>--ai-models</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AJoinerTakesNoModelOptions()
    {
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["join", "--seat", "2", "--ai-models", "a/b"], Environment));
    }
}
