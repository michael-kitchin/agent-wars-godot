using System.Collections.Immutable;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>The triangles of one color in a mesh of walls.</summary>
/// <param name="Color">The paint's color.</param>
/// <param name="Snow">Whether snow may lie on it.</param>
/// <param name="Triangles">Three corners for each triangle.</param>
public readonly record struct WallSurface(RgbColor Color, bool Snow, ImmutableArray<HintPoint> Triangles);

/// <summary>Sorts the triangles of many walls into the surfaces of one mesh.</summary>
/// <remarks>
/// <para>Purpose: A paint has one color. Every side of every wall is the same stone (<see cref="WallDimensions.SideColor"/>), and the tops are a surface for each controller's color.</para>
/// <para>When to use: Make one for each mesh, <see cref="Add"/> every part, then read <see cref="Surfaces"/>.</para>
/// <para>Expected outcome: One stone surface for the sides, and one for the tops of each color, which take no snow so that the color stays in a snow hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WallSurfaces
{
    private readonly List<HintPoint> _sides = [];
    private readonly Dictionary<RgbColor, List<HintPoint>> _tops = [];
    private readonly List<RgbColor> _order = [];

    /// <summary>Adds one part of a wall.</summary>
    /// <param name="solid">The part's triangles.</param>
    /// <param name="controller">The color of the side that controls the hex.</param>
    public void Add(WallSolid solid, RgbColor controller)
    {
        if (!_tops.TryGetValue(controller, out List<HintPoint>? tops))
        {
            tops = [];
            _tops[controller] = tops;
            _order.Add(controller);
        }

        tops.AddRange(solid.Caps);
        _sides.AddRange(solid.Sides);
    }

    /// <summary>Gives the surfaces that have triangles, the stone first and then the tops in the order that their colors were added.</summary>
    public IEnumerable<WallSurface> Surfaces()
    {
        if (_sides.Count > 0)
        {
            yield return new WallSurface(WallDimensions.SideColor, true, [.. _sides]);
        }

        foreach (RgbColor color in _order)
        {
            if (_tops[color].Count > 0)
            {
                yield return new WallSurface(color, false, [.. _tops[color]]);
            }
        }
    }
}
