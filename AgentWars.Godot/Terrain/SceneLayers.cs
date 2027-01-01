using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>The layers of a map scene, each listed under what it follows.</summary>
/// <remarks>
/// <para>Purpose: A scene's layers follow the relief, the palette and the MAP EFFECTS rows. This keeps one list for each, in the order the layers were added.</para>
/// <para>When to use: One for each <see cref="MapScene"/>.</para>
/// <para>Expected outcome: Each call reaches every layer that follows that thing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SceneLayers
{
    /// <summary>The layers that follow the relief.</summary>
    private readonly List<IGroundLayer> _layers = [];

    /// <summary>The layers that take their colors from the palette.</summary>
    private readonly List<IPaletteLayer> _palettes = [];

    /// <summary>The layers that show a visual effect.</summary>
    private readonly List<ILookSwitchLayer> _switches = [];

    /// <summary>Adds a layer that follows the relief, and the palette and the rows when it says so.</summary>
    /// <param name="layer">The layer.</param>
    public void Add(IGroundLayer layer)
    {
        _layers.Add(layer);
        if (layer is IPaletteLayer palette)
        {
            _palettes.Add(palette);
        }

        if (layer is ILookSwitchLayer switched)
        {
            _switches.Add(switched);
        }
    }

    /// <summary>Adds a layer that stands on no ground and follows only the rows.</summary>
    /// <param name="layer">The layer.</param>
    public void AddSwitched(ILookSwitchLayer layer) => _switches.Add(layer);

    /// <summary>Lets every layer follow the relief.</summary>
    /// <param name="ground">The drawn ground.</param>
    public void Refresh(DrawnGround ground)
    {
        foreach (IGroundLayer layer in _layers)
        {
            layer.Refresh(ground);
        }
    }

    /// <summary>Colors the layers again from the palette in force.</summary>
    public void Repaint()
    {
        foreach (IPaletteLayer layer in _palettes)
        {
            layer.Repaint();
        }
    }

    /// <summary>Lets the layers follow the MAP EFFECTS rows.</summary>
    public void ApplySwitches()
    {
        foreach (ILookSwitchLayer layer in _switches)
        {
            layer.ApplySwitches();
        }
    }
}
