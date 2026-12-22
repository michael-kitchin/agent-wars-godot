using AgentWars.Core.Seats;
using AgentWars.Host.Runner;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests the options of a load on the command line.</summary>
/// <remarks>
/// <para>Purpose: Proves which options go beside <c>--load</c>, which are refused and why, and that no key is read while the command line is parsed.</para>
/// <para>When to use: Run it after a change to the load options.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LoadOptionsTests
{
    /// <summary>Fails the test when the environment is read for a key, because reading the options of a load needs no key. The host mode may ask for the match password, which is no key and is not set here.</summary>
    private static string? NoEnvironment(string name) => name == "AGENT_WARS_MATCH_PASSWORD" ? null : throw new InvalidOperationException($"{name} was read.");

    /// <summary>The allowed options are read, and no key is read.</summary>
    /// <remarks>
    /// <para>Purpose: A load reads its key only after the file says which seats a model leads.</para>
    /// <para>When to use: Run it after a change to the parsing.</para>
    /// <para>Expected outcome: The load is set with its seat lists and the model options are kept uncounted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheAllowedOptionsAreReadAndNoKeyIsRead()
    {
        RunnerOptions options = RunnerOptions.Parse(["local", "--load", "a.sqlite", "--turns", "2", "--ai-seats", "2,3", "--human-seats", "1", "--ai-models", "a/b,scripted,c/d,e/f", "--consult", "every-turn"], NoEnvironment);

        Assert.Equal("a.sqlite", options.Load!.File);
        Assert.Equal([new SeatId(2), new SeatId(3)], options.Load.AiSeats);
        Assert.Equal([new SeatId(1)], options.Load.HumanSeats);
        Assert.Equal("a/b,scripted,c/d,e/f", options.Load.ModelValues["--ai-models"]);
        Assert.Equal(2, options.Turns);
        Assert.Empty(options.Seats);
        Assert.Null(options.AiKey);
    }

    /// <summary>Every option that the file already holds is refused with its name.</summary>
    /// <remarks>
    /// <para>Purpose: Proves each refused option gives a sentence that names it.</para>
    /// <para>When to use: Run it after a change to the parsing.</para>
    /// <para>Expected outcome: A <see cref="FormatException"/> that names the option.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The option.</param>
    /// <param name="value">A value that the option would accept.</param>
    [Theory]
    [InlineData("--seats", "human,ai")]
    [InlineData("--map", "global")]
    [InlineData("--seed", "3")]
    [InlineData("--ai-doctrines", "balanced")]
    [InlineData("--ai-messages", "on")]
    [InlineData("--agreements", "limited")]
    [InlineData("--knocked-out-messages", "off")]
    [InlineData("--reveal-direct", "off")]
    [InlineData("--ai-only-battles", "none")]
    [InlineData("--beat-limit", "30")]
    [InlineData("--battles", "off")]
    public void AnOptionThatTheFileHoldsIsRefused(string name, string value)
    {
        FormatException refused = Assert.Throws<FormatException>(() => RunnerOptions.Parse(["local", "--load", "a.sqlite", name, value], NoEnvironment));

        Assert.Contains(name, refused.Message, StringComparison.Ordinal);
        Assert.Contains("--load", refused.Message, StringComparison.Ordinal);
    }

    /// <summary>The seat options need a load, and their lists are checked.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the refusals of the seat lists.</para>
    /// <para>When to use: Run it after a change to the parsing.</para>
    /// <para>Expected outcome: A <see cref="FormatException"/> for each bad list, for a seat in both lists and for a seat option without <c>--load</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSeatListsAreChecked()
    {
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["local", "--ai-seats", "2"], NoEnvironment));
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["local", "--human-seats", "2"], NoEnvironment));
        foreach (string bad in new[] { "0", "7", "a", "2,2", "", "2,,3" })
        {
            Assert.Throws<FormatException>(() => RunnerOptions.Parse(["local", "--load", "a.sqlite", "--ai-seats", bad], NoEnvironment));
        }

        FormatException both = Assert.Throws<FormatException>(() => RunnerOptions.Parse(["local", "--load", "a.sqlite", "--ai-seats", "2", "--human-seats", "2"], NoEnvironment));
        Assert.Contains("seat2", both.Message, StringComparison.Ordinal);
    }

    /// <summary>The join mode takes no load, and the host mode does.</summary>
    /// <remarks>
    /// <para>Purpose: Proves which modes take <c>--load</c>.</para>
    /// <para>When to use: Run it after a change to the parsing.</para>
    /// <para>Expected outcome: The host mode reads it with its port, and the join mode refuses it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHostModeTakesALoadAndTheJoinModeDoesNot()
    {
        RunnerOptions host = RunnerOptions.Parse(["host", "--load", "a.sqlite", "--port", "0"], NoEnvironment);

        Assert.NotNull(host.Load);
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["join", "--seat", "2", "--load", "a.sqlite"], NoEnvironment));
    }
}
