using AgentWars.Core.State;
using AgentWars.Presentation.Battles;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests the words and numbers of the battle header.</summary>
/// <remarks>
/// <para>Purpose: The status joins its pieces as the reference does, the Neutral garrison reads right, and nothing is kept from the opening, so a changed party or streak shows at once.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleHeaderModelTests
{
    private static BattleHeaderInput Input(
        int beat = 2, int? limit = 30, bool aiOnly = true, bool playing = false, int quiet = 0, bool ended = false, string date = "April, Year 1",
        bool garrison = false, string? weather = null, string? code = "E8", Owner? opposing = null, int lead = 3, int foe = 1) =>
        new() { Code = code, Caption = "Paris", Beat = beat, BeatLimit = limit, AiOnly = aiOnly, Playing = playing, QuietStreak = quiet, Ended = ended, DateText = date, GarrisonDefends = garrison, WeatherWord = weather, WeatherIcon = weather is null ? null : "rain", Lead = BattleSamples.Lead, Opposing = opposing ?? BattleSamples.Opposing, LeadName = "Gaul", OpposingName = "Rome", LeadCount = lead, OpposingCount = foe };

    /// <summary>The title names the hex or says only Battle.</summary>
    [Theory]
    [InlineData("E8", "Battle at (E8)")]
    [InlineData(null, "Battle")]
    [InlineData("", "Battle")]
    public void TheTitleNamesTheHex(string? code, string expected) =>
        Assert.Equal(expected, BattleHeaderModel.Create(Input(code: code)).Title);

    /// <summary>The countdown follows the limit and turns urgent at five.</summary>
    [Theory]
    [InlineData(24, " (6 left)", false)]
    [InlineData(25, " (5 left)", true)]
    [InlineData(30, " (0 left)", true)]
    [InlineData(31, " (0 left)", true)]
    public void TheCountdownFollowsTheLimit(int beat, string label, bool urgent)
    {
        BattleHeaderModel model = BattleHeaderModel.Create(Input(beat: beat));

        Assert.Equal(label, model.BeatsLeft);
        Assert.Equal(urgent, model.BeatsLeftUrgent);
        Assert.StartsWith($"Beat {beat} ", model.Status, StringComparison.Ordinal);
    }

    /// <summary>An unlimited or a human battle has no countdown.</summary>
    [Fact]
    public void AnUnlimitedBattleHasNoCountdown()
    {
        Assert.Null(BattleHeaderModel.Create(Input(limit: null)).BeatsLeft);
        Assert.Null(BattleHeaderModel.Create(Input(aiOnly: false)).BeatsLeft);
    }

    /// <summary>The status joins the phase, the quiet count, the date, the garrison note and the weather in order.</summary>
    [Fact]
    public void TheStatusJoinsItsPartsInOrder()
    {
        BattleHeaderModel model = BattleHeaderModel.Create(Input(beat: 4, playing: true, quiet: 2, garrison: true, weather: "Rain"));

        Assert.Equal("Beat 4 (26 left) · Tactical resolution · Holding fire (2 of 3 quiet beats) · April, Year 1 · The garrison defends in place · Rain", model.Status);
        Assert.Equal("rain", model.WeatherIcon);
        Assert.Equal("Beat 2 (28 left) · Tactical planning · April, Year 1", BattleHeaderModel.Create(Input()).Status);
        Assert.Equal("Beat 2 (28 left) · Tactical planning", BattleHeaderModel.Create(Input(date: "")).Status);
    }

    /// <summary>The weather's word is split off the end of the status, so its icon can stand before it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws the weather's icon just before its word, at the end of the status line.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The part before the icon ends in " · ", and with no weather it is the whole rest of the status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheWeatherWordIsSplitOffForItsIcon()
    {
        BattleHeaderModel rain = BattleHeaderModel.Create(Input(weather: "Rain"));
        Assert.Equal((" · Tactical planning · April, Year 1 · ", "Rain", "rain"), (rain.AfterBeforeWeather, rain.WeatherWord, rain.WeatherIcon));
        Assert.Equal(rain.AfterBeatsLeft, rain.AfterBeforeWeather + rain.WeatherWord);

        BattleHeaderModel clear = BattleHeaderModel.Create(Input());
        Assert.Equal((" · Tactical planning · April, Year 1", null, null), (clear.AfterBeforeWeather, clear.WeatherWord, clear.WeatherIcon));
    }

    /// <summary>A battle that has ended shows no quiet count.</summary>
    [Fact]
    public void AnEndedBattleShowsNoQuietCount() =>
        Assert.DoesNotContain("Holding fire", BattleHeaderModel.Create(Input(quiet: 3, ended: true)).Status, StringComparison.Ordinal);

    /// <summary>A Neutral defender reads as a garrison, and a changed streak or party shows in the next model.</summary>
    [Fact]
    public void ANeutralDefenderAndAChangedStreakShowAtOnce()
    {
        BattleHeaderModel first = BattleHeaderModel.Create(Input(quiet: 0));
        BattleHeaderModel neutral = BattleHeaderModel.Create(Input(quiet: 1, garrison: true, opposing: Owner.Neutral));

        Assert.DoesNotContain("garrison", first.Status, StringComparison.Ordinal);
        Assert.Contains("The garrison defends in place", neutral.Status, StringComparison.Ordinal);
        Assert.Contains("Holding fire (1 of 3", neutral.Status, StringComparison.Ordinal);
        Assert.Equal(Owner.Neutral, neutral.Opposing);
    }

    /// <summary>The force bar groups digits and gives the lead's share, and 0.5 for two zero counts.</summary>
    [Fact]
    public void TheForceBarGivesCountsAndShare()
    {
        BattleHeaderModel model = BattleHeaderModel.Create(Input(lead: 1234, foe: 1234));
        BattleHeaderModel empty = BattleHeaderModel.Create(Input(lead: 0, foe: 0));
        BattleHeaderModel quarter = BattleHeaderModel.Create(Input(lead: 1, foe: 3));

        Assert.Equal("1,234", model.LeadCount);
        Assert.Equal("Sub-units in battle", model.ForceCaption);
        Assert.Equal(0.5, empty.LeadShare);
        Assert.Equal(0.25, quarter.LeadShare);
    }
}
