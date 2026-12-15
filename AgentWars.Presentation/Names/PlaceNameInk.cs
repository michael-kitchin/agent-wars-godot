using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Names;

/// <summary>The ink and the halo of one family of names.</summary>
/// <remarks>
/// <para>Purpose: A name is its ink over a halo. The halo keeps the name readable on any ground.</para>
/// <para>When to use: Read from <see cref="PlaceNameColors"/>.</para>
/// <para>Expected outcome: Opaque colors, with the halo's opacity apart.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Ink">The color of the letters.</param>
/// <param name="Halo">The color of the halo.</param>
/// <param name="HaloOpacity">How opaque the halo is, from 0 to 1.</param>
public sealed record PlaceNameInk(RgbColor Ink, RgbColor Halo, double HaloOpacity);
