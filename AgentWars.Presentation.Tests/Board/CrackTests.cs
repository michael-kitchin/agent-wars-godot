using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Support;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests the cracks of damaged pieces.</summary>
/// <remarks>
/// <para>Purpose: The level, the stable patterns, the value equality and the askew disks.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: A unit always looks the same, and whole units show nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CrackTests
{
    /// <summary>The rounding allowed on a crack's reach.</summary>
    private const double Slack = 1e-9;

    private static BoardUnit Unit(int number, CrackLevel crack) =>
        new(new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Armor, number), Owner.Of(new SeatId(1)), default(HexCell), number) { Crack = crack };

    /// <summary>The level follows the hits left of each type, only with step losses on.</summary>
    /// <param name="type">The type.</param>
    /// <param name="lost">The steps lost.</param>
    /// <param name="expected">The level.</param>
    [Theory]
    [InlineData(UnitType.Armor, 0, CrackLevel.None)]
    [InlineData(UnitType.Armor, 1, CrackLevel.Light)]
    [InlineData(UnitType.Armor, 2, CrackLevel.Heavy)]
    [InlineData(UnitType.Naval, 1, CrackLevel.Light)]
    [InlineData(UnitType.Naval, 2, CrackLevel.Heavy)]
    [InlineData(UnitType.Infantry, 1, CrackLevel.Heavy)]
    [InlineData(UnitType.Air, 1, CrackLevel.Heavy)]
    [InlineData(UnitType.Missile, 0, CrackLevel.None)]
    public void TheLevelFollowsTheHitsLeft(UnitType type, int lost, CrackLevel expected)
    {
        Assert.Equal(expected, CrackLevels.Of(PlainSettings.On, type, lost));
        Assert.Equal(CrackLevel.None, CrackLevels.Of(PlainSettings.Off, type, lost));
    }

    /// <summary>Equal piles give equal damage, a change of one unit does not, and a whole pile has none.</summary>
    [Fact]
    public void DamageComparesByValue()
    {
        ImmutableArray<BoardUnit> units = [Unit(1, CrackLevel.Light), Unit(2, CrackLevel.None)];

        Assert.Equal(PileDamage.Of(units), PileDamage.Of(units));
        Assert.NotEqual(PileDamage.Of(units), PileDamage.Of([Unit(1, CrackLevel.Heavy), Unit(2, CrackLevel.None)]));
        Assert.Null(PileDamage.Of([Unit(1, CrackLevel.None)]));
    }

    /// <summary>A unit keeps its pattern, turn and slip, and two units in one place differ.</summary>
    [Fact]
    public void APatternIsStableForAUnitAndDiffersBetweenUnits()
    {
        // The whole unit's name sorts first, so it takes the top disk and the damaged one lies below, where it slips.
        static LayerDamage Below(int number) => PileDamage.Of([Unit(number, CrackLevel.Heavy), Unit(number + 10, CrackLevel.None)])!.Layers[0];

        LayerDamage first = Below(1);
        LayerDamage other = Below(2);

        Assert.Equal(0, first.Layer);
        Assert.Equal(first, Below(1));
        Assert.NotEqual(first.TurnDegrees, other.TurnDegrees);
        Assert.NotEqual((first.SlipX, first.SlipZ), (other.SlipX, other.SlipZ));
    }

    /// <summary>Only a heavily cracked disk below the top sits askew, by 0.09 of the radius.</summary>
    [Fact]
    public void OnlyAHeavyDiskBelowTheTopSlips()
    {
        ImmutableArray<BoardUnit> units = [Unit(1, CrackLevel.Heavy), Unit(2, CrackLevel.Heavy), Unit(3, CrackLevel.Light), Unit(4, CrackLevel.None)];
        ImmutableArray<LayerDamage> layers = PileDamage.Of(units)!.Layers;
        int top = units.Length - 1;

        foreach (LayerDamage layer in layers)
        {
            double slip = Math.Sqrt((layer.SlipX * layer.SlipX) + (layer.SlipZ * layer.SlipZ));
            Assert.Equal(layer.Level == CrackLevel.Heavy && layer.Layer != top ? 0.09 * PieceGeometry.Radius : 0.0, slip, 9);
        }

        Assert.True(PileDamage.Of(units)!.IsAskew);
        Assert.False(PileDamage.Of([Unit(1, CrackLevel.Heavy)])!.IsAskew);
    }

    /// <summary>Light cracks are two or three and short, heavy five or six and long, and each mesh has triangles.</summary>
    [Fact]
    public void ThePatternsHaveTheirShape()
    {
        for (int variant = 0; variant < CrackPatterns.Variants; variant++)
        {
            ImmutableArray<CrackLine> light = CrackPatterns.Of(CrackLevel.Light, variant);
            ImmutableArray<CrackLine> heavy = CrackPatterns.Of(CrackLevel.Heavy, variant);
            Assert.InRange(light.Length, 2, 3);
            Assert.InRange(heavy.Length, 5, 6);
            Assert.All(light, line => Assert.InRange(Reach(line), 0.3 - Slack, 0.6 + Slack));
            Assert.All(heavy, line => Assert.InRange(Reach(line), 0.55 - Slack, 1.0 + Slack));
            Assert.Equal(CrackPatterns.Of(CrackLevel.Heavy, variant)[0].Face, heavy[0].Face);
            Assert.NotEmpty(CrackMesh.Of(CrackLevel.Heavy, variant, true, false).Indices);
            Assert.True(CrackMesh.Of(CrackLevel.Light, variant, true, false).Positions.Length > CrackMesh.Of(CrackLevel.Light, variant, false, false).Positions.Length);
        }

        static double Reach(CrackLine line) => 1.0 - Math.Sqrt((line.Face[^1].X * line.Face[^1].X) + (line.Face[^1].Z * line.Face[^1].Z));
    }
}
