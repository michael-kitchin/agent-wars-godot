using System.Globalization;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>The glowing cinder sides of the rubble heaps.</summary>
/// <remarks>
/// <para>Purpose: Some sides of each heap glow like embers and the rest keep the building gray, in a mix that stays the same every time a hex is drawn. The client's <c>hint_rubble.gdshader</c> picks the sides and pulses them as the clearance lights pulse.</para>
/// <para>When to use: When heaps are drawn.</para>
/// <para>Expected outcome: Constants and a seed for each heap.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RubbleCinders
{
    /// <summary>The share of a heap's sides that glow.</summary>
    public const double Share = 0.4;

    /// <summary>The glowing orange of a cinder.</summary>
    public static readonly RgbColor Color = new(0xFF, 0x6A, 0x14);

    /// <summary>The least brightness of a pulsing cinder.</summary>
    public const double Floor = 0.45;

    /// <summary>The brightness of a cinder held steady under Reduce motion.</summary>
    public const double SteadyBrightness = 0.75;

    /// <summary>Gives a heap's seed, from 0 up to 1, which picks its glowing sides and their pulse.</summary>
    /// <remarks>
    /// <para>Purpose: A heap's place comes from its cell, so a seed from its place keeps the same heap glowing the same way.</para>
    /// <para>When to use: Once for each heap drawn.</para>
    /// <para>Expected outcome: The same value for the same place, on every machine.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null spot.</para>
    /// </remarks>
    /// <param name="heap">The heap.</param>
    public static double Seed(HintSpot heap)
    {
        ArgumentNullException.ThrowIfNull(heap);
        return HintPlacement.Unit(string.Create(CultureInfo.InvariantCulture, $"{heap.Point.X:F4}:{heap.Point.Z:F4}:cinder"), heap.Variant, 0);
    }
}
