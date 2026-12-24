using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Fills a coin pool and the coin kit's caches before the first view.</summary>
/// <remarks>
/// <para>Purpose: Making a hundred stacks and their materials takes about 200 ms. Doing it while the loading screen covers the map keeps it out of the first picture. With <see cref="LookEffect.Warmup"/> off nothing is made.</para>
/// <para>When to use: By <see cref="UnitLayer.WarmUp"/>.</para>
/// <para>Expected outcome: The pool has the requested number of hidden stacks, parented under a column, and every material of a seat color at full opacity is cached.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class UnitWarmUp
{
    /// <summary>The white of a rim and glyph.</summary>
    private static readonly AgentWars.Presentation.Map.RgbColor White = new(255, 255, 255);

    /// <summary>Makes the stacks and materials.</summary>
    /// <remarks>
    /// <para>Purpose: Each seat color is set once on a stack for each symbol name, which fills the kit's caches. Stacks are made until the pool holds the requested number.</para>
    /// <para>When to use: Once, before the first view.</para>
    /// <para>Expected outcome: Hidden stacks. A pool that is already large enough is left alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pool">The unit layer's pool.</param>
    /// <param name="kit">The shared meshes and materials.</param>
    /// <param name="column">The terrain column that carries the hidden stacks.</param>
    /// <param name="screen">The badge's pixel size and whether symbols are raised, as the layer has them now.</param>
    /// <param name="seatColors">The map colors of the seats and of Neutral.</param>
    /// <param name="stacks">How many stacks the pool should hold.</param>
    public static void Run(List<CoinStack> pool, UnitCoinKit kit, Node3D column, (float BadgePixelSize, bool Raised) screen, IReadOnlyList<AgentWars.Presentation.Map.RgbColor> seatColors, int stacks)
    {
        if (!LookSwitches.IsOn(LookEffect.Warmup))
        {
            return;
        }

        while (pool.Count < stacks)
        {
            var made = new CoinStack(kit);
            made.SetLabelPixelSize(screen.BadgePixelSize);
            made.SetRaised(kit, screen.Raised);
            made.Root.Visible = false;
            column.AddChild(made.Root);
            pool.Add(made);
        }

        if (pool.Count == 0)
        {
            return;
        }

        CoinStack probe = pool[0];
        foreach (AgentWars.Presentation.Map.RgbColor color in seatColors)
        {
            foreach (AgentWars.Core.Units.UnitType type in Types)
            {
                probe.Set(kit, new CoinLook { Body = color, Rim = White, Symbol = UnitCoinKit.NameOf(type), Glyph = White, Mirror = false, Alpha = 1f, Coins = 1, Count = 1, Hired = false }, false);
            }
        }
    }

    /// <summary>The unit types whose symbols are warmed.</summary>
    private static readonly AgentWars.Core.Units.UnitType[] Types = [.. Enum.GetValues<AgentWars.Core.Units.UnitType>()];
}
