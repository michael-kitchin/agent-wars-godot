using System.Security.Cryptography;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the tileable noise of the sea's ripples and the ground's detail.</summary>
/// <remarks>
/// <para>Purpose: The ripples must stay byte for byte as they were when the generator moved, and the ground's detail must average to one half and join at its edges.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TileableNoiseTests
{
    /// <summary>The SHA-256 of the ripple noise as it was before the generator moved.</summary>
    private const string RippleHash = "25F5CE4E8D280E788CD5C5A12DB6E6C5551BFDC60966A12C49A9CFF87D71FAF2";

    /// <summary>The ripple noise has the bytes it always had.</summary>
    /// <remarks>
    /// <para>Purpose: Moving the generator must not change how the sea looks.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The hash is equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRippleBytesAreUnchanged()
    {
        string hash = Convert.ToHexString(SHA256.HashData(SeaRipples.NoiseTexture()));
        Assert.True(RippleHash == hash, hash);
    }

    /// <summary>The ground's detail averages to one half.</summary>
    /// <remarks>
    /// <para>Purpose: A pattern that varies a color by a straight function of the noise keeps the color's average only if the noise's mean is one half.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A mean of 127.5 within 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGroundDetailAveragesToOneHalf()
    {
        byte[] bytes = GroundDetail.NoiseTexture();

        Assert.Equal(GroundDetail.Size * GroundDetail.Size, bytes.Length);
        Assert.InRange(bytes.Average(value => (double)value), 125.5, 129.5);
    }

    /// <summary>The ground's detail joins at its opposite edges.</summary>
    /// <remarks>
    /// <para>Purpose: A repeated texture must show no line where one copy meets the next.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The mean difference across each seam is no larger than between neighbors inside, within a tenth.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGroundDetailJoinsAtItsEdges()
    {
        byte[] bytes = GroundDetail.NoiseTexture();
        int size = GroundDetail.Size;
        double inside = 0.0;
        double across = 0.0;
        for (int index = 0; index < size; index++)
        {
            for (int x = 0; x < size - 1; x++)
            {
                inside += Math.Abs(bytes[(index * size) + x] - bytes[(index * size) + x + 1]);
                inside += Math.Abs(bytes[(x * size) + index] - bytes[((x + 1) * size) + index]);
            }

            across += Math.Abs(bytes[(index * size) + size - 1] - bytes[index * size]);
            across += Math.Abs(bytes[((size - 1) * size) + index] - bytes[index]);
        }

        Assert.True((across / (2 * size)) <= (inside / (2 * size * (size - 1))) * 1.1 + 0.1);
    }
}

