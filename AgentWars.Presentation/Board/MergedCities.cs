using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>The merged blocks and heaps of a match map, at every step above 1.</summary>
/// <remarks>
/// <para>Purpose: The groups of every hex are cut and fitted once, on the loading worker, so that a turn only chooses which of them show.</para>
/// <para>When to use: Prepare one beside <see cref="UrbanSpots"/> for a strategic map. Battles have none. After the preparation, only one thread asks.</para>
/// <para>Expected outcome: The same answers for the same hex, step and losses.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MergedCities
{
    /// <summary>The factor on the height of a merged block whose highest member is low.</summary>
    public const double LowHeight = 0.7;

    /// <summary>The factor for a medium one.</summary>
    public const double MediumHeight = 1.0;

    /// <summary>The factor for a high one.</summary>
    public const double HighHeight = 1.35;

    /// <summary>The least height of a merged block as a share of its shorter side, so that a wide group of low blocks never becomes a slab.</summary>
    public const double LeastHeightShare = 0.35;

    /// <summary>The highest that <see cref="LeastHeightShare"/> raises a block, in world units, which is below every high merged block.</summary>
    public const double MostRaisedHeight = 0.6;

    /// <summary>The prepared city.</summary>
    private readonly UrbanSpots _spots;

    /// <summary>The groups of each hex at each step.</summary>
    private readonly Dictionary<(int Step, HexCell Hex), HexGroups> _groups;

    /// <summary>The last answer for each hex and step, because lights and smoke ask for every damaged hex again with each board.</summary>
    private readonly Dictionary<(int Step, HexCell Hex), (int Lost, Shown Value)> _shown = [];

    /// <summary>Keeps the prepared groups.</summary>
    /// <param name="spots">The prepared city.</param>
    /// <param name="groups">The groups of each hex at each step.</param>
    private MergedCities(UrbanSpots spots, Dictionary<(int Step, HexCell Hex), HexGroups> groups)
    {
        _spots = spots;
        _groups = groups;
    }

    /// <summary>The side of a typical street square of the map (<see cref="UrbanSpots.SquareSize"/>).</summary>
    public double SquareSize => _spots.SquareSize;

    /// <summary>Cuts and fits the groups of every hex at every step above 1.</summary>
    /// <remarks>
    /// <para>Purpose: The slow step, done once.</para>
    /// <para>When to use: On the loading worker, after <see cref="UrbanSpots.Prepare"/>.</para>
    /// <para>Expected outcome: The merged cities of the map.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="surface">The surface, for water.</param>
    /// <param name="spots">The prepared city.</param>
    public static MergedCities Prepare(MapSurface surface, UrbanSpots spots)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(spots);
        var groups = new Dictionary<(int Step, HexCell Hex), HexGroups>();
        foreach (PreparedHex hex in spots.Hexes)
        {
            foreach (int step in CityMergeScale.Steps.Skip(1))
            {
                ImmutableArray<MergedGroup> cut = MergedGroupCutter.Cut(surface, spots, hex.Hex, step);
                if (!cut.IsEmpty)
                {
                    groups[(step, hex.Hex)] = HexGroups.Of(hex.Hex, step, cut);
                }
            }
        }

        return new MergedCities(spots, groups);
    }

    /// <summary>Gives the merged blocks and heaps of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The merged form of <see cref="UrbanSpots.Standing"/> and <see cref="UrbanSpots.Fallen"/>.</para>
    /// <para>When to use: For each explored hex, for each step above 1.</para>
    /// <para>Expected outcome: The blocks as <see cref="UrbanBlocks.Standing"/> and the heaps as <see cref="UrbanBlocks.Fallen"/>, both empty for a hex without urban cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public UrbanBlocks Blocks(int step, HexCell hex, int lost) => Of(step, hex, lost).Drawn;

    /// <summary>Gives the clearance lights of a hex at a step.</summary>
    /// <remarks>
    /// <para>Purpose: The merged form of <see cref="UrbanSpots.Lights"/>: the tallest high merged blocks carry the lights, at most <see cref="CityLightLook.MostPerHex"/> in a hex, with ties broken by a hash of the group, so that a block that turns into a heap passes its light on.</para>
    /// <para>When to use: For each explored hex, for each step above 1.</para>
    /// <para>Expected outcome: No light for a hex without a high merged block.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<CityLight> Lights(int step, HexCell hex, int lost)
    {
        Shown shown = Of(step, hex, lost);
        return
        [
            .. shown.Blocks
                .Where(block => block.Spot.Variant == HintMeshData.SteppedVariant)
                .Select(block => (Block: block, Text: $"{hex}:{step}:{_groups[(step, hex)].Groups[block.Group].Column}:{_groups[(step, hex)].Groups[block.Group].Row}:light"))
                .OrderByDescending(pick => pick.Block.Spot.Scale * pick.Block.Spot.Height)
                .ThenBy(pick => HintPlacement.Unit(pick.Text, 0, 0))
                .Take(CityLightLook.MostPerHex)
                .Select(pick => CityLightLook.On(pick.Block.Tallest, pick.Text, pick.Block.Spot) with { Block = pick.Block.Spot }),
        ];
    }

    /// <summary>Gives the merged heaps that smoke may rise from.</summary>
    /// <remarks>
    /// <para>Purpose: The merged form of <see cref="UrbanSpots.Smoking"/>: a heap under the hex's piece gives no smoke while another can. A heap keeps the number of its group, so that its plume stays when another heap is added.</para>
    /// <para>When to use: For each explored hex that lost a city, for each step above 1.</para>
    /// <para>Expected outcome: Each heap with its group's number, none for a hex without a merged heap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    public ImmutableArray<(int Group, HintSpot Heap)> Smoking(int step, HexCell hex, int lost)
    {
        ImmutableArray<(int Group, HintSpot Heap)> heaps = Of(step, hex, lost).Heaps;
        if (heaps.IsEmpty)
        {
            return heaps;
        }

        WorldPoint coin = _spots.Of(hex)!.Coin;
        ImmutableArray<(int Group, HintSpot Heap)> beside = [.. heaps.Where(heap => !UrbanSpots.IsUnderPiece(coin, heap.Heap.Point))];
        return beside.IsEmpty ? heaps : beside;
    }

    /// <summary>Gives the height factor of a merged block of a level.</summary>
    /// <param name="level">The highest level of the group's standing blocks.</param>
    private static double FactorOf(HintLevel level) => level switch
    {
        HintLevel.Low => LowHeight,
        HintLevel.Medium => MediumHeight,
        _ => HighHeight,
    };

    /// <summary>Gives what a hex shows at a step, from the last answer when its losses are the same.</summary>
    /// <param name="step">The step.</param>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    private Shown Of(int step, HexCell hex, int lost)
    {
        if (_shown.TryGetValue((step, hex), out (int Lost, Shown Value) last) && last.Lost == lost)
        {
            return last.Value;
        }

        Shown value = _groups.TryGetValue((step, hex), out HexGroups? groups) ? Choose(_spots.Of(hex)!, groups, lost) : Shown.None;
        _shown[(step, hex)] = (lost, value);
        return value;
    }

    /// <summary>Chooses the blocks and heaps of a hex for a number of losses.</summary>
    /// <param name="prepared">The hex.</param>
    /// <param name="hex">Its groups.</param>
    /// <param name="lost">The cities that it has lost.</param>
    private static Shown Choose(PreparedHex prepared, HexGroups hex, int lost)
    {
        bool[] fallen = MergedRubble.Heaps(hex.Squares, hex.Ties, lost);
        ImmutableArray<MergedBlock>.Builder blocks = ImmutableArray.CreateBuilder<MergedBlock>();
        ImmutableArray<(int Group, HintSpot Heap)>.Builder heaps = ImmutableArray.CreateBuilder<(int, HintSpot)>();
        int built = 0;
        for (int number = 0; number < hex.Groups.Length; number++)
        {
            MergedGroup group = hex.Groups[number];
            bool heap = group.Built ? fallen[built++] : group.Squares.Count(square => square.Place < lost) >= group.Needed;
            if (heap)
            {
                heaps.Add((number, group.Heap));
            }
            else if (group.Built)
            {
                blocks.Add(BlockOf(prepared, group, number, lost));
            }
        }

        return new Shown(new UrbanBlocks([.. blocks.Select(block => block.Spot)], [.. heaps.Select(heap => heap.Heap)]), blocks.ToImmutable(), heaps.ToImmutable());
    }

    /// <summary>Makes the block of a built group, whose height and look come from the blocks that still stand in it.</summary>
    /// <param name="prepared">The hex.</param>
    /// <param name="group">The group, which has a standing block.</param>
    /// <param name="number">The group's number in the hex.</param>
    /// <param name="lost">The cities that the hex has lost.</param>
    private static MergedBlock BlockOf(PreparedHex prepared, MergedGroup group, int number, int lost)
    {
        GroupSquare[] standing = [.. group.Squares.Where(square => square.Block is not null && square.Place >= lost)];

        // A block's own level, and not its cell's, because half of the blocks of a dense cell are low.
        HintLevel level = standing.Max(square => square.Level);
        GroupSquare tallest = standing.MaxBy(square => square.Block!.Scale * square.Block.Height);
        HintSpot single = tallest.Block!;
        BlockFootprint footprint = group.Footprint;
        double shorter = HintKinds.BlockWidth * footprint.Width * Math.Min(footprint.StretchX, footprint.StretchZ);
        double height = Math.Max(single.Scale * single.Height * FactorOf(level), Math.Min(LeastHeightShare * shorter, MostRaisedHeight));
        var spot = new HintSpot(footprint.Center, single.Yaw, height, single.Shade)
        {
            Width = footprint.Width,
            StretchX = footprint.StretchX,
            StretchZ = footprint.StretchZ,
            Variant = level == HintLevel.High ? HintMeshData.SteppedVariant : 0,
            OnLowestGround = true,
        };
        return new MergedBlock(number, spot, prepared.Cells[tallest.Place].Cell);
    }

    /// <summary>The groups of one hex at one step, with the block squares of the built groups in the order that they are lost.</summary>
    /// <param name="Groups">The groups, by column and then row.</param>
    /// <param name="Squares">Each block square of a built group, with its place in the loss order and the number of its group among the built ones.</param>
    /// <param name="Ties">The number of each built group that breaks a tie.</param>
    private sealed record HexGroups(ImmutableArray<MergedGroup> Groups, ImmutableArray<(int Place, int Group)> Squares, ImmutableArray<double> Ties)
    {
        /// <summary>Lists the block squares of the built groups.</summary>
        /// <param name="hex">The strategic hex.</param>
        /// <param name="step">The step.</param>
        /// <param name="groups">The groups.</param>
        public static HexGroups Of(HexCell hex, int step, ImmutableArray<MergedGroup> groups)
        {
            MergedGroup[] built = [.. groups.Where(group => group.Built)];
            return new HexGroups(
                groups,
                [
                    .. built.SelectMany((group, number) => group.Squares.Where(square => square.Block is not null).Select(square => (Square: square, Number: number)))
                        .OrderBy(item => item.Square.Place).ThenBy(item => item.Square.Order)
                        .Select(item => (item.Square.Place, item.Number)),
                ],
                [.. built.Select(group => HintPlacement.Unit(MergedGroupCutter.Text(hex, step, group.Column, group.Row), 0, 0))]);
        }
    }

    /// <summary>One merged block that stands.</summary>
    /// <param name="Group">The number of its group in the hex.</param>
    /// <param name="Spot">The block.</param>
    /// <param name="Tallest">The cell of its tallest member.</param>
    private sealed record MergedBlock(int Group, HintSpot Spot, HexCell Tallest);

    /// <summary>What a hex shows at a step.</summary>
    /// <param name="Drawn">The blocks and heaps that are drawn.</param>
    /// <param name="Blocks">The blocks with their groups.</param>
    /// <param name="Heaps">The heaps with their groups.</param>
    private sealed record Shown(UrbanBlocks Drawn, ImmutableArray<MergedBlock> Blocks, ImmutableArray<(int Group, HintSpot Heap)> Heaps)
    {
        /// <summary>A hex that shows nothing.</summary>
        public static Shown None { get; } = new(UrbanBlocks.None, [], []);
    }
}
