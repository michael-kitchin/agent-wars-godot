using System.Collections.Immutable;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Lists the panels that float over the map.</summary>
/// <remarks>
/// <para>Purpose: The fit of units keeps their hexes out from under the minimap, its row of tabs, its legend and the message dock. Each of those joins one group, and the fit reads the rectangles of the members that show, so the map needs no link to each panel.</para>
/// <para>When to use: A panel joins <see cref="Group"/> when it is made. The map's fit calls <see cref="Of"/>.</para>
/// <para>Expected outcome: The covered parts of the window.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MapCovers
{
    /// <summary>The group of the panels that float over the map.</summary>
    /// <remarks>
    /// <para>Purpose: One name for the panels and the fit.</para>
    /// <para>When to use: With <c>AddToGroup</c>.</para>
    /// <para>Expected outcome: "map-covers".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Group = "map-covers";

    /// <summary>Gives the rectangles of the panels of the group that show now.</summary>
    /// <remarks>
    /// <para>Purpose: A folded or hidden panel covers nothing, and a panel of a screen that is not shown is not visible in the tree.</para>
    /// <para>When to use: When the map frames units.</para>
    /// <para>Expected outcome: The rectangles in window pixels, empty when no panel shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">Any node in the scene tree.</param>
    public static ImmutableArray<CoveredPart> Of(Node node)
    {
        if (node.GetTree() is not { } tree)
        {
            return [];
        }

        ImmutableArray<CoveredPart>.Builder parts = ImmutableArray.CreateBuilder<CoveredPart>();
        foreach (Node member in tree.GetNodesInGroup(Group))
        {
            if (member is not Control control || !control.IsVisibleInTree())
            {
                continue;
            }

            Rect2 rect = control.GetGlobalRect();
            if (rect.HasArea())
            {
                parts.Add(new CoveredPart(rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y));
            }
        }

        return parts.ToImmutable();
    }
}
