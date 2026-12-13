using System.Text.Json;
using AgentWars.Core.Commanders;
using AgentWars.Core.Edits;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Commanders;

/// <summary>Checks that the scripted seats fight with legal orders.</summary>
/// <remarks>
/// <para>Purpose: Plays ten turns on <c>western_europe</c> with the seats human, AI, human and AI, each seat planning from its own view, and checks every plan with the host's order rules.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: No plan has a bad row, units are lost, two kinds of fire are used, and the same seed gives the same match twice.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ScriptedFireTests
{
    private const int Turns = 10;

    private const uint Seed = 424242;

    private static readonly SeatKind[] Kinds = [SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai];

    private sealed record Played(MatchState State, int Lost, HashSet<string> Fire, List<string> Problems);

    private static Played Play(bool fog)
    {
        GameMap map = RecordedStates.MapOf("western_europe");
        var settings = new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), fog);
        var random = new SeededRandomSources();
        MatchState state = MatchSetup.Create(map, new NewMatchRequest(settings, [.. Kinds.Select(kind => new SeatRequest(kind))], Seed), random);
        int lost = 0;
        HashSet<string> fire = [];
        List<string> problems = [];
        for (int turn = 0; turn < Turns && state.Result is null; turn++)
        {
            Dictionary<SeatId, OrderSet> orders = [];
            foreach (MatchSeat seat in state.Seats.Where(candidate => candidate.IsActive))
            {
                CommanderPlan plan = ScriptedPlay.Plan(MatchViewProjection.For(map, state, seat.Id), map);
                foreach (SeatEdit edit in plan.Edits)
                {
                    state = SeatEdits.Apply(map, state, seat.Id, edit).State;
                }

                if (OrderRules.FindProblem(map, state, seat.Id, plan.Orders) is { } problem)
                {
                    problems.Add($"turn {state.TurnNumber} {seat.Id}: {problem}");
                }

                orders[seat.Id] = plan.Orders;
                AddKind(fire, "ranged", plan.Orders.RangedAttacks.Length);
                AddKind(fire, "strike", plan.Orders.AirStrikes.Length);
                AddKind(fire, "launch", plan.Orders.MissileLaunches.Length);
            }

            TurnResult result = StrategicTurn.Resolve(state, map, orders, random);
            lost += result.Reports.Sum(report => report.Combat.OwnLosses.Length);
            state = result.State;
        }

        return new Played(state, lost, fire, problems);
    }

    private static void AddKind(HashSet<string> fire, string kind, int count)
    {
        if (count > 0)
        {
            fire.Add(kind);
        }
    }

    /// <summary>Every scripted order is legal, units are lost and two kinds of fire are used.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the plan is legal by construction and that the scripted match has fights.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No problem, at least one unit lost and at least two kinds of fire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EveryScriptedOrderIsLegal(bool fog)
    {
        Played played = Play(fog);

        Assert.True(played.Problems.Count == 0, string.Join("; ", played.Problems.Take(5)));
        Assert.True(played.Lost > 0, "No unit was lost.");
        Assert.True(played.Fire.Count >= 2, $"Only these kinds of fire were used: {string.Join(", ", played.Fire)}.");
    }

    /// <summary>The same match with the same seed ends the same way.</summary>
    /// <remarks>
    /// <para>Purpose: The scripted seats and the host's dice are deterministic.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The views of every seat are equal as JSON.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSameSeedGivesTheSameMatch()
    {
        GameMap map = RecordedStates.MapOf("western_europe");
        Played first = Play(true);
        Played second = Play(true);

        Assert.All(first.State.Seats, seat => Assert.Equal(
            JsonSerializer.Serialize(MatchViewProjection.For(map, first.State, seat.Id), ViewJson.Options),
            JsonSerializer.Serialize(MatchViewProjection.For(map, second.State, seat.Id), ViewJson.Options)));
    }
}
