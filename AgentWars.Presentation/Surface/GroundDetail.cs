namespace AgentWars.Presentation.Surface;

/// <summary>The noise that the ground's materials are drawn from.</summary>
/// <remarks>
/// <para>Purpose: One tileable gray picture that every ground material reads at its own scale. Its mean is one half, so a pattern that varies a color by a straight function of it keeps the color's average, and its mipmaps average the pattern to that mean at far views, where it would otherwise shimmer.</para>
/// <para>When to use: Once when the terrain is built.</para>
/// <para>Expected outcome: 256 by 256 bytes with a mean of 127.5.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class GroundDetail
{
    /// <summary>The picture's width and height.</summary>
    public const int Size = 256;

    /// <summary>The share of the half range that one standard deviation takes.</summary>
    private const double ContrastShare = 0.45;

    /// <summary>Makes the picture.</summary>
    /// <remarks>
    /// <para>Purpose: Its own waves, so it does not look like the sea's ripples.</para>
    /// <para>When to use: Once when the terrain is built.</para>
    /// <para>Expected outcome: Equal bytes on every call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static byte[] NoiseTexture() =>
        TileableNoise.Make(Size, [(2, 3, 1.1, 1.0), (-4, 3, 0.4, 0.85), (5, -2, 2.9, 0.7), (3, 7, 4.4, 0.55), (-8, 5, 3.3, 0.4), (10, 2, 0.2, 0.3), (-6, -9, 5.4, 0.25)], ContrastShare);
}
