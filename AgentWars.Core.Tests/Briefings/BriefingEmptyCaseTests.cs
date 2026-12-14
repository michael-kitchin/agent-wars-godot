using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Consultations;
using AgentWars.Core.Memories;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Briefings;

/// <summary>Writes the whole briefing for states with something missing.</summary>
/// <remarks>
/// <para>Purpose: The exported matches never reach a seat without units, home, credits, memory or rivals, so this test removes those from real situations and asks for the briefing.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every briefing is written without an exception and is not empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BriefingEmptyCaseTests
{
    /// <summary>The removals applied to a real situation, each with a name for the failure message.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the ways a state can lack units, control, infrastructure, credits, memory, a home, or live rivals, and one case that lacks nearly everything.</para>
    /// <para>When to use: Read by <see cref="TheBriefingIsWrittenWhenSomethingIsMissing"/>, which applies each change to the state of a situation.</para>
    /// <para>Expected outcome: Each entry returns a changed copy of the state and leaves the original alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly (string Name, Func<MatchState, SeatId, MatchState> Change)[] Changes =
    [
        ("no units", (state, _) => state with { Units = [] }),
        ("no own units", (state, seat) => state with { Units = [.. state.Units.Where(unit => unit.Owner.Seat != seat)] }),
        ("no other units", (state, seat) => state with { Units = [.. state.Units.Where(unit => unit.Owner.Seat == seat)] }),
        ("no control", (state, _) => state with { Control = state.Control.Clear() }),
        ("no infrastructure", (state, _) => state with { Infrastructure = state.Infrastructure.Clear() }),
        ("no credits and no memory", (state, seat) => state.WithSeat(seat, own => own with { Credits = 0, Memory = CommanderMemory.Empty, HireOrders = [] })),
        ("no home", (state, seat) => state.WithSeat(seat, own => own with { Home = own.Home with { Hexes = [] } })),
        ("no rival home", (state, seat) => state with { Seats = [.. state.Seats.Select(other => other.Id == seat ? other : other with { Home = other.Home with { Hexes = [] } })] }),
        ("knocked out", (state, seat) => state.WithSeat(seat, own => own with { Knockout = new SeatKnockout(state.TurnNumber, null, []) })),
        ("rivals knocked out", (state, seat) => state with { Seats = [.. state.Seats.Select(other => other.Id == seat ? other : other with { Knockout = new SeatKnockout(state.TurnNumber, null, []) })] }),
        ("nothing at all", (state, seat) => (state with { Units = [], Control = state.Control.Clear(), Infrastructure = state.Infrastructure.Clear() }).WithSeat(seat, own => own with { Credits = 0, Memory = CommanderMemory.Empty, Home = own.Home with { Hexes = [] } })),
    ];

    /// <summary>Writes the briefing of a few real situations after each removal.</summary>
    /// <remarks>
    /// <para>Purpose: Finds a crash that a state without units, home, credits, memory or rivals would cause.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No change makes the formatter throw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBriefingIsWrittenWhenSomethingIsMissing()
    {
        List<string> failures = [];
        int index = 0;
        foreach (Situation situation in SituationSections.Each())
        {
            if (index++ % 12 != 0)
            {
                continue;
            }

            foreach ((string name, Func<MatchState, SeatId, MatchState> change) in Changes)
            {
                try
                {
                    MatchState state = change(situation.Workspace.State, situation.Workspace.Seat);
                    var workspace = new ConsultWorkspace(situation.Workspace.Map, ConsultPreparation.Prepare(situation.Workspace.Map, state, situation.Workspace.Seat, situation.Flags.OrdersEnabled), situation.Workspace.Seat);
                    CampaignPlan? plan = situation.Flags.OrdersEnabled ? CampaignObjectiveFlow.PlanFor(workspace.View) : null;
                    BriefingText text = BriefingFormatter.Format(workspace, situation.Flags, plan, true);
                    if (text.Text.Length == 0)
                    {
                        failures.Add($"{situation.Where} {name}: empty briefing");
                    }
                }
                catch (Exception problem)
                {
                    failures.Add($"{situation.Where} {name}: {problem.GetType().Name} {problem.Message} {problem.StackTrace?.Split('\n').FirstOrDefault()}");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join("\n", failures.Take(20)));
    }
}
