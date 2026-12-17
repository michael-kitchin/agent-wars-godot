namespace AgentWars.Presentation.Surface;

/// <summary>Decides when a coin's symbol stands raised and when it lies flat.</summary>
/// <remarks>
/// <para>Purpose: The raised symbol costs geometry, and its details break up when the coin is small. So it shows from <see cref="OnPixels"/> of the coin's screen diameter, and the flat picture shows below <see cref="OffPixels"/>. Between the two the answer stays as it was, so a coin at the edge does not flicker.</para>
/// <para>When to use: Each frame, with <see cref="CoinBadgeSize.CoinPixels"/>.</para>
/// <para>Expected outcome: The new state of the band. At a viewport 1,080 pixels high, on at a camera distance of about 180 or nearer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SymbolDetail
{
    /// <summary>The coin size at which the raised symbol turns on.</summary>
    public const double OnPixels = 44.0;

    /// <summary>The coin size below which the raised symbol turns off.</summary>
    public const double OffPixels = 36.0;

    /// <summary>Gives whether symbols stand raised.</summary>
    /// <remarks>
    /// <para>Purpose: The hysteresis of the band.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True at or above 44 px, false below 36 px, and <paramref name="wasRaised"/> between.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wasRaised">Whether they stood raised before.</param>
    /// <param name="coinPixels">The coin's diameter on the screen.</param>
    public static bool Raised(bool wasRaised, double coinPixels)
    {
        if (coinPixels >= OnPixels)
        {
            return true;
        }

        return coinPixels >= OffPixels && wasRaised;
    }
}
