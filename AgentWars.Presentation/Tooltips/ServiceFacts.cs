using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Tooltips;

/// <summary>What the Service section of a unit tip is made from.</summary>
/// <remarks>
/// <para>Purpose: Gathers the facts of one unit, so the section is a plain function of them.</para>
/// <para>When to use: Built for a unit whose record the viewer may read.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ServiceFacts
{
    /// <summary>The map of the match, which names places and sets the length of a turn.</summary>
    public required GameMap Map { get; init; }

    /// <summary>The match's settings, which say whether rank gives its benefits.</summary>
    public required MatchSettings Settings { get; init; }

    /// <summary>The unit's type.</summary>
    public required UnitType Type { get; init; }

    /// <summary>The unit's record.</summary>
    public required ServiceRecord Record { get; init; }

    /// <summary>The unit's present owner.</summary>
    public required Owner Owner { get; init; }

    /// <summary>The turns since the unit was formed.</summary>
    public required int TurnsServed { get; init; }

    /// <summary>The strategic hex the unit was born in.</summary>
    public required HexCell BirthCell { get; init; }

    /// <summary>Whether the unit is a mercenary now.</summary>
    public required bool IsMercenary { get; init; }
}
