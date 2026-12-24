using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Tests of how a battle beat sorts and attributes its losses.</summary>
/// <remarks>
/// <para>Purpose: Ports the six cases of the reference's <c>tacticalLossAttribution.test.ts</c>, with real sub-unit IDs in place of its made-up ones, and checks the sub-unit text of a loss note.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TacticalLossAttributionTests
{
    /// <summary>The human side of the cases.</summary>
    /// <remarks>
    /// <para>Purpose: Names the owner the reference calls <c>human</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Owner Human = Owner.Of(new SeatId(1));

    /// <summary>The other side of the cases.</summary>
    /// <remarks>
    /// <para>Purpose: Names the owner the reference calls <c>opponent</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Owner Opponent = Owner.Of(new SeatId(2));

    /// <summary>The cell where a casualty fell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>baseCell</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell BaseCell = HexCell.Parse("8496ab5ffffffff");

    /// <summary>The cell a striker or a drop aimed at.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>targetCell</c>, which differs from <see cref="BaseCell"/>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell TargetCell = HexGrid.Disk(BaseCell, 1).First(cell => cell != BaseCell);

    /// <summary>Builds a sub-unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: Writes <c>h1-t1-s1</c> as one call.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The ID of a human or AI sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">Whether the parent belongs to a human or an AI side.</param>
    /// <param name="type">The parent's type.</param>
    /// <param name="number">The parent's ordinal.</param>
    private static SubUnitId Id(SeatKind kind, UnitType type, int number) => new(new UnitId(new SideCode(kind, kind == SeatKind.Human ? 1 : 2), type, number), 1);

    /// <summary>Builds a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>removed</c> and <c>fact</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A sub-unit on the base cell, aboard the carrier when one is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The ID.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="type">The type.</param>
    /// <param name="carrier">The carrier, if any.</param>
    private static SubUnit Sub(SubUnitId id, Owner owner, UnitType type, SubUnitId? carrier = null) => new(id, owner, type, BaseCell) { EmbarkedOn = carrier };

    /// <summary>Builds an input with only the records a case sets.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>input</c> helper.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: An input whose other lists are empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="removed">The removed sub-units.</param>
    /// <param name="after">The survivors.</param>
    private static TacticalLossInput Input(ImmutableArray<SubUnit> removed, ImmutableArray<SubUnit> after) =>
        new() { DirectFire = [], ReturnFire = [], Melee = [], AirStrike = [], Removed = removed, BeforeFerry = [], After = after, StrikeMoves = [], DropMoves = [] };

    /// <summary>Builds a kill.</summary>
    /// <remarks>
    /// <para>Purpose: Writes one kill edge as one call.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A kill.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="victim">The victim.</param>
    /// <param name="killers">The killers.</param>
    private static BattleKill Kill(SubUnitId victim, params SubUnitId[] killers) => new(victim, [.. killers]);

    /// <summary>Reads the first attribution of a group.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>byOwner.x.group[0].attribution</c>.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The attribution of the first unit.</para>
    /// <para>Exceptions: Fails the case when the group is empty.</para>
    /// </remarks>
    /// <param name="summary">The summary.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="bucket">The group.</param>
    private static LossAttribution First(TurnLossSummary summary, Owner owner, LossBucket bucket) =>
        summary.For(owner).Of(bucket)[0].Attribution ?? throw new InvalidOperationException("The unit has no attribution.");

    /// <summary>A striker lost to anti-air fire is credited to the defender and placed at its target.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Return fire, the human responsible, the loss at the target cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrikerLostToAntiAirFireIsCreditedToTheDefenderAndPlacedAtItsTarget()
    {
        SubUnitId striker = Id(SeatKind.Ai, UnitType.Air, 1);
        SubUnitId gun = Id(SeatKind.Human, UnitType.Armor, 1);
        TacticalLossInput input = Input([Sub(striker, Opponent, UnitType.Air)], [Sub(gun, Human, UnitType.Armor)]) with
        {
            ReturnFire = [Kill(striker, gun)],
            StrikeMoves = [new AirStrikeMove(striker, Opponent, UnitType.Air, BaseCell, TargetCell, false)],
        };
        LossAttribution attribution = First(TacticalLosses.Summarize(input), Opponent, LossBucket.ReturnFire);
        Assert.Equal([Human], attribution.Responsible);
        Assert.Equal(TargetCell, attribution.LossHex);
    }

    /// <summary>A striker lost to infrastructure counter-fire is filed as return fire and credited to the other side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One return-fire loss with the human responsible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrikerLostToInfrastructureCounterFireIsFiledAsReturnFireAndCreditedToTheOtherSide()
    {
        SubUnitId striker = Id(SeatKind.Ai, UnitType.Air, 1);
        TacticalLossInput input = Input([Sub(striker, Opponent, UnitType.Air)], [Sub(Id(SeatKind.Human, UnitType.Armor, 1), Human, UnitType.Armor)]) with
        {
            StrikeMoves = [new AirStrikeMove(striker, Opponent, UnitType.Air, BaseCell, TargetCell, false)],
        };
        TurnLossSummary result = TacticalLosses.Summarize(input);
        Assert.Single(result.For(Opponent).ReturnFire);
        Assert.Equal([Human], First(result, Opponent, LossBucket.ReturnFire).Responsible);
    }

    /// <summary>A human air unit lost on a failed ferry is not an air-strike loss and has no side responsible.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's third case, with the air-strike filter checked on its own.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The filter returns nothing, the loss is filed as other, and the responsible list is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirUnitLostOnAFailedFerryIsNotAnAirStrikeLossAndHasNoSideResponsible()
    {
        SubUnitId air = Id(SeatKind.Human, UnitType.Air, 1);
        TacticalLossInput input = Input([Sub(air, Human, UnitType.Air)], [Sub(Id(SeatKind.Ai, UnitType.Armor, 1), Opponent, UnitType.Armor)]);
        Assert.Empty(TacticalLosses.AirStrikeRemoved(input.Removed, input.AirStrike, input.DirectFire, input.StrikeMoves));
        TurnLossSummary result = TacticalLosses.Summarize(input);
        Assert.Empty(result.For(Human).AirStrike);
        Assert.Equal<Owner>([], First(result, Human, LossBucket.Other).Responsible ?? throw new InvalidOperationException("The responsible list is missing."));
    }

    /// <summary>Cargo lost with a carrier shot by ranged fire is credited to the carrier's killers.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fourth case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The cargo's responsible side is the human, and its killer is the human armor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CargoLostWithACarrierShotByRangedFireIsCreditedToTheCarrierKillers()
    {
        SubUnitId ship = Id(SeatKind.Ai, UnitType.Naval, 1);
        SubUnitId cargo = Id(SeatKind.Ai, UnitType.Infantry, 1);
        SubUnitId gun = Id(SeatKind.Human, UnitType.Armor, 1);
        TacticalLossInput input = Input([Sub(ship, Opponent, UnitType.Naval), Sub(cargo, Opponent, UnitType.Infantry)], [Sub(gun, Human, UnitType.Armor)]) with
        {
            DirectFire = [Kill(ship, gun)],
            BeforeFerry = [Sub(ship, Opponent, UnitType.Naval), Sub(cargo, Opponent, UnitType.Infantry, ship)],
        };
        LossAttribution attribution = First(TacticalLosses.Summarize(input), Opponent, LossBucket.Other);
        Assert.Equal([Human], attribution.Responsible);
        Assert.Equal([new LossKiller(TacticalLossIds.Encode(gun), UnitType.Armor)], attribution.Killers);
    }

    /// <summary>A shot-down drop carrier is placed at the drop target.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's fifth case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The loss cell is the drop cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShotDownDropCarrierIsPlacedAtTheDropTarget()
    {
        SubUnitId carrier = Id(SeatKind.Ai, UnitType.Air, 1);
        SubUnitId gun = Id(SeatKind.Human, UnitType.Armor, 1);
        TacticalLossInput input = Input([Sub(carrier, Opponent, UnitType.Air)], [Sub(gun, Human, UnitType.Armor)]) with
        {
            ReturnFire = [Kill(carrier, gun)],
            DropMoves = [new AirDropMove(carrier, Opponent, BaseCell, TargetCell, false, [])],
        };
        Assert.Equal(TargetCell, First(TacticalLosses.Summarize(input), Opponent, LossBucket.ReturnFire).LossHex);
    }

    /// <summary>An air-strike victim is credited to its single striker.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sixth case.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The victim is an air-strike loss with the human responsible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirStrikeVictimIsCreditedToItsSingleStriker()
    {
        SubUnitId victim = Id(SeatKind.Ai, UnitType.Armor, 1);
        SubUnitId striker = Id(SeatKind.Human, UnitType.Air, 1);
        TacticalLossInput input = Input([Sub(victim, Opponent, UnitType.Armor)], [Sub(striker, Human, UnitType.Air)]) with { AirStrike = [Kill(victim, striker)] };
        Assert.Equal([Human], First(TacticalLosses.Summarize(input), Opponent, LossBucket.AirStrike).Responsible);
    }

    /// <summary>A loss note writes sub-unit IDs as the reference does and reads them back.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's rows hold IDs such as <c>h1-i3-s6</c>, which the stand-in IDs must not leak.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The JSON holds the sub-unit text, and reading it gives the same summary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALossNoteWritesSubUnitIdsAndReadsThemBack()
    {
        var victim = new SubUnitId(new UnitId(new SideCode(SeatKind.Ai, 2), UnitType.Infantry, 3), 6);
        SubUnitId gun = Id(SeatKind.Human, UnitType.Armor, 1);
        TacticalLossInput input = Input([Sub(victim, Opponent, UnitType.Infantry)], [Sub(gun, Human, UnitType.Armor)]) with { Melee = [Kill(victim, gun)] };
        PlayerLossSummary own = TacticalLosses.Summarize(input).For(Opponent);
        string json = LossSummaryJson.Write(own, TacticalLossIds.TextOf);
        Assert.Contains("\"unitId\":\"a2-i3-s6\"", json, StringComparison.Ordinal);
        Assert.Contains("\"unitId\":\"h1-t1-s1\"", json, StringComparison.Ordinal);
        Assert.Equal(own, LossSummaryJson.Read(json, TacticalLossIds.ParseText), new SummaryComparer());
    }

    /// <summary>Compares two summaries by their written form.</summary>
    /// <remarks>
    /// <para>Purpose: A summary holds arrays, which compare by reference.</para>
    /// <para>When to use: By the round trip case.</para>
    /// <para>Expected outcome: Equal when the text with sub-unit IDs is equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class SummaryComparer : IEqualityComparer<PlayerLossSummary>
    {
        /// <summary>Compares two summaries.</summary>
        /// <remarks>
        /// <para>Purpose: See the type.</para>
        /// <para>When to use: By the assertion.</para>
        /// <para>Expected outcome: True when the written forms match.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="x">The first summary.</param>
        /// <param name="y">The second summary.</param>
        public bool Equals(PlayerLossSummary? x, PlayerLossSummary? y) =>
            x is not null && y is not null && string.Equals(LossSummaryJson.Write(x, TacticalLossIds.TextOf), LossSummaryJson.Write(y, TacticalLossIds.TextOf), StringComparison.Ordinal);

        /// <summary>Gives a hash of a summary.</summary>
        /// <remarks>
        /// <para>Purpose: Completes the comparer.</para>
        /// <para>When to use: Never by the case.</para>
        /// <para>Expected outcome: A hash of the written form.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="obj">The summary.</param>
        public int GetHashCode(PlayerLossSummary obj) => StringComparer.Ordinal.GetHashCode(LossSummaryJson.Write(obj, TacticalLossIds.TextOf));
    }
}
