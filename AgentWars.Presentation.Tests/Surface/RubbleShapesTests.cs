using System.Collections.Immutable;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the heap shapes of rubble.</summary>
/// <remarks>
/// <para>Purpose: Every shape stays low and within one reach of its middle, so one footprint holds them all, and the shapes differ.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RubbleShapesTests
{
    /// <summary>Every corner is within the reach and no higher than the mesh's size.</summary>
    [Fact]
    public void EveryShapeStaysLowAndWithinItsReach()
    {
        for (int variant = 0; variant < HintMeshData.RubbleVariants; variant++)
        {
            Assert.All(HintMeshData.Rubble(variant), corner =>
            {
                Assert.True(Math.Sqrt((corner.X * corner.X) + (corner.Z * corner.Z)) <= HintMeshData.RubbleReach);
                Assert.True(corner.Y <= 1.0);
            });
        }
    }

    /// <summary>The footprint that the water test walks covers every shape.</summary>
    [Fact]
    public void TheFootprintCoversEveryShape()
    {
        ImmutableArray<double> reaches = HintFootprint.Reaches(HintKind.Rubble);

        for (int variant = 0; variant < HintMeshData.RubbleVariants; variant++)
        {
            Assert.All(HintMeshData.Rubble(variant), corner =>
            {
                for (int step = 0; step < reaches.Length; step++)
                {
                    double angle = step * Math.Tau / reaches.Length;
                    Assert.True((corner.X * Math.Cos(angle)) + (corner.Z * Math.Sin(angle)) <= reaches[step] + 1e-9);
                }
            });
        }
    }

    /// <summary>No two shapes are the same, and the first is the one that a kind alone gives.</summary>
    [Fact]
    public void TheShapesDiffer()
    {
        string[] shapes = [.. Enumerable.Range(0, HintMeshData.RubbleVariants).Select(variant => string.Join(';', HintMeshData.Rubble(variant)))];

        Assert.Equal(HintMeshData.RubbleVariants, shapes.Distinct().Count());
        Assert.Equal(string.Join(';', HintMeshData.Of(HintKind.Rubble)), shapes[0]);
    }
}
