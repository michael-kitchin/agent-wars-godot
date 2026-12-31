using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Views;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Battles;

/// <summary>Keeps what stands and what lies on the urban cells of one battle, and sends only the changes.</summary>
/// <remarks>
/// <para>Purpose: A cell whose block fell shows broken pieces, so the blocks and the rubble of a battle change together. The rubble disk of a cell is left out only where a piece lies.</para>
/// <para>When to use: One for each battle map. Call <see cref="Show"/> with each view.</para>
/// <para>Expected outcome: Only changed cells reach the scene, and the infrastructure layer learns which cells carry a piece.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BattleBlocks
{
    /// <summary>The blocks and the rubble that were sent last.</summary>
    private ImmutableDictionary<HexCell, UrbanBlocks> _shown = ImmutableDictionary<HexCell, UrbanBlocks>.Empty;

    /// <summary>Sends what changed since the last view.</summary>
    /// <remarks>
    /// <para>Purpose: A cell whose block went away, as rubble does, gets its pieces, and a cell with nothing gets an empty row.</para>
    /// <para>When to use: By the battle map, when a view arrives.</para>
    /// <para>Expected outcome: The scene draws the blocks and pieces, and the infrastructure layer leaves out the disk of each cell that has a piece.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The map scene.</param>
    /// <param name="infra">The layer that draws the disks.</param>
    /// <param name="view">The view.</param>
    /// <param name="named">The cells that have a city name.</param>
    /// <param name="levels">The level of each urban cell of the map.</param>
    /// <param name="ports">The cells that are airports or seaports at the start of the map.</param>
    public void Show(MapScene scene, InfraLayer infra, BattleView view, IReadOnlySet<HexCell> named, IReadOnlyDictionary<HexCell, HintLevel> levels, IReadOnlySet<HexCell> ports)
    {
        ImmutableDictionary<HexCell, ImmutableArray<HintSpot>> standing = BattleGround.UrbanSpots(view, scene.Ground.Surface, named, levels);
        ImmutableDictionary<HexCell, ImmutableArray<HintSpot>> fallen = BattleGround.RubbleSpots(view, scene.Ground.Surface, named, levels);
        Dictionary<HexCell, UrbanBlocks> wanted = [];
        foreach (HexCell cell in standing.Keys.Concat(fallen.Keys))
        {
            wanted[cell] = new UrbanBlocks(standing.GetValueOrDefault(cell, []), fallen.GetValueOrDefault(cell, []));
        }

        Dictionary<HexCell, UrbanBlocks> changed = [];
        foreach ((HexCell cell, UrbanBlocks urban) in wanted)
        {
            if (!_shown.TryGetValue(cell, out UrbanBlocks? held) || !held.Equals(urban))
            {
                changed[cell] = urban;
            }
        }

        foreach (HexCell cell in _shown.Keys.Where(cell => !wanted.ContainsKey(cell)))
        {
            changed[cell] = UrbanBlocks.None;
        }

        _shown = wanted.ToImmutableDictionary();
        if (changed.Count > 0)
        {
            scene.ShowBlocks(changed, HintKinds.BattleBlockScale);
        }

        scene.Lights?.ShowBattle(BattleCityCluster.Lights(standing));
        scene.Smoke?.Show(SmokeSources.ForBattle(view, scene.Ground.Surface, fallen));
        infra.SetPieces(fallen.Keys.ToHashSet());
        infra.SetWet(BattleGround.WetCells(view, scene.Ground.Surface, ports));
    }
}
