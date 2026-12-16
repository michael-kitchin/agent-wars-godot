using AgentWars.Core.Battles;
using AgentWars.Core.State;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks that a session plays a battle between scripted seats on its own.</summary>
/// <remarks>
/// <para>Purpose: Proves that with no observer the offer is fought, the beats are played and the turns go on after the battle, and that the match file holds the battle.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BattleSessionTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>An all-AI console match fights the offered battle and finishes its turns.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing waits for a player that is not there.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The match ends at its limit, and a stored state held an active battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnAllAiMatchWithNoObserverFightsItsOfferedBattle()
    {
        var settings = new BattleSettings(AiOnlyBattles.Balanced, 30, HumanBattles.Off);
        await using var harness = new SessionTestHarness(maps.Map, "AA", turnLimit: 3, prepare: state => BattleScenes.Contested(maps.Map, state, settings, 1, 2));

        MatchState ended = await harness.Running.WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken);

        Assert.Equal(MatchPhase.Ended, ended.Phase);
        Assert.Contains(harness.Store.States, stored => stored.Battle is not null);
        Assert.Null(ended.Battle);
    }
}
