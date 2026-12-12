namespace AgentWars.Core.Maps;

/// <summary>The economy and range numbers of one map.</summary>
/// <remarks>
/// <para>Purpose: Holds the manifest's economy block, which the reference calls the game rules of a map.</para>
/// <para>When to use: Read it from a <see cref="MapProfile"/>. A value is built by the manifest reader or the catalog.</para>
/// <para>Expected outcome: Eleven positive integers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record MapRules
{
    /// <summary>Cost of one infantry unit.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the map's <c>InfantryCost</c> number.</para>
    /// <para>When to use: Wherever production or strikes use the rule.</para>
    /// <para>Expected outcome: A positive integer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int InfantryCost { get; init; }

    /// <summary>Cost of one armor unit.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the map's <c>ArmorCost</c> number.</para>
    /// <para>When to use: Wherever production or strikes use the rule.</para>
    /// <para>Expected outcome: A positive integer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int ArmorCost { get; init; }

    /// <summary>Cost of one naval unit.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the map's <c>NavalCost</c> number.</para>
    /// <para>When to use: Wherever production or strikes use the rule.</para>
    /// <para>Expected outcome: A positive integer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int NavalCost { get; init; }

    /// <summary>Cost of one air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the map's <c>AirCost</c> number.</para>
    /// <para>When to use: Wherever production or strikes use the rule.</para>
    /// <para>Expected outcome: A positive integer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int AirCost { get; init; }

    /// <summary>Cost of one missile.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the map's <c>MissileCost</c> number.</para>
    /// <para>When to use: Wherever production or strikes use the rule.</para>
    /// <para>Expected outcome: A positive integer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int MissileCost { get; init; }

    /// <summary>How far a missile flies, in strategic hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the map's <c>MissileRangeHexes</c> number.</para>
    /// <para>When to use: Wherever production or strikes use the rule.</para>
    /// <para>Expected outcome: A positive integer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int MissileRangeHexes { get; init; }

    /// <summary>Urban cells a hex needs to build armor.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the map's <c>ArmorMinUrbanCells</c> number.</para>
    /// <para>When to use: Wherever production or strikes use the rule.</para>
    /// <para>Expected outcome: A positive integer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int ArmorMinUrbanCells { get; init; }

    /// <summary>Urban cells a hex needs to build air units.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the map's <c>AirMinUrbanCells</c> number.</para>
    /// <para>When to use: Wherever production or strikes use the rule.</para>
    /// <para>Expected outcome: A positive integer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int AirMinUrbanCells { get; init; }

    /// <summary>Urban cells a hex needs to build naval units.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the map's <c>NavalMinUrbanCells</c> number.</para>
    /// <para>When to use: Wherever production or strikes use the rule.</para>
    /// <para>Expected outcome: A positive integer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int NavalMinUrbanCells { get; init; }

    /// <summary>Urban cells a hex needs for advanced builds.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the map's <c>AdvancedMinUrbanCells</c> number.</para>
    /// <para>When to use: Wherever production or strikes use the rule.</para>
    /// <para>Expected outcome: A positive integer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int AdvancedMinUrbanCells { get; init; }

    /// <summary>Urban cells a strategic strike removes.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the map's <c>StrategicStrikeUrbanCells</c> number.</para>
    /// <para>When to use: Wherever production or strikes use the rule.</para>
    /// <para>Expected outcome: A positive integer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int StrategicStrikeUrbanCells { get; init; }
}
