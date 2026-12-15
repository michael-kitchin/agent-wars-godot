namespace AgentWars.Presentation.Surface;

/// <summary>The faint ripples on the sea.</summary>
/// <remarks>
/// <para>Purpose: The sea is one flat color, and faint ripples make it read as water. They are drawn by reading a small tileable noise picture twice, so this class gives how strong they are at a camera distance and makes that picture. They run at full strength up to 60 percent of the map's largest camera distance and fade to nothing at 75 percent, so the wide view, where the global map has no drawing time to spare, has none, and every region opens with them.</para>
/// <para>When to use: The strength each frame the camera moves, and the picture once for each map.</para>
/// <para>Expected outcome: A strength from 0 to 1, and 256 by 256 bytes of noise.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SeaRipples
{
    /// <summary>The side of the noise picture in texels.</summary>
    /// <remarks>
    /// <para>Purpose: Large enough for soft ripples, small enough to stay in the cache.</para>
    /// <para>When to use: By <see cref="NoiseTexture"/> and by the code that makes the texture.</para>
    /// <para>Expected outcome: 256.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int NoiseSize = 256;

    /// <summary>The share of the half range that one standard deviation of the noise takes.</summary>
    private const double ContrastShare = 0.4;

    /// <summary>The share of the largest distance up to which the ripples are at full strength.</summary>
    public const double FullUntil = 0.6;

    /// <summary>The share of the largest distance at which the ripples are gone.</summary>
    public const double GoneAt = 0.75;

    /// <summary>Gives how strong the ripples are at a camera distance.</summary>
    /// <remarks>
    /// <para>Purpose: 1 up to <see cref="FullUntil"/> of the largest distance, a straight fall to 0 at <see cref="GoneAt"/>, and 0 beyond.</para>
    /// <para>When to use: Each frame that the camera moved.</para>
    /// <para>Expected outcome: A number from 0 to 1. A largest distance that is not positive gives 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance.</param>
    /// <param name="maxDistance">The camera's largest distance on this map.</param>
    public static double Strength(double distance, double maxDistance)
    {
        if (!(maxDistance > 0.0))
        {
            return 0.0;
        }

        double share = distance / maxDistance;
        return Math.Clamp((GoneAt - share) / (GoneAt - FullUntil), 0.0, 1.0);
    }

    /// <summary>Makes the noise picture.</summary>
    /// <remarks>
    /// <para>Purpose: A gray picture that joins at its opposite edges, made from a sum of waves whose frequencies are whole numbers of periods across the picture and whose crests are bent by a wave in the other direction, so it looks like noise and not a grid. It uses no random numbers, so it is the same on every call and every machine. Its standard deviation is 0.4 of the half range, so ripples show without large flat patches, and its mean is half.</para>
    /// <para>When to use: Once for each map, then upload it as a texture with mipmaps.</para>
    /// <para>Expected outcome: <see cref="NoiseSize"/> squared bytes, row by row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static byte[] NoiseTexture()
    {
        const int size = NoiseSize;
        (int Kx, int Ky, double Phase, double Weight)[] waves = [(3, 2, 0.3, 1.0), (-5, 4, 1.7, 0.8), (7, 1, 4.1, 0.7), (2, -8, 2.2, 0.6), (9, 6, 5.0, 0.4), (-4, -11, 0.9, 0.35)];
        double[] values = new double[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                double u = x * 2.0 * Math.PI / size;
                double v = y * 2.0 * Math.PI / size;
                double warpU = u + (0.9 * Math.Sin((2.0 * v) + 1.0));
                double warpV = v + (0.9 * Math.Sin((3.0 * u) + 2.0));
                double sum = 0.0;
                foreach ((int kx, int ky, double phase, double weight) in waves)
                {
                    sum += weight * Math.Sin((kx * warpU) + (ky * warpV) + phase);
                }

                values[(y * size) + x] = sum;
            }
        }

        double mean = values.Average();
        double spread = Math.Sqrt(values.Average(value => (value - mean) * (value - mean)));
        byte[] bytes = new byte[values.Length];
        for (int index = 0; index < values.Length; index++)
        {
            double centered = (values[index] - mean) / spread * ContrastShare;
            bytes[index] = (byte)Math.Clamp(Math.Round(127.5 + (127.5 * centered)), 0.0, 255.0);
        }

        return bytes;
    }
}
