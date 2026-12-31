namespace AgentWars.Presentation.Tooltips;

/// <summary>A small picture that a tip draws before some words.</summary>
/// <remarks>
/// <para>Purpose: Electron's tooltips put effect arrows, terrain chips, weather, tech and transport icons before words. The presentation names them and the client draws them.</para>
/// <para>When to use: In a <see cref="TipRun"/>.</para>
/// <para>Expected outcome: One value. The swatch values are the map key's chips, which the client colors from the terrain palette.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum TipIcon
{
    /// <summary>No picture.</summary>
    None,

    /// <summary>One arrow up: a bonus.</summary>
    Up,

    /// <summary>Two arrows up: a strong bonus.</summary>
    DoubleUp,

    /// <summary>One arrow down: a slowdown.</summary>
    Down,

    /// <summary>Two arrows down: the armor stop.</summary>
    DoubleDown,

    /// <summary>A cross: a block.</summary>
    Blocked,

    /// <summary>The road icon.</summary>
    Road,

    /// <summary>The rail icon.</summary>
    Rail,

    /// <summary>The Basic tech icon.</summary>
    TechBasic,

    /// <summary>The Advanced tech icon.</summary>
    TechAdvanced,

    /// <summary>The Mild weather icon.</summary>
    WeatherMild,

    /// <summary>The Rain weather icon.</summary>
    WeatherRain,

    /// <summary>The Snow weather icon.</summary>
    WeatherSnow,

    /// <summary>The Heat weather icon.</summary>
    WeatherHeat,

    /// <summary>The water chip.</summary>
    SwatchWater,

    /// <summary>The coastal chip.</summary>
    SwatchCoastal,

    /// <summary>The wetlands chip.</summary>
    SwatchWetlands,

    /// <summary>The plains chip.</summary>
    SwatchPlains,

    /// <summary>The forest chip.</summary>
    SwatchForest,

    /// <summary>The mountain chip.</summary>
    SwatchMountain,

    /// <summary>The desert chip.</summary>
    SwatchDesert,

    /// <summary>The arctic chip.</summary>
    SwatchArctic,

    /// <summary>The flat urban chip.</summary>
    SwatchUrban,

    /// <summary>The hatched rubble chip.</summary>
    SwatchRubble,

    /// <summary>The infantry picture.</summary>
    UnitInfantry,

    /// <summary>The armor picture.</summary>
    UnitArmor,

    /// <summary>The naval picture.</summary>
    UnitNaval,

    /// <summary>The air picture.</summary>
    UnitAir,

    /// <summary>The missile picture.</summary>
    UnitMissile,

    /// <summary>Two red crosses: two or more steps lost, and the next hit destroys the unit.</summary>
    BlockedDouble,

    /// <summary>A check: a unit with no step lost.</summary>
    Check,

    /// <summary>One yellow cross: one step lost, and the unit can take another hit.</summary>
    YellowCross,

    /// <summary>Two yellow crosses: two or more steps lost, and the unit can take another hit.</summary>
    YellowCrossDouble,
}
