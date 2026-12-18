using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Tests.Battles.Planning;

/// <summary>Tests the names of a battle's sub-units.</summary>
/// <remarks>
/// <para>Purpose: A name must never show the made-up ID that a sub-unit has on the board.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleNamesTests
{
    /// <summary>A stand-in is named like the sub-unit, and a strategic unit keeps its own label.</summary>
    [Fact]
    public void AStandInIsNamedLikeTheSubUnitAndAStrategicUnitKeepsItsLabel()
    {
        UnitId parent = new(new SideCode(SeatKind.Human, 1), UnitType.Infantry, 3);
        var sub = new SubUnitId(parent, 6);

        Assert.Equal(BattleLabels.Of(sub), BattleNames.Of(TacticalLossIds.Encode(sub)));
        Assert.Equal(UnitLabels.Of(parent), BattleNames.Of(parent));
        Assert.DoesNotContain("3006", BattleNames.Of(TacticalLossIds.Encode(sub)), StringComparison.Ordinal);
        Assert.EndsWith("(06)", BattleNames.Of(TacticalLossIds.Encode(sub)), StringComparison.Ordinal);
    }

    /// <summary>A world unit with a high ordinal keeps its plain name, and a battle's board unit takes its label.</summary>
    [Fact]
    public void AWorldUnitWithAHighOrdinalKeepsItsPlainName()
    {
        UnitId world = new(new SideCode(SeatKind.Human, 1), UnitType.Infantry, 1005);
        var cell = HexCell.Parse("831f25fffffffff");
        var owner = Owner.Of(new SeatId(1));

        Assert.Equal(UnitLabels.Of(world), new BoardUnit(world, owner, cell, 0).Name);
        Assert.Equal("Label", new BoardUnit(world, owner, cell, 0) { Label = "Label" }.Name);
    }
}
