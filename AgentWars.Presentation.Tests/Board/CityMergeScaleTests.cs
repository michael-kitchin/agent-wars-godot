using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests when city blocks merge.</summary>
/// <remarks>
/// <para>Purpose: Proves the boundaries, the hold, the close view rule, the street lines and the growth.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CityMergeScaleTests
{
    /// <summary>The square size of Western Europe, in world units.</summary>
    private const double WesternEurope = 0.239;

    /// <summary>A distance well outside the close view, where only the square size decides.</summary>
    private const double Far = 400.0;

    /// <summary>Each boundary gives the finer step at it and the coarser one just below.</summary>
    [Theory]
    [InlineData(15.0, 1, 2)]
    [InlineData(8.0, 2, 3)]
    [InlineData(5.0, 3, 4)]
    [InlineData(3.3, 4, 6)]
    [InlineData(2.5, 6, 8)]
    public void EveryBoundaryHasTwoSides(double boundary, int at, int below)
    {
        Assert.Equal(at, CityMergeScale.TableStep(boundary, Far));
        Assert.Equal(below, CityMergeScale.TableStep(boundary - 0.001, Far));
    }

    /// <summary>A coarser step applies at once, and a finer one only a hold past the boundary.</summary>
    [Theory]
    [InlineData(8.0, 3, 2, 0.8)]
    [InlineData(5.0, 4, 3, 0.5)]
    [InlineData(3.3, 6, 4, 0.33)]
    [InlineData(2.5, 8, 6, 0.25)]
    [InlineData(15.0, 2, 1, 1.0)]
    public void AFinerStepWaitsForTheHold(double boundary, int coarse, int fine, double hold)
    {
        Assert.Equal(coarse, CityMergeScale.StepFor(boundary - 0.001, Far, fine));
        Assert.Equal(coarse, CityMergeScale.StepFor(boundary + hold - 0.001, Far, coarse));
        Assert.Equal(fine, CityMergeScale.StepFor(boundary + hold + 0.001, Far, coarse));
    }

    /// <summary>A small window that zooms in from the widest step lands on single blocks.</summary>
    [Fact]
    public void ASmallWindowReturnsToSingleBlocks()
    {
        int step = CityMergeScale.StepFor(CityMergeScale.SquarePixels(WesternEurope, 250.0, 480.0), 250.0, null);
        Assert.Equal(8, step);

        for (double distance = 250.0; distance >= CameraPose.MinDistance; distance -= 1.0)
        {
            step = CityMergeScale.StepFor(CityMergeScale.SquarePixels(WesternEurope, distance, 480.0), distance, step);
        }

        Assert.Equal(1, step);
    }

    /// <summary>Nothing merges in the close view, from any earlier step, except inside the hold at its far end.</summary>
    [Fact]
    public void TheCloseViewNeverMerges()
    {
        double inHold = CityMergeScale.MergePixels * CityMergeScale.CloseEnd / (CityMergeScale.MergePixels + 1.0);
        foreach (double square in (double[])[0.18, 0.239, 0.32, 0.45, 0.60])
        {
            foreach (double height in (double[])[480.0, 720.0, 1080.0, 1440.0, 2160.0])
            {
                for (double distance = CameraPose.MinDistance; distance <= CityMergeScale.CloseEnd; distance += 0.1)
                {
                    double pixels = CityMergeScale.SquarePixels(square, distance, height);
                    Assert.Equal(1, CityMergeScale.TableStep(pixels, distance));
                    foreach (int before in CityMergeScale.Steps)
                    {
                        int after = CityMergeScale.StepFor(pixels, distance, before);
                        bool held = distance > inHold && before > 1 && CityMergeScale.NearPixels(pixels, distance) < CityMergeScale.MergePixels + 1.0;
                        if (held)
                        {
                            // Inside the hold a merged step may stay, and it never gets coarser.
                            Assert.InRange(after, 2, before);
                        }
                        else
                        {
                            Assert.Equal(1, after);
                        }
                    }
                }
            }
        }

        Assert.True(inHold > 22.2);
    }

    /// <summary>The street lines are full at the nearest zoom and gone wherever anything merges.</summary>
    [Fact]
    public void TheStreetLinesAreGoneBeforeAnythingMerges()
    {
        foreach (double height in (double[])[480.0, 1080.0, 2160.0])
        {
            Assert.Equal(1.0, CityMergeScale.LineStrength(CityMergeScale.SquarePixels(WesternEurope, 20.0, height), 20.0), 10);
            for (double distance = 20.0; distance < 260.0; distance += 0.5)
            {
                double pixels = CityMergeScale.SquarePixels(WesternEurope, distance, height);
                if (CityMergeScale.TableStep(pixels, distance) > 1)
                {
                    Assert.Equal(0.0, CityMergeScale.LineStrength(pixels, distance));
                }
            }
        }

        Assert.Equal(0.0, CityMergeScale.LineStrength(15.0, Far));
        Assert.Equal(0.5, CityMergeScale.LineStrength((15.0 + (15.0 / 0.79)) / 2.0, Far), 10);
        Assert.Equal(1.0, CityMergeScale.LineStrength(31.0, 20.0));
    }

    /// <summary>Western Europe at 1080 pixels merges as the distance grows.</summary>
    [Theory]
    [InlineData(20.0, 1)]
    [InlineData(30.0, 2)]
    [InlineData(60.0, 3)]
    [InlineData(80.0, 4)]
    [InlineData(100.0, 6)]
    [InlineData(209.0, 8)]
    public void WesternEuropeMergesWithDistance(double distance, int step) =>
        Assert.Equal(step, CityMergeScale.TableStep(CityMergeScale.SquarePixels(WesternEurope, distance, 1080.0), distance));

    /// <summary>Lights and plumes grow to the fourth step and a hex has fewer plumes as they grow.</summary>
    [Fact]
    public void MarksGrowAndPlumesThin()
    {
        Assert.Equal([1.0, 1.45, 1.9, 2.35, 2.35, 2.35], CityMergeScale.Steps.Select(step => Math.Round(CityMergeScale.Growth(step), 10)));
        Assert.Equal([6, 3, 2, 1, 1, 1], CityMergeScale.Steps.Select(CityMergeScale.PlumesPerHex));
    }
}
