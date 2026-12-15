namespace AgentWars.Presentation.Surface;

/// <summary>Makes gray noise pictures that join at their opposite edges.</summary>
/// <remarks>
/// <para>Purpose: The sea's ripples and the ground's detail are both a sum of sine waves whose frequencies are whole numbers per picture, bent by a small warp, and then centered and scaled to a chosen contrast. Making them in one place keeps their bytes the same wherever they are used.</para>
/// <para>When to use: By <see cref="SeaRipples"/> and <see cref="GroundDetail"/>.</para>
/// <para>Expected outcome: A square picture of one byte a texel, with a mean of 127.5 unless the contrast clips it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TileableNoise
{
    /// <summary>Makes the picture.</summary>
    /// <remarks>
    /// <para>Purpose: Sums the waves over a warped plane, subtracts the mean, divides by the spread, and maps one spread to <paramref name="contrastShare"/> of the half range.</para>
    /// <para>When to use: Once for each noise texture.</para>
    /// <para>Expected outcome: <paramref name="size"/> squared bytes, row by row. The same input always gives the same bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="size">The picture's width and height in texels.</param>
    /// <param name="waves">The whole-number frequencies along each axis, the phase and the weight of each wave.</param>
    /// <param name="contrastShare">The share of the half range that one standard deviation takes.</param>
    public static byte[] Make(int size, (int Kx, int Ky, double Phase, double Weight)[] waves, double contrastShare)
    {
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
            double centered = (values[index] - mean) / spread * contrastShare;
            bytes[index] = (byte)Math.Clamp(Math.Round(127.5 + (127.5 * centered)), 0.0, 255.0);
        }

        return bytes;
    }
}
