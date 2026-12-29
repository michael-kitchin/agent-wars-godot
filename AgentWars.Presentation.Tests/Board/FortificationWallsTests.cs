using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests the parts, outlines and samples of the fortification walls.</summary>
/// <remarks>
/// <para>Purpose: The four levels, the sizes, the placement and the sharp corners are pure geometry.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FortificationWallsTests
{
    /// <summary>A regular hexagon with a radius of 5, about a strategic hex's size.</summary>
    private static readonly PlanePoint[] Hexagon = [.. Enumerable.Range(0, 6).Select(side => new PlanePoint(5.0 * Math.Cos(side * Math.PI / 3.0), 5.0 * Math.Sin(side * Math.PI / 3.0)))];

    /// <summary>Gives the distance between two points.</summary>
    /// <param name="from">One.</param>
    /// <param name="to">The other.</param>
    private static double Distance(PlanePoint from, PlanePoint to) => Math.Sqrt(Math.Pow(to.X - from.X, 2) + Math.Pow(to.Y - from.Y, 2));

    /// <summary>Each level has its bastions and curtain at its sizes.</summary>
    [Fact]
    public void TheFourLevelsGrow()
    {
        Assert.Empty(FortificationWalls.Parts(Hexagon, 6, 0));
        for (int level = 1; level <= 4; level++)
        {
            ImmutableArray<WallPart> parts = FortificationWalls.Parts(Hexagon, 6, level);
            WallPart[] bastions = [.. parts.Where(part => !part.Closed)];
            WallPart[] curtains = [.. parts.Where(part => part.Closed)];

            Assert.Equal(6, bastions.Length);
            Assert.Equal(level == 1 ? 0 : 1, curtains.Length);
            Assert.All(bastions, part => Assert.Equal(level >= 3 ? 0.92 : 0.48, part.Height, 9));
            Assert.All(bastions, part => Assert.Equal(level >= 3 ? 0.64 : 0.40, part.Width, 9));
            Assert.All(curtains, part => Assert.Equal(level == 4 ? 0.68 : 0.30, part.Height, 9));
            Assert.All(curtains, part => Assert.True(part.Height < bastions.Min(bastion => bastion.Height)));
        }
    }

    /// <summary>Each corner of the wall line is nine tenths of the way out.</summary>
    [Fact]
    public void TheWallLineIsInsideTheBorder()
    {
        WallPart curtain = FortificationWalls.Parts(Hexagon, 6, 2)[^1];

        Assert.All(curtain.Line, corner => Assert.Equal(4.5, Distance(default, corner), 9));
    }

    /// <summary>Each arm is its share of its own edge of an uneven hex.</summary>
    [Fact]
    public void ArmsAreSharesOfTheirOwnEdges()
    {
        PlanePoint[] ring = [new(6, 0), new(3, 4), new(-3, 5), new(-5, 0), new(-2, -4), new(3, -5)];

        foreach ((int level, double share) in new[] { (1, 0.15), (3, 0.19) })
        {
            ImmutableArray<WallPart> parts = FortificationWalls.Parts(ring, 6, level);
            ImmutableArray<PlanePoint> corners = [.. parts.Where(part => !part.Closed).Select(part => part.Line[1])];
            for (int index = 0; index < 6; index++)
            {
                Assert.Equal(share * Distance(corners[index], corners[(index + 5) % 6]), Distance(corners[index], parts[index].Line[0]), 9);
                Assert.Equal(share * Distance(corners[index], corners[(index + 1) % 6]), Distance(corners[index], parts[index].Line[2]), 9);
            }
        }
    }

    /// <summary>The outer side of a curtain is half its width out along each edge's normal, with sharp corners.</summary>
    [Fact]
    public void TheBandIsMitered()
    {
        WallPart curtain = FortificationWalls.Parts(Hexagon, 6, 4)[^1];
        WallBand band = FortificationWalls.Band(curtain);
        double apothem = 4.5 * Math.Cos(Math.PI / 6.0);

        for (int index = 0; index < 6; index++)
        {
            (PlanePoint from, PlanePoint to) = (band.Outer[index], band.Outer[(index + 1) % 6]);
            var middle = new PlanePoint((from.X + to.X) / 2.0, (from.Y + to.Y) / 2.0);
            Assert.Equal(apothem + 0.1, Distance(default, middle), 9);
            Assert.Equal(4.5 + (0.1 / Math.Cos(Math.PI / 6.0)), Distance(default, from), 9);
            Assert.True(Distance(default, band.Inner[index]) < Distance(default, curtain.Line[index]));
        }
    }

    /// <summary>The samples run along the line, and a closed part ends where it starts.</summary>
    [Fact]
    public void SamplesStepAlongEveryRun()
    {
        ImmutableArray<WallPart> parts = FortificationWalls.Parts(Hexagon, 6, 2);
        ImmutableArray<WallSample> bastion = FortificationWalls.Samples(parts[0]);
        ImmutableArray<WallSample> curtain = FortificationWalls.Samples(parts[^1]);

        Assert.Equal((2 * 8) + 1, bastion.Length);
        Assert.Equal(parts[0].Line[1], bastion[8].Center);
        Assert.Equal((6 * 8) + 1, curtain.Length);
        Assert.Equal(curtain[0].Center, curtain[^1].Center);
    }

    /// <summary>A pentagon has five bastions and a five-sided wall.</summary>
    [Fact]
    public void APentagonHasFiveBastions()
    {
        HexCell pentagon = HexGrid.Pentagons(3)[0];
        Assert.Equal(5, FortificationWalls.CornerCount(pentagon));
        Assert.Equal(6, FortificationWalls.CornerCount(HexGrid.CellAt(new LatLng(48.0, 2.0), 3)));

        ImmutableArray<WallPart> parts = FortificationWalls.Parts([.. Enumerable.Range(0, 5).Select(side => new PlanePoint(5 * Math.Cos(side * Math.Tau / 5), 5 * Math.Sin(side * Math.Tau / 5)))], FortificationWalls.CornerCount(pentagon), 4);
        Assert.Equal(6, parts.Length);
        Assert.Equal(5, parts[^1].Line.Length);
    }

    /// <summary>No part of the wall reaches past the hex's border.</summary>
    [Fact]
    public void TheWallStaysInsideTheHex()
    {
        double apothem = 5.0 * Math.Cos(Math.PI / 6.0);
        for (int level = 1; level <= 4; level++)
        {
            Assert.All(FortificationWalls.Parts(Hexagon, 6, level), part =>
            {
                WallBand band = FortificationWalls.Band(part);
                Assert.All(band.Inner.Concat(band.Outer), point =>
                {
                    for (int side = 0; side < 6; side++)
                    {
                        double angle = (side + 0.5) * Math.PI / 3.0;
                        Assert.True((point.X * Math.Cos(angle)) + (point.Y * Math.Sin(angle)) <= apothem + 1e-9);
                    }
                });
            });
        }
    }
}
