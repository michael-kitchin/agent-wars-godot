using AgentWars.Core.Bonuses;
using AgentWars.Core.Outcomes;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Settings;

namespace AgentWars.Presentation.Tests.Settings;

/// <summary>Checks the options that the Match tab of Settings shows for the match in play.</summary>
/// <remarks>
/// <para>Purpose: The tab must say what the match is played by, in the words of the new-game screen, and show nothing that the view does not carry.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each option has its label and value, and the unavailable ones carry the reference tip.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchTabModelTests
{
    /// <summary>Settings that differ from the defaults in every option.</summary>
    private static MatchSettings Odd() => new(GameSize.Large, VictorySettings.ForRequest(VictoryRule.MostCityHexesAtTurnLimit, 30), false)
    {
        Bonuses = new MatchBonuses(BonusLevel.Off, BonusLevel.High, BonusLevel.Low, BonusLevel.Off, 9),
    };

    /// <summary>Finds a row by its name.</summary>
    private static MatchTabRow Row(MatchTabModel model, string name) => model.Sections.SelectMany(section => section.Rows).Single(row => row.Name == name);

    /// <summary>Every option of the match is a row with the new-game screen words.</summary>
    /// <remarks>
    /// <para>Purpose: The tab says what the match is played by.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Size, month, rule, turn limit, bonuses and fog read as the screen words them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachOptionHasItsLabelAndValue()
    {
        MatchTabModel model = MatchTabModel.Of(Odd());

        Assert.Equal("Large", Row(model, "GameSize").Value);
        Assert.Equal("September", Row(model, "StartMonth").Value);
        Assert.Equal("Most city hexes at turn limit", Row(model, "Rule").Value);
        Assert.Equal("30 turns", Row(model, "TurnLimit").Value);
        Assert.Equal("Off", Row(model, "OriginBonus").Value);
        Assert.Equal("High", Row(model, "TerrainBonus").Value);
        Assert.Equal("Default", Row(model, "WeatherBonus").Value);
        Assert.Equal("Off", Row(model, "TechBonus").Value);
        Assert.Equal("Off", Row(model, "Fog").Value);
        Assert.True(Row(model, "Fog").IsCheck);
        Assert.Equal("Origin bonus", Row(model, "OriginBonus").Label);
    }

    /// <summary>A deathmatch reads Unlimited.</summary>
    /// <remarks>
    /// <para>Purpose: The turn limit belongs to the second rule only.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The row reads Unlimited.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADeathmatchHasNoTurnLimit()
    {
        var settings = new MatchSettings(GameSize.Medium, VictorySettings.ForRequest(VictoryRule.LastSideStanding, 30), true);

        MatchTabModel model = MatchTabModel.Of(settings);

        Assert.Equal("Deathmatch", Row(model, "Rule").Value);
        Assert.Equal("Unlimited", Row(model, "TurnLimit").Value);
        Assert.Equal("On", Row(model, "Fog").Value);
        Assert.Equal("Default", Row(model, "GameSize").Value);
    }

    /// <summary>Three options are listed with the not-available tip.</summary>
    /// <remarks>
    /// <para>Purpose: The new-game screen lists them the same way.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Their tips say so, and the others have other tips.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnavailableOptionsCarryTheReferenceTip()
    {
        MatchTabModel model = MatchTabModel.Of(Odd());

        Assert.Equal("AI-only battles is not available in this version.", Row(model, "AiOnlyBattles").Tip);
        Assert.Equal("Beat limit is not available in this version.", Row(model, "BeatLimit").Tip);
        Assert.Equal("Sight cues is not available in this version.", Row(model, "SightCues").Tip);
        Assert.DoesNotContain("not available", Row(model, "Rule").Tip, StringComparison.Ordinal);
    }

    /// <summary>No row is made for an option that a view does not hold.</summary>
    /// <remarks>
    /// <para>Purpose: A replay view fills the size, rule, limit, fog and bonuses, and never the messages or the agreements.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The rows are the same in every view and hold no message or agreement option.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTabShowsOnlyWhatTheViewCarries()
    {
        MatchTabModel model = MatchTabModel.Of(new MatchSettings(GameSize.Medium, VictorySettings.ForRequest(VictoryRule.LastSideStanding, null), true));

        string[] names = [.. model.Sections.SelectMany(section => section.Rows).Select(row => row.Name)];
        Assert.Equal(["GameSize", "StartMonth", "Rule", "TurnLimit", "AiOnlyBattles", "BeatLimit", "OriginBonus", "TechBonus", "TerrainBonus", "WeatherBonus", "Fog", "SightCues"], names);
        Assert.Equal(["FORCES", "VICTORY", "RULES", "OTHER"], model.Sections.Select(section => section.Title));
        Assert.Equal("These are the settings in force.", model.Note);
        Assert.Equal(model.Sections.SelectMany(section => section.Rows), MatchTabModel.Of(new MatchSettings(GameSize.Medium, VictorySettings.ForRequest(VictoryRule.LastSideStanding, null), true)).Sections.SelectMany(section => section.Rows));
    }
}
