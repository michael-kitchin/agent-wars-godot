using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.Briefings.Operations;
using AgentWars.Core.Operations;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Briefings.Operations;

/// <summary>Compares the Active Operations section with the exported prompts.</summary>
/// <remarks>
/// <para>Purpose: The campaign bullet, the operation bullets, the note and the options table must equal the reference's text in every exported situation.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: No differences.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OperationsSectionTests
{
    /// <summary>The Active Operations section equals the exported one in every situation with orders enabled.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the campaign bullet, the operation bullets, last turn's note and the candidate options table against the reference's prompts.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No situation differs from the exported text. Situations with orders off write no section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ActiveOperationsIsEqual()
    {
        List<string> differences = SituationSections.Differences(SectionHeadings.Operations, situation =>
        {
            if (!situation.Flags.OrdersEnabled)
            {
                return string.Empty;
            }

            CommanderView view = situation.Workspace.View;
            MatchSeat own = view.State.Seats.First(seat => seat.Id == view.Seat);
            var request = new OperationCandidateRequest { View = view, Active = own.Memory.Operations, IncludeLand = true };
            string options = OperationsSection.OptionsSection(view, OperationCandidates.ForSeat(request));
            string note = own.Memory.OperationNote is { } stored && stored.Turn == view.State.TurnNumber - 1 ? stored.Text : string.Empty;
            return HeadingText.ShiftHeadings(OperationsSection.Build(view, own.Memory.Operations, options, note, situation.Plan), 1);
        }, out _);
        SituationSections.AssertNone(differences);
    }

    /// <summary>The Air Operations Status section equals the exported one in every situation.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the air operations status text against the reference's prompts.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No situation differs from the exported text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirOperationsStatusIsEqual() =>
        SituationSections.AssertNone(SituationSections.Differences(SectionHeadings.AirOperationsStatus, situation => HeadingText.ShiftHeadings(AirOperationsSection.Build(situation.Workspace.View), 1), out _));

    /// <summary>The Naval Transport Status section equals the exported one in every situation.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the sealift status text, which lists the seat's transports and their cargo, against the reference's prompts.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No situation differs from the exported text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NavalTransportStatusIsEqual() =>
        SituationSections.AssertNone(SituationSections.Differences(SectionHeadings.NavalTransportStatus, situation => HeadingText.ShiftHeadings(SealiftSection.Build(situation.Workspace.View), 1), out _));

    /// <summary>The Missile Forces section equals the exported one in every situation.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the missile forces text against the reference's prompts.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No situation differs from the exported text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MissileForcesIsEqual() =>
        SituationSections.AssertNone(SituationSections.Differences(SectionHeadings.MissileForces, situation => HeadingText.ShiftHeadings(MissileForcesSection.Build(situation.Workspace.View), 1), out _));

    /// <summary>Every missile launch bullet that the port writes appears in the exported Attention Flags of its situation.</summary>
    /// <remarks>
    /// <para>Purpose: The launch bullet is built apart from the section, so this checks that the reference lists it in the same situations with the same words.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Each bullet is found in the exported flags, with the wrapped lines joined, and at least one situation has such a bullet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMissileLaunchBulletAppearsInTheAttentionFlags()
    {
        int checkedBullets = 0;
        foreach (Situation situation in SituationSections.Each())
        {
            if (MissileForcesSection.LaunchAttention(situation.Workspace.View) is not { } bullet)
            {
                continue;
            }

            checkedBullets++;
            string flags = (ExportedConsultations.Section(situation.Prompt, "## Attention Flags") ?? string.Empty).Replace("\n  ", " ");
            Assert.True(flags.Contains(bullet, StringComparison.Ordinal), $"{situation.Where}: {bullet} is not in\n{flags}");
        }

        Assert.True(checkedBullets > 0);
    }

    /// <summary>Builds a sea and an air operation in each phase and checks the bullet that each phase gets.</summary>
    /// <remarks>
    /// <para>Purpose: The exported situations do not reach every phase, so this builds an operation by hand from the first situation's units and hexes and pins the wording of each phase.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A sea operation reads campaign lift, at sea, landed and returning. An air operation reads marching to board, aboard and ferrying, landed and holding, and the closing note that a unit aboard takes no order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachPhaseOfASeaOperationAndOfAnAirOperationHasItsOwnBullet()
    {
        Situation situation = SituationSections.Each().First();
        CommanderView view = situation.Workspace.View;
        MatchState state = view.State;
        MatchUnit[] mine = [.. state.Units.Where(unit => unit.Owner == Owner.Of(view.Seat))];
        UnitId unit = mine.First().Id;
        UnitId ship = mine.Skip(1).First().Id;
        HexCell objective = state.Control.Keys.First();
        HexCell muster = state.Control.Keys.Skip(1).First();
        string where = view.Codes.Code(objective);
        string from = view.Codes.Code(muster);
        Operation Make(OperationMethod method, OperationPhase phase, OperationPurpose? purpose = null) => new()
        {
            Id = "seat-op1",
            Method = method,
            Objective = objective,
            Muster = muster,
            Landing = null,
            Units = [unit],
            Carriers = [ship],
            Phase = phase,
            Source = OperationSource.Engine,
            LaunchedTurn = 1,
            PhaseTurn = 1,
            Purpose = purpose,
        };
        string Text(Operation operation) => OperationsSection.Build(view, [operation], string.Empty, string.Empty, null);
        string shipId = AgentWars.Core.Storage.StoredText.Of(ship);
        string unitId = AgentWars.Core.Storage.StoredText.Of(unit);
        Assert.Contains($"- seat-op1: campaign lift by sea to {where}, an enemy city with", Text(Make(OperationMethod.Sea, OperationPhase.Muster, OperationPurpose.Campaign)), StringComparison.Ordinal);
        Assert.Contains($"At sea, heading for an unknown landing, with 0 ground units aboard. Ships: {shipId}.", Text(Make(OperationMethod.Sea, OperationPhase.Transit)), StringComparison.Ordinal);
        Assert.Contains($"Landed. 1 ground unit is marching on it: {unitId}.", Text(Make(OperationMethod.Sea, OperationPhase.Assault)), StringComparison.Ordinal);
        Assert.Contains($"- seat-op1: turned back from {where}. Returning to {from}. Units: {unitId}. Ships: {shipId}.", Text(Make(OperationMethod.Sea, OperationPhase.Return)), StringComparison.Ordinal);
        Assert.Contains($"{unitId} is marching to {from} to board {shipId}.", Text(Make(OperationMethod.Air, OperationPhase.Muster)), StringComparison.Ordinal);
        Assert.Contains($"{unitId} is aboard {shipId}, which ferries to an unknown landing this turn.", Text(Make(OperationMethod.Air, OperationPhase.Transit)), StringComparison.Ordinal);
        Assert.Contains($"- seat-op1: by air to {where}. {unitId} has landed and holds it until control passes to you.", Text(Make(OperationMethod.Air, OperationPhase.Assault)), StringComparison.Ordinal);
        Assert.EndsWith("A unit aboard one of their ships or air units takes no order.", Text(Make(OperationMethod.Air, OperationPhase.Return)), StringComparison.Ordinal);
    }
}
