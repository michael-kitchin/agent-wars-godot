using AgentWars.Core.Bonuses;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Scenarios;

/// <summary>Tests the start month that a new match accepts.</summary>
/// <remarks>
/// <para>Purpose: The calendar and the weather read the start month, so a month outside 1 to 12 must never reach them.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every month from 1 to 12 starts a match and any other month is refused.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StartMonthTests
{
    /// <summary>A start month outside 1 to 12 is refused and the edges are accepted.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the check of <see cref="MatchSetup.Create"/>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 0 and 13 throw an argument exception. 1 and 12 give a match that keeps its month.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="month">The start month.</param>
    /// <param name="accepted">Whether the match is created.</param>
    [Theory]
    [InlineData(0, false)]
    [InlineData(13, false)]
    [InlineData(-1, false)]
    [InlineData(1, true)]
    [InlineData(12, true)]
    public void OnlyMonthsOneToTwelveStartAMatch(int month, bool accepted)
    {
        var map = AgentWars.Core.Maps.GameMapLoader.Load(PackFolder.Root(), "caribbean");
        var settings = new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), false) { Bonuses = new MatchBonuses(BonusLevel.Off, BonusLevel.Off, BonusLevel.Off, BonusLevel.Off, month) };
        var request = new NewMatchRequest(settings, [new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai)], 12345);
        if (!accepted)
        {
            Assert.Throws<ArgumentException>(() => MatchSetup.Create(map, request, new SeededRandomSources()));
            return;
        }

        Assert.Equal(month, MatchSetup.Create(map, request, new SeededRandomSources()).Settings.Bonuses.StartMonth);
    }
}
