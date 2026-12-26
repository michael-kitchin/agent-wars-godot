using AgentWars.Core.Battles;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the launch options for AI-only battles.</summary>
/// <remarks>
/// <para>Purpose: Proves each mode and limit, every bad value and every clash, read through <see cref="MapLaunchOptions.Parse"/>.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleLaunchOptionsTests
{
    /// <summary>Gives the arguments of a match that an observer watches, with the extra ones.</summary>
    /// <param name="extra">The extra arguments.</param>
    private static MapLaunchOptions Parse(params string[] extra) =>
        MapLaunchOptions.Parse(["match=western_europe", "sides=3", "observe=on", .. extra]);

    /// <summary>No battle option leaves the battles off.</summary>
    /// <remarks>
    /// <para>Purpose: An ordinary launch plays as it always did.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The mode is none, the limit is the default, and there is no problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithNoOptionTheBattlesAreOff()
    {
        MapLaunchOptions options = Parse();
        Assert.Equal((AiOnlyBattles.None, AiOnlyBeatLimit.DefaultLimit), (options.Battles.Mode, options.Battles.BeatLimit));
        Assert.Empty(options.Problems);
    }

    /// <summary>Every mode is read.</summary>
    /// <remarks>
    /// <para>Purpose: The values equal the console's.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The mode, with the default limit and no problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The value.</param>
    /// <param name="expected">The mode.</param>
    [Theory]
    [InlineData("balanced", AiOnlyBattles.Balanced)]
    [InlineData("unbalanced", AiOnlyBattles.Unbalanced)]
    [InlineData("random", AiOnlyBattles.Random)]
    [InlineData("none", AiOnlyBattles.None)]
    public void EveryModeIsRead(string text, AiOnlyBattles expected)
    {
        MapLaunchOptions options = Parse("ai-only-battles=" + text);
        Assert.Equal((expected, AiOnlyBeatLimit.DefaultLimit), (options.Battles.Mode, options.Battles.BeatLimit));
        Assert.Empty(options.Problems);
    }

    /// <summary>Every limit is read.</summary>
    /// <remarks>
    /// <para>Purpose: The limits are those of the console, and unlimited is a null limit.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The limit and no problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The value.</param>
    /// <param name="expected">The limit.</param>
    [Theory]
    [InlineData("20", 20)]
    [InlineData("30", 30)]
    [InlineData("40", 40)]
    [InlineData("50", 50)]
    [InlineData("100", 100)]
    [InlineData("unlimited", null)]
    public void EveryLimitIsRead(string text, int? expected)
    {
        MapLaunchOptions options = Parse("ai-only-battles=balanced", "beat-limit=" + text);
        Assert.Equal((AiOnlyBattles.Balanced, expected), (options.Battles.Mode, options.Battles.BeatLimit));
        Assert.Empty(options.Problems);
    }

    /// <summary>A bad value is a problem and is ignored.</summary>
    /// <remarks>
    /// <para>Purpose: The console's reading hides bad values, so the text is checked first.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: One problem that names the option, and the default stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="argument">The argument.</param>
    [Theory]
    [InlineData("ai-only-battles=default")]
    [InlineData("ai-only-battles=")]
    [InlineData("ai-only-battles=BALANCED")]
    [InlineData("beat-limit=25")]
    [InlineData("beat-limit=-1")]
    [InlineData("beat-limit=")]
    public void ABadValueIsAProblemAndIsIgnored(string argument)
    {
        MapLaunchOptions options = Parse("ai-only-battles=balanced", argument);
        Assert.Single(options.Problems);
        Assert.Contains(argument.Split('=')[0], options.Problems[0], StringComparison.Ordinal);
        Assert.Equal(AiOnlyBeatLimit.DefaultLimit, options.Battles.BeatLimit);
    }

    /// <summary>A limit without a mode is ignored.</summary>
    /// <remarks>
    /// <para>Purpose: A limit has nothing to limit while the mode is none.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: A problem, and the default limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mode">The extra mode argument, or an empty text.</param>
    [Theory]
    [InlineData("")]
    [InlineData("ai-only-battles=none")]
    public void ALimitWithoutAModeIsIgnored(string mode)
    {
        MapLaunchOptions options = mode.Length == 0 ? Parse("beat-limit=20") : Parse(mode, "beat-limit=20");
        Assert.Single(options.Problems);
        Assert.Equal((AiOnlyBattles.None, AiOnlyBeatLimit.DefaultLimit), (options.Battles.Mode, options.Battles.BeatLimit));
    }

    /// <summary>Both options need a match.</summary>
    /// <remarks>
    /// <para>Purpose: The New game button resets the options of the new-game screen, so they apply only to the match that <c>match=</c> starts.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: A problem, and no mode.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheModeNeedsAMatch()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["observe=on", "ai-only-battles=balanced"]);
        Assert.Single(options.Problems);
        Assert.Equal(AiOnlyBattles.None, options.Battles.Mode);
    }

    /// <summary>The mode needs an observer.</summary>
    /// <remarks>
    /// <para>Purpose: Only an observer answers a battle between AI seats, so a match with a human seat would stop.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: A problem, and no mode.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheModeNeedsAnObserver()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["match=western_europe", "ai-only-battles=balanced"]);
        Assert.Single(options.Problems);
        Assert.Equal(AiOnlyBattles.None, options.Battles.Mode);
    }

    /// <summary>The mode clashes with measure and with recording.</summary>
    /// <remarks>
    /// <para>Purpose: A battle would cover the views that are measured, and a recording is opened and not played.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: A problem, and no mode. The other options still read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="clash">The clashing argument.</param>
    [Theory]
    [InlineData("measure=m.json")]
    [InlineData("recording=r.agentwars")]
    [InlineData("load=saved.db")]
    public void TheModeClashes(string clash)
    {
        MapLaunchOptions options = Parse("ai-only-battles=balanced", clash);
        Assert.Contains(options.Problems, problem => problem.Contains("ai-only-battles", StringComparison.Ordinal));
        Assert.Equal(AiOnlyBattles.None, options.Battles.Mode);
    }

    /// <summary>A launch match with a mode reaches the lobby model.</summary>
    /// <remarks>
    /// <para>Purpose: The options reach the match settings only through the lobby model of <c>match=</c>.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The match settings carry the mode, the limit and no battles with humans.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheModeReachesTheMatchSettings()
    {
        var model = AgentWars.Presentation.Lobby.LobbyModel.Create([], "x");
        MapLaunchOptions on = Parse("ai-only-battles=unbalanced", "beat-limit=unlimited");
        BattleSettings settings = on.Battles.Applied(model).Options.ToMatchSettings(true).Battles;
        Assert.Equal(new BattleSettings(AiOnlyBattles.Unbalanced, null, HumanBattles.Off), settings);
    }

    /// <summary>A launch match has AI-only battles only when the launch names a mode.</summary>
    /// <remarks>
    /// <para>Purpose: The new-game screen starts with them on, and an unattended run that starts with <c>match=</c> must not.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: None with no mode or with none, and the named mode otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="argument">The mode argument, or an empty text.</param>
    /// <param name="expected">The mode of the model.</param>
    [Theory]
    [InlineData("", AiOnlyBattles.None)]
    [InlineData("ai-only-battles=none", AiOnlyBattles.None)]
    [InlineData("ai-only-battles=balanced", AiOnlyBattles.Balanced)]
    public void ALaunchMatchHasTheModeThatTheLaunchNames(string argument, AiOnlyBattles expected)
    {
        LobbyModel model = LobbyModel.Create([], "x");
        Assert.Equal(AiOnlyBattles.Balanced, model.Options.AiOnlyBattles);

        MapLaunchOptions options = argument.Length == 0 ? Parse() : Parse(argument);

        Assert.Equal(expected, options.Battles.Applied(model).Options.AiOnlyBattles);
    }

    private static LobbyOptions Humans(params string[] arguments) =>
        MapLaunchOptions.Parse(arguments).Battles.Applied(LobbyModel.Create([], "x")).Options;

    /// <summary>The battles option reads on and off, and an unknown value is a problem.</summary>
    /// <remarks>
    /// <para>Purpose: Unattended runs switch the list off with <c>battles=off</c>.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: On and off reach the lobby options, and an unknown value is ignored with its text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBattlesOptionReadsOnAndOff()
    {
        Assert.Equal(HumanBattles.Off, Humans("match=western_europe", "battles=off").WithHumans);
        Assert.Equal(HumanBattles.HumanAgainstAi, Humans("match=western_europe", "battles=on").WithHumans);
        MapLaunchOptions bad = MapLaunchOptions.Parse(["match=western_europe", "battles=x"]);
        Assert.Equal(["Bad option 'battles=x'. Use on or off. It is ignored."], bad.Problems);
        Assert.Null(bad.Battles.Humans);
    }

    /// <summary>The battles option clashes with a recording, a saved match, no match and an observer.</summary>
    /// <remarks>
    /// <para>Purpose: Each clash is a problem with its text, and the option is ignored.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: One problem that names the option, and no setting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <param name="text">The part of the problem that is expected.</param>
    [Theory]
    [InlineData("match=western_europe", "recording=r.agentwars", "It cannot be used with recording=.")]
    [InlineData("match=western_europe", "load=saved.db", "It cannot be used with load=, because a saved match keeps its own battle settings. It is ignored.")]
    [InlineData("sides=3", "observe=off", "It needs match=<map>.")]
    [InlineData("match=western_europe", "observe=on", "It cannot be used with observe=on")]
    public void TheBattlesOptionClashes(string first, string second, string text)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse([first, second, "battles=off"]);
        Assert.Contains(options.Problems, problem => problem.StartsWith("Bad option 'battles'.", StringComparison.Ordinal) && problem.Contains(text, StringComparison.Ordinal));
        Assert.Null(options.Battles.Humans);
    }

    /// <summary>Measuring always switches the list off.</summary>
    /// <remarks>
    /// <para>Purpose: A battle would cover the views that are measured. <c>battles=off</c> is allowed with measure=, <c>on</c> is a problem, and no option gives the same result.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: Off in all three cases, with a problem only for on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MeasuringSwitchesTheListOff()
    {
        MapLaunchOptions off = MapLaunchOptions.Parse(["match=western_europe", "measure=m.json", "battles=off"]);
        MapLaunchOptions on = MapLaunchOptions.Parse(["match=western_europe", "measure=m.json", "battles=on"]);
        MapLaunchOptions none = MapLaunchOptions.Parse(["match=western_europe", "measure=m.json"]);

        Assert.Empty(off.Problems);
        Assert.Single(on.Problems);
        Assert.Contains("cannot be on with measure=", on.Problems[0], StringComparison.Ordinal);
        Assert.Empty(none.Problems);
        Assert.All(new[] { off, on, none }, options => Assert.Equal(HumanBattles.Off, options.Battles.Applied(LobbyModel.Create([], "x")).Options.WithHumans));
    }

    /// <summary>A launch without the option leaves the default offer on.</summary>
    /// <remarks>
    /// <para>Purpose: A match with a human seat offers its battles unless the launch says otherwise.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithoutTheOptionTheOfferStaysOn() =>
        Assert.Equal(HumanBattles.HumanAgainstAi, Humans("match=western_europe").WithHumans);
}
