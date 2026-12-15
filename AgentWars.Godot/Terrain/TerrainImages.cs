using System.Runtime.InteropServices;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The four images that the terrain shader reads.</summary>
/// <remarks>
/// <para>Purpose: Holds the images made on the worker until the main thread turns them into textures. Heights are 16-bit and red only, cover and cell numbers are two bytes a texel, and the shore is one byte on a grid a quarter of the size. Heights and cover have mipmaps, the others do not.</para>
/// <para>When to use: Made by <see cref="Create"/> on a worker, used once by <see cref="TerrainView"/>.</para>
/// <para>Expected outcome: Three images of the frame's size and the coarse shore grid.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Heights">The heights, meters plus 12,000.</param>
/// <param name="Cover">Water share and border distance.</param>
/// <param name="CellNumbers">The cell number of each texel.</param>
/// <param name="Shore">The distance from each coarse texel to land, one byte, from <see cref="ShoreDistanceGrid"/>.</param>
internal sealed record TerrainImages(Image Heights, Image Cover, Image CellNumbers, Image Shore)
{
    /// <summary>How many texels of the surface make one texel of the shore grid along each side.</summary>
    private const int ShoreFactor = 4;

    /// <summary>Makes the images of a surface.</summary>
    /// <remarks>
    /// <para>Purpose: Each image and its mipmaps are made in one engine call under the gate, so closing waits for one image at most.</para>
    /// <para>When to use: On the loading worker.</para>
    /// <para>Expected outcome: The images, or null when the program is closing or the work was cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface.</param>
    /// <param name="gate">The gate for engine calls.</param>
    /// <param name="cancellation">The cancellation of the work.</param>
    public static TerrainImages? Create(MapSurface surface, EngineGate gate, CancellationToken cancellation)
    {
        int width = surface.Frame.Columns;
        int height = surface.Frame.Rows;
        byte[] heightBytes = MemoryMarshal.AsBytes(surface.Heights.Span).ToArray();
        byte[] coverBytes = BytesOf(surface.Cover);
        byte[] numberBytes = BytesOf(surface.CellNumbers);
        Image? heights = gate.TryRun(() => Make(width, height, true, Image.Format.R16, heightBytes), cancellation);
        if (heights is null)
        {
            return null;
        }

        Image? cover = gate.TryRun(() => Make(width, height, true, Image.Format.Rg8, coverBytes), cancellation);
        if (cover is null)
        {
            return null;
        }

        Image? numbers = gate.TryRun(() => Make(width, height, false, Image.Format.Rg8, numberBytes), cancellation);
        if (numbers is null)
        {
            return null;
        }

        byte[] shoreBytes = ShoreDistanceGrid.Build(surface, ShoreFactor, SeaLook.ShallowWidth, out int shoreColumns, out int shoreRows);
        Image? shore = gate.TryRun(() => Make(shoreColumns, shoreRows, false, Image.Format.R8, shoreBytes), cancellation);
        return shore is null ? null : new TerrainImages(heights, cover, numbers, shore);
    }

    /// <summary>Frees the images once their textures are uploaded.</summary>
    /// <remarks>
    /// <para>Purpose: The textures hold their own copy on the graphics card, and the images would otherwise keep about 400 MB of the global map in memory for as long as the scene lives.</para>
    /// <para>When to use: Right after the three textures are made, on the main thread.</para>
    /// <para>Expected outcome: The images are disposed and must not be read again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Release()
    {
        Heights.Dispose();
        Cover.Dispose();
        CellNumbers.Dispose();
        Shore.Dispose();
    }

    /// <summary>Gives the bytes of a surface array without a copy when an array backs it.</summary>
    /// <remarks>
    /// <para>Purpose: The engine copies the bytes into its own image, so a second managed copy of about 100 MB per image on the global map is waste.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: The whole backing array, or a copy when the memory is a slice or has no array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="memory">The surface's bytes.</param>
    private static byte[] BytesOf(ReadOnlyMemory<byte> memory) =>
        MemoryMarshal.TryGetArray(memory, out ArraySegment<byte> segment) && segment.Offset == 0 && segment.Count == segment.Array!.Length ? segment.Array : memory.ToArray();

    /// <summary>Makes one image, with mipmaps when asked.</summary>
    /// <remarks>
    /// <para>Purpose: The engine call that the gate wraps.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: An image.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="width">The width in texels.</param>
    /// <param name="height">The height in texels.</param>
    /// <param name="mipmaps">Whether to make mipmaps.</param>
    /// <param name="format">The pixel format.</param>
    /// <param name="data">The bytes.</param>
    private static Image Make(int width, int height, bool mipmaps, Image.Format format, byte[] data)
    {
        Image image = Image.CreateFromData(width, height, false, format, data);
        if (mipmaps)
        {
            image.GenerateMipmaps();
        }

        return image;
    }
}
