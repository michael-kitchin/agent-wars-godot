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
    /// <summary>The number of turns to play.</summary>
    /// <remarks>
    /// <para>Purpose: Long enough for the seats to meet and fight on this map.</para>
    /// <para>When to use: By <see cref="Play"/>.</para>
    /// <para>Expected outcome: At most this many turns, fewer when the match ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int Turns = 10;

    /// <summary>The seed of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the dice, so the counts below stay the same.</para>
    /// <para>When to use: By <see cref="Play"/>.</para>
    /// <para>Expected outcome: The same match on every run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const uint Seed = 424242;

    /// <summary>The seats of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Humans and AI seats alternate, because both use the same scripted plan.</para>
    /// <para>When to use: By <see cref="Play"/>.</para>
    /// <para>Expected outcome: Two human and two AI seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatKind[] Kinds = [SeatKind.Human, SeatKind.Ai, SeatKind.Human, SeatKind.Ai];

    /// <summary>What one scripted match ended with.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what the cases check, so they share one way of playing.</para>
    /// <para>When to use: As the result of <see cref="Play"/>.</para>
    /// <para>Expected outcome: A plain value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="State">The state after the last turn.</param>
    /// <param name="Lost">The units lost by all seats.</param>
    /// <param name="Fire">The kinds of fire that were ordered.</param>
    /// <param name="Problems">Each plan that the order rules refused, with its turn and seat.</param>
    private sealed record Played(MatchState State, int Lost, HashSet<string> Fire, List<string> Problems);

    /// <summary>Plays one match in which every seat follows the scripted plan.</summary>
    /// <remarks>
    /// <para>Purpose: Each seat plans from its own view, and the plan goes through the same check as in the host.</para>
    /// <para>When to use: By every case below.</para>
    /// <para>Expected outcome: The end of the match, and no exception when a plan is refused, because the refusal is in the result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fog">Whether the match has fog of war.</param>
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

    /// <summary>Notes a kind of fire that a plan used.</summary>
    /// <remarks>
    /// <para>Purpose: A case needs to know which kinds were used and not how often.</para>
    /// <para>When to use: By <see cref="Play"/>, for each plan.</para>
    /// <para>Expected outcome: The kind is in the set when the count is above zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fire">The kinds so far.</param>
    /// <param name="kind">The name of the kind.</param>
    /// <param name="count">The orders of that kind in the plan.</param>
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
