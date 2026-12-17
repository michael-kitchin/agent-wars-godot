namespace AgentWars.Presentation.Charts;

/// <summary>The nine line charts of the charts dialog, in the order the dialog shows them.</summary>
/// <remarks>
/// <para>Purpose: Names each chart, as the reference's LineChartId does.</para>
/// <para>When to use: By <see cref="LineCharts"/> and the dialog.</para>
/// <para>Expected outcome: Nine values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum LineChartKind
{
    /// <summary>Units that are not mercenaries.</summary>
    BuiltUnits,

    /// <summary>Hired units.</summary>
    MercenaryUnits,

    /// <summary>Hexes held.</summary>
    Hexes,

    /// <summary>Production per turn.</summary>
    Production,

    /// <summary>Stored production points.</summary>
    StoredPoints,

    /// <summary>Credits.</summary>
    Treasury,

    /// <summary>Upkeep per turn.</summary>
    Upkeep,

    /// <summary>Units lost per turn.</summary>
    UnitsLost,

    /// <summary>Model cost so far.</summary>
    ModelCost,
}
