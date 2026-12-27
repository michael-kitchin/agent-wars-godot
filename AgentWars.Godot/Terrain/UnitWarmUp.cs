using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Fills a pool of pieces and the piece kit's caches before the first view.</summary>
/// <remarks>
/// <para>Purpose: Making a hundred pieces, their meshes and their materials takes a while. Doing it while the loading screen covers the map keeps it out of the first picture. With <see cref="LookEffect.Warmup"/> off nothing is made.</para>
/// <para>When to use: By <see cref="UnitLayer.WarmUp"/>.</para>
/// <para>Expected outcome: The pool has the requested number of hidden pieces, parented under a column, and every body mesh and every material of a seat color at full opacity is cached.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class UnitWarmUp
{
    /// <summary>The unit types whose symbols are warmed.</summary>
    private static readonly AgentWars.Core.Units.UnitType[] Types = [.. Enum.GetValues<AgentWars.Core.Units.UnitType>()];

    /// <summary>Makes the pieces and materials.</summary>
    /// <remarks>
    /// <para>Purpose: Each seat color is set once on a piece for each symbol name, which fills the kit's caches. Pieces are made until the pool holds the requested number.</para>
    /// <para>When to use: Once, before the first view.</para>
    /// <para>Expected outcome: Hidden pieces. A pool that is already large enough is left alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pool">The unit layer's pool.</param>
    /// <param name="kit">The shared meshes and materials.</param>
    /// <param name="column">The terrain column that carries the hidden pieces.</param>
    /// <param name="seatColors">The map colors of the seats and of Neutral.</param>
    /// <param name="pieces">How many pieces the pool should hold.</param>
    public static void Run(List<UnitPiece> pool, UnitPieceKit kit, Node3D column, IReadOnlyList<RgbColor> seatColors, int pieces)
    {
        if (!LookSwitches.IsOn(LookEffect.Warmup))
        {
            return;
        }

        while (pool.Count < pieces)
        {
            var made = new UnitPiece(kit);
            column.AddChild(made.Root);
            pool.Add(made);
        }

        for (int layers = 1; layers <= PieceGeometry.MaxLayers; layers++)
        {
            kit.Layers(layers);
        }

        if (pool.Count == 0)
        {
            return;
        }

        UnitPiece probe = pool[0];
        foreach (RgbColor color in seatColors)
        {
            foreach (AgentWars.Core.Units.UnitType type in Types)
            {
                probe.Set(kit, new PieceLook { Body = color, Trim = PieceColors.Cream, Symbol = UnitPictureNames.Of(type), Mirror = false, Alpha = 1f, Count = 2, Hired = true }, false);
            }
        }

        // AI seats and Neutral show mirrored symbols, and Neutral's are in its light gray, so those materials are made now too.
        RgbColor neutralTrim = SeatPalettes.Of(AgentWars.Core.State.Owner.Neutral).Text;
        foreach (AgentWars.Core.Units.UnitType type in Types)
        {
            string name = UnitPictureNames.Of(type);
            kit.SymbolOf(name, PieceColors.Cream, 1f, true);
            kit.SymbolOf(name, neutralTrim, 1f, true);
            kit.SymbolOf(name, neutralTrim, 1f, false);
        }
    }
}
