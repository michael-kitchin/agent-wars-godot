using System.Collections.Immutable;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>A falling particle's place in its tile.</summary>
/// <remarks>
/// <para>Purpose: Where one streak or flake falls, and the number that sets its timing and size.</para>
/// <para>When to use: From <see cref="ParticleField.Offsets"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The place across the tile, from 0 to the tile's size.</param>
/// <param name="Z">The place down the tile.</param>
/// <param name="Seed">A share from 0 to 1.</param>
public readonly record struct ParticleSpot(double X, double Z, double Seed);

/// <summary>Where the falling rain and snow are.</summary>
/// <remarks>
/// <para>Purpose: One square tile of particles is repeated in a window of tiles around the point that the camera looks at. The window reaches at least twice a tile's size from that point, which covers the view at every zoom that shows particles.</para>
/// <para>When to use: By the client's particle nodes.</para>
/// <para>Expected outcome: The same places on every run.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ParticleField
{
    /// <summary>The width and depth of a tile in world units.</summary>
    public const double TileSize = 40.0;

    /// <summary>The tiles across and down the window.</summary>
    public const int Tiles = 5;

    /// <summary>Gives the particles of one tile for a number for each hex.</summary>
    /// <param name="perHex">The particles over one hex.</param>
    public static int CountPerTile(int perHex) => (int)Math.Round(perHex * TileSize * TileSize / WeatherLook.HexArea);

    /// <summary>Gives the places of a tile's particles.</summary>
    /// <remarks>
    /// <para>Purpose: Hashed from the text and the index, so no random generator is used.</para>
    /// <para>When to use: Once for each kind of particle.</para>
    /// <para>Expected outcome: The places.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seedText">The kind of particle.</param>
    /// <param name="count">How many.</param>
    public static ImmutableArray<ParticleSpot> Offsets(string seedText, int count) =>
        [.. Enumerable.Range(0, count).Select(index => new ParticleSpot(
            HintPlacement.Unit(seedText, index, 0) * TileSize,
            HintPlacement.Unit(seedText, index, 1) * TileSize,
            HintPlacement.Unit(seedText, index, 2)))];

    /// <summary>Gives the corner of the window around a point.</summary>
    /// <remarks>
    /// <para>Purpose: Snapped to the tile grid, so particles stay where they are while the camera moves over them.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The least X and Z of the window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lookX">The X that the camera looks at.</param>
    /// <param name="lookZ">The Z that the camera looks at.</param>
    public static (double X, double Z) WindowOrigin(double lookX, double lookZ) =>
        ((Math.Floor(lookX / TileSize) - (Tiles / 2)) * TileSize, (Math.Floor(lookZ / TileSize) - (Tiles / 2)) * TileSize);
}
