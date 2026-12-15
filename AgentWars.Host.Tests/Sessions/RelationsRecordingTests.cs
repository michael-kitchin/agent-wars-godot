using AgentWars.Core.Diplomacy;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests that the hosted match keeps the history of agreements, stances and postures.</summary>
/// <remarks>
/// <para>Purpose: Checks that a change of an agreement reaches the history whatever changed it, and that a resolved turn records the stances and postures.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RelationsRecordingTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Opens a match of one human and two AI sides.</summary>
    /// <remarks>
    /// <para>Purpose: The match of every case.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: A match on turn 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HostedMatch Open() => new(maps.Map, SessionTestHarness.SeatsFor("HAA"), 7, new SeededRandomSources());

    /// <summary>A row added by a change of the state, as a talk round or a reply adds one.</summary>
    /// <remarks>
    /// <para>Purpose: Every assignment of the state goes through the same record, so no cause can be missed.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The history holds the entry and the version, and a later change in the same turn replaces the version.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewAgreementReachesTheHistoryThroughAnyChangeOfTheState()
    {
        HostedMatch match = Open();
        var row = new SideAgreement(0, new SeatId(2), new SeatId(3), AgreementKind.NonAggression, 1, 6) { Terms = "No strikes.", Status = AgreementStatus.Proposed, Intent = AgreementIntent.Keep, Reason = "Quiet." };

        match.ChangeOptions(state => state with { Diplomacy = state.Diplomacy with { Agreements = AgreementRecords.Insert(state.Diplomacy, row).Diplomacy.Agreements } });
        Assert.Single(match.State.Relations.Agreements);
        Assert.Equal([AgreementStatus.Proposed], match.State.Relations.Versions.Select(version => version.Status));

        match.ChangeOptions(state => state with { Diplomacy = state.Diplomacy with { Agreements = [state.Diplomacy.Agreements[0] with { Status = AgreementStatus.Active }] } });
        Assert.Equal([AgreementStatus.Active], match.State.Relations.Versions.Select(version => version.Status));
    }

    /// <summary>One turn played with no orders.</summary>
    /// <remarks>
    /// <para>Purpose: The turn boundary is where the stances and postures are read.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A posture for each AI side at turn 1, the stance in force at the end of the turn, and nothing for the human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AResolvedTurnRecordsTheStancesAndThePostures()
    {
        HostedMatch match = Open();
        match.ChangeOptions(state => state with { Diplomacy = state.Diplomacy with { Stances = [new SideStance(new SeatId(2), new SeatId(3), Stance.Wary, "A reason.", 1) { Trust = 2, Threat = 3 }] } });

        match.Resolve(match.State.Seats.ToDictionary(seat => seat.Id, _ => OrderSet.Empty));

        Assert.Equal(2, match.State.TurnNumber);
        Assert.Equal([2, 3], match.State.Relations.Postures.Select(entry => entry.Seat.Number));
        Assert.All(match.State.Relations.Postures, entry => Assert.Equal(1, entry.TurnNumber));
        Assert.Equal([new StanceEntry(new SeatId(2), new SeatId(3), 1, Stance.Wary, 1) { Trust = 2, Threat = 3 }], match.State.Relations.Stances);
    }
}
