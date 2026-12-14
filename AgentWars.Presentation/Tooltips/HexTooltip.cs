using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Presentation.Tooltips;

/// <summary>Describes a hex in Electron's words.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's strategic hex tooltip: the hex code and name, then Control, Production, Fortified, Tech, Features, Terrain, Weather and Effects, with each line left out where the reference leaves it out.</para>
/// <para>When to use: When the pointer rests on a hex of the map.</para>
/// <para>Expected outcome: A tip of the hex's lines. The tip reads only what the viewer's seat may see.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HexTooltip
{
    /// <summary>Describes one hex.</summary>
    /// <remarks>
    /// <para>Purpose: The text of the tooltip.</para>
    /// <para>When to use: Once per hex when the dwell ends.</para>
    /// <para>Expected outcome: A tip, or null for a cell that is not a hex of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">What the tooltip reads.</param>
    /// <param name="cell">The hex.</param>
    public static TipText? Describe(HexTooltipContext context, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!context.Map.Hexes.ContainsKey(cell))
        {
            return null;
        }

        List<ImmutableArray<TipRun>> sections =
        [
            HexTooltipControl.Line(context, cell),
            HexTooltipProduction.Production(context, cell),
        ];
        AddIfPresent(sections, HexTooltipProduction.Fortified(context, cell));
        AddIfPresent(sections, HexTooltipProduction.Tech(context, cell));
        AddIfPresent(sections, HexTooltipTerrain.Features(context, cell));
        sections.Add(HexTooltipTerrain.Terrain(context, cell));
        AddIfPresent(sections, HexTooltipTerrain.Weather(context, cell));
        AddIfPresent(sections, HexTooltipTerrain.Effects(context, cell));
        return HexTooltipLine.Stack(WithHeading(context, cell, sections));
    }

    private static List<ImmutableArray<TipRun>> WithHeading(HexTooltipContext context, HexCell cell, List<ImmutableArray<TipRun>> sections)
    {
        List<TipRun> heading = [];
        if (context.Codes.TryGetValue(cell, out string? code))
        {
            heading.Add(new TipRun($"({code})", TipRunStyle.Bold));
        }

        if (context.Map.Places.TryGetValue(cell, out HexPlace? place) && place.CaptionText.Length > 0)
        {
            if (heading.Count > 0)
            {
                heading.Add(new TipRun(" "));
            }

            heading.AddRange(place.Caption.Select(part => new TipRun(part.Text, part.IsHeading ? TipRunStyle.Bold : TipRunStyle.Plain, part.FlagCode)));
            return [[.. heading], .. sections];
        }

        if (heading.Count == 0)
        {
            return sections;
        }

        heading.Add(new TipRun(" "));
        return [[.. heading, .. sections[0]], .. sections.Skip(1)];
    }

    private static void AddIfPresent(List<ImmutableArray<TipRun>> sections, ImmutableArray<TipRun>? line)
    {
        if (line is { } present)
        {
            sections.Add(present);
        }
    }
}
