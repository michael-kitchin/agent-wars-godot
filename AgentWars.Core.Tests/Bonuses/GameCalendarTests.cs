using AgentWars.Core.Bonuses;

namespace AgentWars.Core.Tests.Bonuses;

/// <summary>Checks the calendar against the cases of the reference's calendar tests.</summary>
/// <remarks>
/// <para>Purpose: The month of a turn picks the weather, so a wrong date would change every die.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The dates of <c>gameCalendar.test.ts</c>, without the text formatting.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class GameCalendarTests
{
    /// <summary>A monthly November start names January on turn 3 and returns to November a year later.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the month arithmetic of the global map.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Month 0 on turn 3, and November of year 2 and year 3 on turns 13 and 25.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMonthlyNovemberStartReturnsToNovemberEachYear()
    {
        Assert.Equal(new GameDate(1, 0, null), GameCalendar.DateFor("global", 3, 11));
        Assert.Equal(new GameDate(2, 10, null), GameCalendar.DateFor("global", 13, 11));
        Assert.Equal(new GameDate(3, 10, null), GameCalendar.DateFor("global", 25, 11));
        Assert.Equal(0, GameCalendar.DateFor("global", 1, 1).MonthIndex);
        Assert.Equal(0, GameCalendar.DateFor("global", 2, 12).MonthIndex);
    }

    /// <summary>A weekly November start crosses into December and into the next year on the anniversary.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the year goes up after 12 months have elapsed.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: December 6 on turn 6, October 30 on turn 53, and November 6 of year 2 on turn 54.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWeeklyNovemberStartCrossesIntoTheNextYear()
    {
        Assert.Equal(new GameDate(1, 11, 6), GameCalendar.DateFor("northern_america", 6, 11));
        Assert.Equal(new GameDate(1, 9, 30), GameCalendar.DateFor("northern_america", 53, 11));
        Assert.Equal(new GameDate(2, 10, 6), GameCalendar.DateFor("northern_america", 54, 11));
    }

    /// <summary>A weekly February start has 29 days in year 1 and 28 in year 2.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that year 1 is a leap year.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: February 29 on turn 5 and March 7 on turn 6, then February 27 and March 6 of year 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWeeklyFebruaryStartUsesLeapDaysInYearOne()
    {
        Assert.Equal(new GameDate(1, 1, 29), GameCalendar.DateFor("western_europe", 5, 2));
        Assert.Equal(new GameDate(1, 2, 7), GameCalendar.DateFor("western_europe", 6, 2));
        Assert.Equal(new GameDate(2, 1, 27), GameCalendar.DateFor("western_europe", 57, 2));
        Assert.Equal(new GameDate(2, 2, 6), GameCalendar.DateFor("western_europe", 58, 2));
    }

    /// <summary>The global map counts months and any other map counts weeks.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the choice of calendar by map.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A day on a regional date and none on the global date.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGlobalMapCountsMonthsAndOtherMapsCountWeeks()
    {
        Assert.Null(GameCalendar.DateFor("global", 7, 1).Day);
        Assert.NotNull(GameCalendar.DateFor("northern_america", 7, 1).Day);
    }

    /// <summary>A turn below 1 and a start month outside 1 to 12 fall back to the first.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the reference's normalizing of bad input.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: January of year 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BadInputFallsBackToTheFirstTurnAndJanuary()
    {
        Assert.Equal(new GameDate(1, 0, null), GameCalendar.DateFor("global", 0, 13));
        Assert.Equal(new GameDate(1, 0, 1), GameCalendar.DateFor("western_europe", -4, 0));
    }

    /// <summary>Year 1 is a leap year and year 2 is not.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the leap rule through the dates that depend on it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A 29th of February after 5 weeks in year 1, and February 27 in year 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void YearOneIsALeapYearAndYearTwoIsNot()
    {
        Assert.Equal(new GameDate(1, 1, 29), GameCalendar.DateFor("western_europe", 5, 2));
        Assert.Equal(new GameDate(2, 1, 27), GameCalendar.DateFor("western_europe", 57, 2));
    }
}
