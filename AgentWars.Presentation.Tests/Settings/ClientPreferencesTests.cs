using AgentWars.Presentation.Map;
using AgentWars.Presentation.Settings;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Settings;

/// <summary>Tests the preference values, their texts and the rotation steps.</summary>
/// <remarks>
/// <para>Purpose: Proves that every value survives text and back, that an unknown text gives the default and is reported, that the volume is clamped and that each speed gives its step.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ClientPreferencesTests
{
    /// <summary>Checks that each relief value survives its text.</summary>
    /// <remarks>
    /// <para>Purpose: The file keeps relief as a word.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: Each value comes back known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryReliefSurvivesItsText()
    {
        foreach (ReliefExaggeration value in Enum.GetValues<ReliefExaggeration>())
        {
            Assert.Equal(value, PreferenceTexts.ParseRelief(PreferenceTexts.Text(value), out bool known));
            Assert.True(known);
        }
    }

    /// <summary>Checks that each rotation speed survives its text.</summary>
    /// <remarks>
    /// <para>Purpose: The file keeps the speed as a word.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: Each value comes back known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EverySpeedSurvivesItsText()
    {
        foreach (RotationSpeed value in Enum.GetValues<RotationSpeed>())
        {
            Assert.Equal(value, PreferenceTexts.ParseSpeed(PreferenceTexts.Text(value), out bool known));
            Assert.True(known);
        }
    }

    /// <summary>Checks that each window choice survives its text.</summary>
    /// <remarks>
    /// <para>Purpose: The file keeps the window as a word.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: Each value comes back known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryWindowSurvivesItsText()
    {
        foreach (WindowChoice value in Enum.GetValues<WindowChoice>())
        {
            Assert.Equal(value, PreferenceTexts.ParseWindow(PreferenceTexts.Text(value), out bool known));
            Assert.True(known);
        }
    }

    /// <summary>Checks that an unknown text gives the default and is reported.</summary>
    /// <remarks>
    /// <para>Purpose: A damaged file must not break the client, and the caller logs it.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: The default and an unknown flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownTextGivesTheDefault()
    {
        Assert.Equal(ReliefExaggeration.Default, PreferenceTexts.ParseRelief("huge", out bool relief));
        Assert.Equal(RotationSpeed.Normal, PreferenceTexts.ParseSpeed("", out bool speed));
        Assert.Equal(WindowChoice.Windowed, PreferenceTexts.ParseWindow("Borderless", out bool window));
        Assert.False(relief);
        Assert.False(speed);
        Assert.False(window);
    }

    /// <summary>Checks the volume's clamp and the defaults.</summary>
    /// <remarks>
    /// <para>Purpose: A hand-edited file cannot set a volume outside the slider.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: 0 to 100, and the defaults of the plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void VolumeIsClampedAndDefaultsHold()
    {
        Assert.Equal(100, new ClientPreferences { Volume = 400 }.ClampedVolume);
        Assert.Equal(0, new ClientPreferences { Volume = -3 }.ClampedVolume);
        var defaults = new ClientPreferences();
        Assert.True(defaults.RotationOn);
        Assert.True(defaults.ReadyChime);
        Assert.True(defaults.EndChime);
        Assert.Equal(70, defaults.Volume);
        Assert.Equal(RotationSpeed.Normal, defaults.RotationSpeed);
    }

    /// <summary>Checks the degrees per second of each speed.</summary>
    /// <remarks>
    /// <para>Purpose: Normal is the old speed, Slow half and Fast double.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: 30, 60 and 120.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachSpeedGivesItsStep()
    {
        Assert.Equal(30.0, RotationSteps.DegreesPerSecond(RotationSpeed.Slow));
        Assert.Equal(60.0, RotationSteps.DegreesPerSecond(RotationSpeed.Normal));
        Assert.Equal(120.0, RotationSteps.DegreesPerSecond(RotationSpeed.Fast));
    }

    /// <summary>Battles are offered unless the player unticks them.</summary>
    /// <remarks>
    /// <para>Purpose: A settings file written before the tick existed reads as on, as the reference's checkbox starts.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: On by default, and off after the choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BattlesAreOfferedByDefault()
    {
        Assert.True(new ClientPreferences().OfferBattles);
        Assert.False((new ClientPreferences() with { OfferBattles = false }).OfferBattles);
    }

    /// <summary>Checks that each map palette survives its name, and that the default is the new player's choice.</summary>
    /// <remarks>
    /// <para>Purpose: The file keeps the Map palette setting as the palette's name. A file with no palette, or an unknown one, gives the default and is reported.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: Each palette comes back known, a word in another case also, and an unknown word gives the default, unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryPaletteSurvivesItsName()
    {
        foreach (MapPalette palette in MapPalettes.All)
        {
            Assert.Same(palette, PreferenceTexts.ParsePalette(palette.Name, out bool known));
            Assert.True(known);
            Assert.Same(palette, PreferenceTexts.ParsePalette(palette.Name.ToUpperInvariant(), out known));
            Assert.True(known);
        }

        Assert.Same(MapPalettes.Default, PreferenceTexts.ParsePalette("chartreuse", out bool unknown));
        Assert.False(unknown);
        Assert.Equal(MapPalettes.Default.Name, new ClientPreferences().PaletteName);
    }

    /// <summary>Whether motion is reduced follows the choice, and the system only for System.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the table of the rule.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: Reduced is always on, Full always off, System follows the system.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(MotionChoice.System, false, false)]
    [InlineData(MotionChoice.System, true, true)]
    [InlineData(MotionChoice.Reduced, false, true)]
    [InlineData(MotionChoice.Reduced, true, true)]
    [InlineData(MotionChoice.Full, false, false)]
    [InlineData(MotionChoice.Full, true, false)]
    public void ReducedMotionFollowsTheChoice(MotionChoice choice, bool systemAsks, bool expected) => Assert.Equal(expected, ReducedMotion.IsOn(choice, systemAsks));

    /// <summary>Each motion choice survives its word, and an unknown word reads as System.</summary>
    /// <remarks>
    /// <para>Purpose: The file keeps the Reduce motion setting as a word.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: Each choice comes back known, and an unknown word gives System, unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryMotionChoiceSurvivesItsWord()
    {
        foreach (MotionChoice choice in Enum.GetValues<MotionChoice>())
        {
            Assert.Equal(choice, PreferenceTexts.ParseMotion(PreferenceTexts.Text(choice), out bool known));
            Assert.True(known);
        }

        Assert.Equal(MotionChoice.System, PreferenceTexts.ParseMotion("sideways", out bool unknown));
        Assert.False(unknown);
        Assert.Equal(MotionChoice.System, new ClientPreferences().Motion);
    }
}
