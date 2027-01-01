using AgentWars.Core.Bonuses;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the tint that the season gives the light.</summary>
/// <remarks>
/// <para>Purpose: The light must follow the date and the hemisphere smoothly, and never grow dark.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeasonLightTests
{
    /// <summary>Seasonal light is on with nothing saved, and its launch option word switches it off.</summary>
    [Fact]
    public void SeasonalLightIsOnByDefaultAndCanBeSwitchedOff()
    {
        Assert.True(EffectSet.IsOn(LookEffect.Season, new HashSet<LookEffect>(), default));
        Assert.Equal([LookEffect.Season], MapLaunchOptions.Parse(["effects-off=season"]).EffectsOff);
    }

    /// <summary>The middle of each anchor month has its tint in the north.</summary>
    [Theory]
    [InlineData(0, 16, 0.90, 0.97, 1.10)]
    [InlineData(3, 15.5, 0.98, 1.03, 0.97)]
    [InlineData(6, 16, 1.06, 1.02, 0.92)]
    [InlineData(9, 16, 1.10, 0.98, 0.84)]
    public void EachAnchorMonthHasItsTint(int month, double day, double red, double green, double blue)
    {
        // April's middle lies between two days, so its share is the month's middle.
        double share = SeasonLight.YearShare(new GameDate(1, month, day == Math.Floor(day) ? (int)day : null));

        (double r, double g, double b) = SeasonLight.At(share, 50.0);

        Assert.Equal(red, r, 3);
        Assert.Equal(green, g, 3);
        Assert.Equal(blue, b, 3);
    }

    /// <summary>A date with no day counts as the middle of its month.</summary>
    [Fact]
    public void AMonthWithNoDayIsItsMiddle()
    {
        Assert.Equal(15.5 / 365.0, SeasonLight.YearShare(new GameDate(2, 0, null)), 12);
        Assert.Equal(0.5 / 365.0, SeasonLight.YearShare(new GameDate(1, 0, 1)), 12);
        Assert.Equal(SeasonLight.YearShare(new GameDate(1, 1, 28)), SeasonLight.YearShare(new GameDate(1, 1, 29)));
    }

    /// <summary>The tint moves in small steps through the year, across December and January too.</summary>
    [Fact]
    public void TheTintHasNoJumpFromDayToDay()
    {
        (double R, double G, double B) before = SeasonLight.At(364.5 / 365.0, 50.0);
        for (int day = 0; day < 365; day++)
        {
            (double R, double G, double B) now = SeasonLight.At((day + 0.5) / 365.0, 50.0);
            Assert.InRange(Math.Abs(now.R - before.R), 0.0, 0.005);
            Assert.InRange(Math.Abs(now.G - before.G), 0.0, 0.005);
            Assert.InRange(Math.Abs(now.B - before.B), 0.0, 0.005);
            before = now;
        }
    }

    /// <summary>The south in January looks as the north does in July, and the equator lies between the two.</summary>
    [Fact]
    public void TheSouthHasTheOppositeSeason()
    {
        double january = 15.5 / 365.0;
        (double R, double G, double B) south = SeasonLight.At(january, -40.0);
        (double R, double G, double B) north = SeasonLight.At(january, 40.0);
        (double R, double G, double B) summer = SeasonLight.At(january + 0.5, 40.0);
        (double R, double G, double B) equator = SeasonLight.At(january, 0.0);

        Assert.Equal(summer.R, south.R, 9);
        Assert.Equal(summer.B, south.B, 9);
        Assert.Equal((north.R + south.R) / 2.0, equator.R, 9);
        Assert.Equal((north.B + south.B) / 2.0, equator.B, 9);
    }

    /// <summary>No day at any latitude is dark or strongly colored.</summary>
    [Fact]
    public void TheLightIsNeverDark()
    {
        for (int day = 0; day < 365; day++)
        {
            for (int latitude = -90; latitude <= 90; latitude += 5)
            {
                (double r, double g, double b) = SeasonLight.At((day + 0.5) / 365.0, latitude);
                Assert.InRange(r, 0.80, 1.15);
                Assert.InRange(g, 0.80, 1.15);
                Assert.InRange(b, 0.80, 1.15);
                Assert.InRange((0.2126 * r) + (0.7152 * g) + (0.0722 * b), 0.95, 1.05);
            }
        }
    }

    /// <summary>A change of tint reaches its goal in about two seconds and not before one step.</summary>
    [Fact]
    public void AChangeFadesInAboutTwoSeconds()
    {
        (double, double, double) from = (1.0, 1.0, 1.0);
        (double, double, double) goal = (1.2, 0.8, 1.0);

        Assert.Equal(from, SeasonLight.Toward(from, goal, 0.0));
        Assert.InRange(SeasonLight.Toward(from, goal, 0.1).R, 1.001, 1.1);
        Assert.InRange(SeasonLight.Toward(from, goal, 2.0).R, 1.197, 1.2);
    }

    /// <summary>A light color takes the tint, and a channel over 1 moves into the energy.</summary>
    [Fact]
    public void AColorOverOneGivesItsExcessToTheEnergy()
    {
        var plain = SeasonLight.Lit((1.0, 0.96, 0.89), (1.0, 1.0, 1.0));
        var bright = SeasonLight.Lit((1.0, 0.5, 0.25), (1.1, 1.0, 0.8));

        Assert.Equal(((1.0, 0.96, 0.89), 1.0), plain);
        Assert.Equal(1.1, bright.Energy, 9);
        Assert.Equal(1.0, bright.Color.R, 9);
        Assert.Equal(0.5 / 1.1, bright.Color.G, 9);
    }
}
