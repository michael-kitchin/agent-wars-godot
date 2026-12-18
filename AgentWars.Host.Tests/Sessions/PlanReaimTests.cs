using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests that a kept plan is aimed again when the list of spared sides changes.</summary>
/// <remarks>
/// <para>Purpose: A plan that waited through a battle must not attack a side that a battle answer has since spared. The attack that the engine chose goes away, and one that the model ordered stays.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared maps.</param>
public sealed class PlanReaimTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Stages a match where seat 1's armor can shoot at a lone unit of seat 2, with the plan committed.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test the same kept plan with one engine-chosen attack.</para>
    /// <para>When to use: At the start of each test.</para>
    /// <para>Expected outcome: The match, the commitments, the shooter and the hex it fires at.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="engineChose">Whether the attack is in the seat's memory as one that the engine chose.</param>
    private (HostedMatch Match, TurnCommitments Commitments, MatchUnit Shooter, HexCell Target) Stage(bool engineChose)
    {
        GameMap map = maps.Map;
        MatchState opening = new HostedMatch(map, SessionTestHarness.SeatsFor("AA"), 1, new SeededRandomSources()).State;
        HexCell post = BattleScenes.Hex(map);
        HexCell target = map.Hexes.Values.Where(hex => hex.Role == HexRole.MemberLand && HexRange.Distance(post, hex.Cell) == 1).Select(hex => hex.Cell).Order().First();
        MatchState staged = BattleScenes.With(BattleScenes.With(opening, post, 1, UnitType.Armor), target, 2, UnitType.Infantry);
        MatchUnit shooter = staged.Units.First(unit => unit.Owner == Owner.Of(new SeatId(1)) && unit.Cell == post && unit.Id.Type == UnitType.Armor);
        if (engineChose)
        {
            staged = staged.WithSeat(new SeatId(1), seat => seat with { Memory = seat.Memory with { PlannedAttacks = [new PlannedAttack(shooter.Id, target)] } });
        }

        var match = new HostedMatch(map, staged, new SeededRandomSources());
        var commitments = new TurnCommitments();
        commitments.Commit(new SeatId(1), new OrderSet { RangedAttacks = [new RangedAttack(shooter.Id, target)] });
        return (match, commitments, shooter, target);
    }

    /// <summary>Sparing the side takes an engine-chosen attack out of the kept plan and its memory.</summary>
    /// <remarks>
    /// <para>Purpose: The reference aims the plan again when the spared list changes.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The committed orders and the memory's picks hold no attack of the shooter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASparedSideLosesTheEnginesAttack()
    {
        (HostedMatch match, TurnCommitments commitments, MatchUnit shooter, _) = Stage(true);
        var seat = new SeatId(1);
        ImmutableArray<SparedSide> before = PlanReaim.SparedOf(match, seat);
        match.Adopt(match.State.WithSeat(seat, row => row with { Memory = row.Memory with { SparedSides = [new SparedSide(new SeatId(2), 1)] } }));

        PlanReaim.Apply(match, commitments, seat, before);

        Assert.DoesNotContain(commitments.Orders[seat].RangedAttacks, row => row.Unit == shooter.Id);
        Assert.DoesNotContain(match.State.Seats[0].Memory.PlannedAttacks, pick => pick.Unit == shooter.Id);
    }

    /// <summary>An attack that the model ordered stays when a side is spared, and nothing changes when the list does not.</summary>
    /// <remarks>
    /// <para>Purpose: Only the engine's picks are aimed again, and only when the list changed.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The committed orders keep the attack in both cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="spare">Whether the side is spared, with no engine pick behind the attack.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ANeededAttackStays(bool spare)
    {
        (HostedMatch match, TurnCommitments commitments, MatchUnit shooter, _) = Stage(!spare);
        var seat = new SeatId(1);
        ImmutableArray<SparedSide> before = PlanReaim.SparedOf(match, seat);
        if (spare)
        {
            match.Adopt(match.State.WithSeat(seat, row => row with { Memory = row.Memory with { SparedSides = [new SparedSide(new SeatId(2), 1)] } }));
        }

        PlanReaim.Apply(match, commitments, seat, before);

        Assert.Contains(commitments.Orders[seat].RangedAttacks, row => row.Unit == shooter.Id);
    }
}
