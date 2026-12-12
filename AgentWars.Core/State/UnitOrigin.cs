using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.State;

/// <summary>Where a unit was born.</summary>
/// <remarks>
/// <para>Purpose: Holds the strategic hex, the tactical cell when there is one, the terrain, whether it was urban, and the birth country and area. Later rules give bonuses for it.</para>
/// <para>When to use: On every unit.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="StrategicCell">The strategic hex of birth.</param>
/// <param name="TacticalCell">The tactical cell of birth, or null when the hex had none to pick.</param>
/// <param name="Terrain">The terrain of the cell, or of the hex when there is no cell.</param>
/// <param name="IsUrban">Whether the birth cell was urban.</param>
public sealed record UnitOrigin(HexCell StrategicCell, HexCell? TacticalCell, TerrainKind Terrain, bool IsUrban)
{
    /// <summary>The birth country.</summary>
    /// <remarks>
    /// <para>Purpose: Set when the cell has one.</para>
    /// <para>When to use: For flags and bonuses.</para>
    /// <para>Expected outcome: The country, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BirthCountry? Country { get; init; }

    /// <summary>The birth area.</summary>
    /// <remarks>
    /// <para>Purpose: Set on a regional map when the cell has one.</para>
    /// <para>When to use: For flags and bonuses.</para>
    /// <para>Expected outcome: The area, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OriginArea? Area { get; init; }

    /// <summary>The birth country's name.</summary>
    /// <remarks>
    /// <para>Purpose: Read from the country.</para>
    /// <para>When to use: For flags and display.</para>
    /// <para>Expected outcome: The name, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? CountryName => Country?.Name;

    /// <summary>The birth country's code.</summary>
    /// <remarks>
    /// <para>Purpose: The area's code, or else the country's.</para>
    /// <para>When to use: For flags and bonuses.</para>
    /// <para>Expected outcome: The code, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? CountryCode => Area?.CountryCode ?? Country?.Code;

    /// <summary>The birth area's ID.</summary>
    /// <remarks>
    /// <para>Purpose: The area's ID, or else the country's name.</para>
    /// <para>When to use: For bonuses.</para>
    /// <para>Expected outcome: The ID, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? AreaId => Area?.Id ?? Country?.Name;

    /// <summary>The birth area's name.</summary>
    /// <remarks>
    /// <para>Purpose: The area's name, or else the country's name.</para>
    /// <para>When to use: For display.</para>
    /// <para>Expected outcome: The name, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? AreaName => Area?.Name ?? Country?.Name;

    /// <summary>The ISO 3166-2 code of the birth area.</summary>
    /// <remarks>
    /// <para>Purpose: Read from the area.</para>
    /// <para>When to use: For display.</para>
    /// <para>Expected outcome: The code, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? SubdivisionCode => Area?.SubdivisionCode;
}
