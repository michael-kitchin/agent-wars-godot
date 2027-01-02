using AgentWars.Core.Maps;
using AgentWars.Godot.Play;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>What <see cref="BattleLoading"/> takes from a match or a recording.</summary>
/// <remarks>
/// <para>Purpose: A past battle's scene is loaded the same way as a live one, with no battle host around it.</para>
/// <para>When to use: Made once for each <see cref="BattleLoading"/>.</para>
/// <para>Expected outcome: An immutable bundle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record BattleLoadingParts
{
    /// <summary>The node that the spinner is added to.</summary>
    public required Node Parent { get; init; }

    /// <summary>The world map, whose camera glides and whose lines the scene shares.</summary>
    public required MatchMap World { get; init; }

    /// <summary>The map, its elevation pack and its content.</summary>
    public required LoadedMap Loaded { get; init; }

    /// <summary>The gate for engine calls from a worker.</summary>
    public required EngineGate Gate { get; init; }

    /// <summary>Gives the relief that applies now.</summary>
    public required Func<ReliefExaggeration> Relief { get; init; }

    /// <summary>The map.</summary>
    public GameMap Map => Loaded.Map;

    /// <summary>The map's details folder, or null.</summary>
    public string? PackFolder => Loaded.Content.Details?.PackFolder;
}
