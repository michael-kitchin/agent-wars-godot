using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Terrain;

namespace AgentWars.Presentation.Tooltips;

/// <summary>What the effects tip needs to know about the order.</summary>
/// <remarks>
/// <para>Purpose: Keeps the formatter free of the match, as Electron's does.</para>
/// <para>When to use: Built by <see cref="OrderTips"/> for a legal order.</para>
/// <para>Expected outcome: The units, the weather bonus level, the weather at the target, the armor's stop words and the target's cover.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record OrderEffectsInput
{
    /// <summary>The weather bonus level.</summary>
    public BonusLevel Level { get; init; }

    /// <summary>The selected units.</summary>
    public ImmutableArray<OrderEffectsUnit> Units { get; init; } = [];

    /// <summary>The weather on the hovered hex.</summary>
    public WeatherState TargetWeather { get; init; }

    /// <summary>The words Urban, Mountain and Arctic for the hexes where an armor route must stop.</summary>
    public ImmutableArray<string> StopWords { get; init; } = [];

    /// <summary>The target hex's cover place, set only when an enemy unit that the viewer sees stands there.</summary>
    public TerrainCoverPlace? TargetCover { get; init; }

    /// <summary>The opponent lines of a ranged aim, from <see cref="RangedRoster"/>. Empty when the odds counted no defender.</summary>
    public ImmutableArray<ImmutableArray<TipRun>> Roster { get; init; } = [];

    /// <summary>The odds of a ranged aim, or null when none apply.</summary>
    public RangedTargetOdds? Odds { get; init; }
}
