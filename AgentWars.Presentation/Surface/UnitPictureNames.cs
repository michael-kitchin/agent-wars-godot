using AgentWars.Core.Units;

namespace AgentWars.Presentation.Surface;

/// <summary>The names of the unit symbol pictures.</summary>
/// <remarks>
/// <para>Purpose: The six pictures under <c>Assets/Units</c> are named after the unit types and the mixed pile.</para>
/// <para>When to use: Wherever a unit's symbol is loaded, on the map and in the chrome.</para>
/// <para>Expected outcome: A lower case name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnitPictureNames
{
    /// <summary>The picture of a pile with several unit types.</summary>
    public const string Mixed = "mixed";

    /// <summary>Gives the picture name of a unit type.</summary>
    /// <param name="type">The unit type.</param>
    public static string Of(UnitType type) => type switch
    {
        UnitType.Armor => "armor",
        UnitType.Naval => "naval",
        UnitType.Air => "air",
        UnitType.Missile => "missile",
        _ => "infantry",
    };
}
