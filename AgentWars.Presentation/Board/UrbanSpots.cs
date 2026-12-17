using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>The places where an urban block can stand in each hex of a match map.</summary>
/// <remarks>
/// <para>Purpose: A hex's urban cells are tactical cells inside it, so the blocks of a match stand on them. A block stands on every standing urban cell of an explored hex, never on a cell that has a city name (its disk stands there), an airport or a seaport, or inside the coin's free circle, and no more than 24 stand in a hex. The cities that a hex has lost are the first urban cells in cell order that are neither an airport nor a seaport, named or not, which is the rubble rule of <see cref="InfraMarks"/>, so a block never stands where rubble lies. The list is prepared once because about 343 tactical cells of each hex would otherwise be read on every turn.</para>
/// <para>When to use: Prepare it once on the loading worker, and ask <see cref="Standing"/> for each explored hex of each view.</para>
/// <para>Expected outcome: Equal results when prepared twice.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UrbanSpots
{
    /// <summary>The most blocks that stand in one hex.</summary>
    public const int MostPerHex = 24;

    /// <summary>The urban cells of each hex in cell order, without airports and seaports, each with its spot or null.</summary>
    private readonly Dictionary<HexCell, ImmutableArray<HintSpot?>> _cells;

    /// <summary>Makes the list.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the prepared cells.</para>
    /// <para>When to use: By <see cref="Prepare"/>.</para>
    /// <para>Expected outcome: A list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells of each hex.</param>
    private UrbanSpots(Dictionary<HexCell, ImmutableArray<HintSpot?>> cells) => _cells = cells;

    /// <summary>Reads the urban cells of every hex that has any.</summary>
    /// <remarks>
    /// <para>Purpose: The one slow step, done once on the loading worker. An airport or seaport cell is left out of the list and not kept as an empty spot, because it does not count toward rubble. The spot is null for a cell that gets no block for another reason: a city name, the coin's free circle, or water.</para>
    /// <para>When to use: Once for a match map.</para>
    /// <para>Expected outcome: Hexes without urban cells are not in the list.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map or surface.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="surface">The surface, which places and checks the water.</param>
    public static UrbanSpots Prepare(GameMap map, MapSurface surface)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(surface);
        var cells = new Dictionary<HexCell, ImmutableArray<HintSpot?>>();
        double free = TokenPlacement.Radius + 0.3;
        foreach (StrategicHex hex in map.Hexes.Values.Where(item => item.Infrastructure.UrbanCells > 0))
        {
            WorldPoint coin = surface.Frame.WorldAt(HexGrid.Center(hex.Cell));
            ImmutableArray<HintSpot?>.Builder list = ImmutableArray.CreateBuilder<HintSpot?>();
            foreach (HexCell cell in map.Profile.Resolutions.TacticalChildrenOf(hex.Cell).Order())
            {
                if (!map.TacticalCells.TryGetValue(cell, out TacticalCell tactical) || !tactical.IsUrban || tactical.IsAirport || tactical.IsSeaport)
                {
                    continue;
                }

                list.Add(Spot(surface, cell, map.CityNames.ContainsKey(cell), coin, free));
            }

            if (list.Count > 0)
            {
                cells[hex.Cell] = list.ToImmutable();
            }
        }

        return new UrbanSpots(cells);
    }

    /// <summary>Places the block of one urban cell.</summary>
    /// <remarks>
    /// <para>Purpose: The rule that the world map and a battle share: a named cell has a disk and no block, and a block never stands under a coin.</para>
    /// <para>When to use: When preparing the blocks of a hex, or of a battle's cells.</para>
    /// <para>Expected outcome: The spot, or null when the cell is named, on water or at the pole, or when the spot lies within <paramref name="free"/> of the coin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface that the blocks stand on.</param>
    /// <param name="cell">The urban cell.</param>
    /// <param name="named">Whether the cell has a name.</param>
    /// <param name="coin">Where a coin stands that the block must stay clear of, or null.</param>
    /// <param name="free">How far the block must stay from the coin.</param>
    public static HintSpot? Spot(MapSurface surface, HexCell cell, bool named, WorldPoint? coin, double free)
    {
        HintSpot? spot = named ? null : HintPlacement.ForCell(surface, cell);
        return spot is not null && coin is { } at && Math.Sqrt(Math.Pow(spot.Point.X - at.X, 2) + Math.Pow(spot.Point.Z - at.Z, 2)) < free ? null : spot;
    }

    /// <summary>Tells whether a hex has any urban cells to show.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the changes skip every other hex.</para>
    /// <para>When to use: By the bookkeeping of the blocks.</para>
    /// <para>Expected outcome: True for a hex with urban cells that are not airports or seaports.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The hex.</param>
    public bool Has(HexCell hex) => _cells.ContainsKey(hex);

    /// <summary>Gives the blocks that stand in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Skips the first <paramref name="lost"/> urban cells, which lie in rubble, and takes the first 24 spots that are not null.</para>
    /// <para>When to use: For each explored hex of each view.</para>
    /// <para>Expected outcome: At most <see cref="MostPerHex"/> spots, empty for a hex that is not in the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<HintSpot> Standing(HexCell hex, int lost) =>
        _cells.TryGetValue(hex, out ImmutableArray<HintSpot?> list)
            ? [.. list.Skip(Math.Max(0, lost)).OfType<HintSpot>().Take(MostPerHex)]
            : [];
}
