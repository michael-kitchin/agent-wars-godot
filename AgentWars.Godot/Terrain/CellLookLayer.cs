using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>The two small textures that give each hex its colors, fog and selection.</summary>
/// <remarks>
/// <para>Purpose: Uploads <c>cell_colors</c> and <c>cell_flags</c> to the terrain material, updates only the flags texture when the selection changes, and both when territory changes.</para>
/// <para>When to use: Make one on the main thread after the terrain is built.</para>
/// <para>Expected outcome: The shader reads each hex's look by its cell number.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class CellLookLayer
{
    /// <summary>The image behind the flags texture.</summary>
    /// <remarks>
    /// <para>Purpose: Kept so that <c>ImageTexture.Update</c> can reuse it.</para>
    /// <para>When to use: By <see cref="UpdateFlags"/>.</para>
    /// <para>Expected outcome: One row of RGBA texels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Image _flagsImage;

    /// <summary>The image behind the colors texture.</summary>
    /// <remarks>
    /// <para>Purpose: Kept so that <c>ImageTexture.Update</c> can reuse it.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: Three rows of RGBA texels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Image _colorsImage;

    /// <summary>The colors texture.</summary>
    /// <remarks>
    /// <para>Purpose: Updated in place when territory changes.</para>
    /// <para>When to use: By <see cref="Update"/>.</para>
    /// <para>Expected outcome: The texture that the material holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ImageTexture _colorsTexture;

    /// <summary>The flags texture.</summary>
    /// <remarks>
    /// <para>Purpose: Updated in place.</para>
    /// <para>When to use: By <see cref="UpdateFlags"/>.</para>
    /// <para>Expected outcome: The texture that the material holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ImageTexture _flagsTexture;

    /// <summary>Uploads the textures to a material.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the two textures from encoded bytes and sets them as uniforms.</para>
    /// <para>When to use: Once, after <see cref="TerrainView.Build"/>.</para>
    /// <para>Expected outcome: A layer that holds the flags texture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="material">The terrain material.</param>
    /// <param name="colors">The color bytes from <c>CellLookTable.EncodeColors</c>.</param>
    /// <param name="flags">The flag bytes from <c>CellLookTable.EncodeFlags</c>.</param>
    public CellLookLayer(ShaderMaterial material, byte[] colors, byte[] flags)
    {
        int width = flags.Length / 4;
        _colorsImage = Image.CreateFromData(width, 3, false, Image.Format.Rgba8, colors);
        _colorsTexture = ImageTexture.CreateFromImage(_colorsImage);
        material.SetShaderParameter("cell_colors", _colorsTexture);
        _flagsImage = Image.CreateFromData(width, 1, false, Image.Format.Rgba8, flags);
        _flagsTexture = ImageTexture.CreateFromImage(_flagsImage);
        material.SetShaderParameter("cell_flags", _flagsTexture);
        material.SetShaderParameter("explored_sea", ToColor(AgentWars.Presentation.Map.TerrainPalette.ExploredSea));
        material.SetShaderParameter("unexplored_sea", ToColor(AgentWars.Presentation.Map.TerrainPalette.UnexploredSea));
    }

    private static Color ToColor(AgentWars.Presentation.Map.RgbColor color) => new(color.R / 255f, color.G / 255f, color.B / 255f);

    /// <summary>Replaces the flags and updates the texture in place.</summary>
    /// <remarks>
    /// <para>Purpose: A click changes only the selection, so only this texture is updated.</para>
    /// <para>When to use: When the selection or the fog changes.</para>
    /// <para>Expected outcome: The shader shows the new flags in the next frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flags">The flag bytes, the same length as before.</param>
    public void UpdateFlags(byte[] flags)
    {
        _flagsImage.SetData(flags.Length / 4, 1, false, Image.Format.Rgba8, flags);
        _flagsTexture.Update(_flagsImage);
    }

    /// <summary>Replaces the colors and the flags and updates both textures in place.</summary>
    /// <remarks>
    /// <para>Purpose: Territory changes during a match, and a new view can change the fog.</para>
    /// <para>When to use: When a view arrives.</para>
    /// <para>Expected outcome: The shader shows the new looks in the next frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="colors">The color bytes, the same length as before.</param>
    /// <param name="flags">The flag bytes, the same length as before.</param>
    public void Update(byte[] colors, byte[] flags)
    {
        _colorsImage.SetData(flags.Length / 4, 3, false, Image.Format.Rgba8, colors);
        _colorsTexture.Update(_colorsImage);
        UpdateFlags(flags);
    }
}
