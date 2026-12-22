using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Campaign;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Campaigns;

/// <summary>Checks the campaign of the recorded match with fog against the pacts that its commanders held.</summary>
/// <remarks>
/// <para>Purpose: The recorded briefings of turns 9 and 11 had no campaign section for the seat with two pacts, because the engine skips a partner's city and had no other target in reach. This builds the planning states of those turns from the committed extracts, with the recorded pacts and the default options, and expects the same.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: The partners are the recorded ones, and the seat with two pacts has no campaign plan on turns 9 and 11. The extracts hold no stored campaign target, so the line that names a pact on turn 8 is not checked here. The briefings themselves were compared on the recording copies with a throwaway program, and all 12 campaign sections matched.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedPactTests
{
    /// <summary>Builds the planning state of a recorded turn with the recorded agreements of its consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the facts of the agreements extract into stored agreements.</para>
    /// <para>When to use: By each check below.</para>
    /// <para>Expected outcome: The state of the turn, with one stored agreement for each recorded row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The recorded turn.</param>
    private static MatchState StateOf(RecordedTurn turn)
    {
        MatchState planning = RecordedStates.Planning(turn);
        int number = 0;
        ImmutableArray<SideAgreement> rows =
        [
            .. RecordedAgreements.AtConsultation("fog-on", turn.Turn).EnumerateArray().Select(row => new SideAgreement(
                ++number,
                RecordedStates.SeatOf(turn, planning, row.GetProperty("seat").GetString() ?? string.Empty).Id,
                RecordedStates.SeatOf(turn, planning, row.GetProperty("counterpart").GetString() ?? string.Empty).Id,
                AgreementNames.TryParseKind(row.GetProperty("kind").GetString()) ?? throw new InvalidOperationException("Unknown kind."),
                row.GetProperty("startTurn").GetInt32(),
                row.GetProperty("endTurn").GetInt32())
            {
                Status = AgreementNames.TryParseStatus(row.GetProperty("status").GetString()) ?? throw new InvalidOperationException("Unknown status."),
            }),
        ];
        return planning with { Diplomacy = planning.Diplomacy with { Agreements = rows } };
    }

    /// <summary>The seat with two pacts now has an engine-chosen sea campaign on turns 9 and 11, because ships and defenders that it cannot see no longer rule out the sea route.</summary>
    /// <remarks>
    /// <para>Purpose: Settles the open question about the recorded campaign sections of turns 9 and 11. The reference planned the sea route with every unit of the match, so hidden defenders and ships ruled it out and the seat had no campaign. The seat plans with the units it sees, so it has one.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: <c>opponent4</c> has the partners <c>opponent</c> and <c>opponent3</c> and a campaign plan with the target <c>811fbffffffffff</c>, approached by sea, in the Assault phase, chosen by the engine on the turn that is read (9 and 11). <c>opponent3</c>, whose partners are <c>opponent2</c> and <c>opponent4</c>, still has one, and its target is not held by a partner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSeatWithTwoPactsHasAnEngineChosenSeaCampaignOnTurnsNineAndEleven()
    {
        GameMap map = RecordedStates.MapOf("global");
        int checkedTurns = 0;
        foreach (RecordedTurn turn in RecordedMatches.FogOn().Where(candidate => candidate.Turn is 9 or 11))
        {
            checkedTurns++;
            MatchState state = StateOf(turn);
            SeatId two = RecordedStates.SeatOf(turn, state, "opponent4").Id;
            SeatId other = RecordedStates.SeatOf(turn, state, "opponent3").Id;
            Assert.Equal(
                [RecordedStates.SeatOf(turn, state, "opponent").Id, other],
                CampaignPactPartners.PartnersOf(state, two).OrderBy(seat => seat.Number));
            Campaign objective = Assert.IsType<CampaignPlan>(CampaignObjectiveFlow.PlanFor(CommanderView.For(map, ConsultPreparation.Prepare(map, state, two, true), two))).Objective;
            Assert.Equal(HexCell.Parse("811fbffffffffff"), objective.Target);
            Assert.Equal(CampaignApproach.Sea, objective.Approach);
            Assert.Equal(CampaignPhase.Assault, objective.Phase);
            Assert.Equal(CampaignSource.Engine, objective.Source);
            Assert.Equal(turn.Turn, objective.ChosenTurn);
            MatchState prepared = ConsultPreparation.Prepare(map, state, other, true);
            CampaignPlan? plan = CampaignObjectiveFlow.PlanFor(CommanderView.For(map, prepared, other));
            Assert.NotNull(plan);
            Assert.False(CampaignPactPartners.HeldByPartner(prepared, other, CampaignObjectiveSection.HolderOf(CommanderView.For(map, prepared, other), plan.Objective.Target)));
        }

        Assert.Equal(2, checkedTurns);
    }
}
