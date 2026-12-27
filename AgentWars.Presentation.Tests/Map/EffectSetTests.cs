using System.Collections.Immutable;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Settings;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Checks the set of switched-off effects and its rows.</summary>
/// <remarks>
/// <para>Purpose: The MAP EFFECTS rows save a set of effects, and the launch option and the saved set combine in one rule.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class EffectSetTests
{
    /// <summary>The set is saved as the launch option's words and read back.</summary>
    /// <remarks>
    /// <para>Purpose: A switched-off effect must survive a restart.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The text lists the members in the order of the enum, and parsing it gives an equal set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASetIsSavedAndReadBack()
    {
        EffectSet set = EffectSet.Of([LookEffect.RouteFlow, LookEffect.Hints, LookEffect.MarkMotion]);
        Assert.Equal("hints,markmotion,routeflow", set.ToText());
        Assert.Equal(set, EffectSet.Parse(set.ToText(), out ImmutableArray<string> unknown));
        Assert.Empty(unknown);
        Assert.Equal(string.Empty, default(EffectSet).ToText());
        EffectSet weather = EffectSet.Of([LookEffect.Shimmer, LookEffect.Clouds, LookEffect.Precipitation]);
        Assert.Equal("clouds,precipitation,shimmer", weather.ToText());
        Assert.Equal(weather, EffectSet.Parse(weather.ToText(), out _));
    }

    /// <summary>A word with no row is ignored and reported.</summary>
    /// <remarks>
    /// <para>Purpose: An old or edited file must not break the settings, and the warm-up has no row.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The known words are members, and the others are returned.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownWordIsIgnored()
    {
        EffectSet set = EffectSet.Parse(" Haze, warmup,sparkle,", out ImmutableArray<string> unknown);
        Assert.Equal(EffectSet.Of([LookEffect.Haze]), set);
        Assert.Equal(["warmup", "sparkle"], unknown);
    }

    /// <summary>The launch option and the saved set both switch an effect off.</summary>
    /// <remarks>
    /// <para>Purpose: The launch option wins for the run, and the saved choice applies otherwise.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: On only when neither names the effect.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLaunchOptionAndTheSavedChoiceCombine()
    {
        IReadOnlySet<LookEffect> launch = new HashSet<LookEffect> { LookEffect.Haze };
        EffectSet saved = EffectSet.Of([LookEffect.Waves]);
        Assert.False(EffectSet.IsOn(LookEffect.Haze, launch, default));
        Assert.False(EffectSet.IsOn(LookEffect.Waves, launch, saved));
        Assert.True(EffectSet.IsOn(LookEffect.Glint, launch, saved));
        Assert.True(EffectSet.IsOn(LookEffect.Haze, new HashSet<LookEffect>(), default));
    }

    /// <summary>Preferences with the same effects off are equal.</summary>
    /// <remarks>
    /// <para>Purpose: An unchanged set must raise no repaint, so equality compares the members.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Equal for equal members, and different for another member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PreferencesCompareTheirEffectsByMembers()
    {
        var one = new ClientPreferences { EffectsOff = EffectSet.Of([LookEffect.Hints, LookEffect.Haze]) };
        var same = new ClientPreferences { EffectsOff = EffectSet.Of([LookEffect.Haze, LookEffect.Hints]) };
        Assert.Equal(one, same);
        Assert.NotEqual(one, one with { EffectsOff = EffectSet.Of([LookEffect.Hints]) });
        Assert.Equal(default, new ClientPreferences().EffectsOff);
    }

    /// <summary>Every effect but the warm-up has a row with a label and a tip.</summary>
    /// <remarks>
    /// <para>Purpose: Fifteen rows, in the enum's order, with words the player can read.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The rows list every effect once except the warm-up, and the moving ones say that Reduce motion stops them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryLookHasARow()
    {
        Assert.Equal(Enum.GetValues<LookEffect>().Where(effect => effect != LookEffect.Warmup), EffectRows.All.Select(row => row.Effect));
        Assert.All(EffectRows.All, row =>
        {
            Assert.False(string.IsNullOrWhiteSpace(row.Label));
            Assert.EndsWith(".", row.Tip, StringComparison.Ordinal);
        });
        Assert.All(EffectRows.All.Where(row => row.Effect is LookEffect.MarkMotion or LookEffect.RouteFlow), row => Assert.Contains("Reduce motion", row.Tip, StringComparison.Ordinal));
    }

    /// <summary>Every effect fits the set's bit mask.</summary>
    [Fact]
    public void EveryEffectFitsTheMask() => Assert.True(Enum.GetValues<LookEffect>().Max(effect => (int)effect) < 31);
}
