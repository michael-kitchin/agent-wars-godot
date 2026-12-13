using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;

namespace AgentWars.Core.Orders;

/// <summary>The rules for putting land units aboard ships and air units.</summary>
/// <remarks>
/// <para>Purpose: Ports the embark rules of the reference, so a cargo slot edit and a boarding order give the same answers.</para>
/// <para>When to use: By <see cref="Edits.CargoEdits"/> and by the checks of boarding orders.</para>
/// <para>Expected outcome: A refusal text, or null when the unit may board.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BoardingRules
{
    /// <summary>The refusal for an air unit that is offered anything but infantry.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text for the air carrier rule.</para>
    /// <para>When to use: When a unit of another type is put in an air unit.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AirTakesInfantry = "An air unit can carry only infantry.";

    /// <summary>The refusal for loading on open water.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text for a ship on a water hex with no controlled seaport.</para>
    /// <para>When to use: When boarding is not allowed on a water hex.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AtSea = "Sealift assignments cannot be changed while at sea.";

    /// <summary>The refusal for loading on a land hex with no port.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the reference's text for a hex that is not a boarding hex.</para>
    /// <para>When to use: When boarding is not allowed on a land hex.</para>
    /// <para>Expected outcome: The text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NeedsPort = "Embarkation requires a valid port.";

    /// <summary>Tells why a unit may not board a ship on the hex where it stands.</summary>
    /// <remarks>
    /// <para>Purpose: Applies <see cref="TransportHexes.CanBoard"/> and words the refusal.</para>
    /// <para>When to use: Before a land unit boards a ship.</para>
    /// <para>Expected outcome: Null when boarding is allowed, <see cref="AtSea"/> for a water hex and <see cref="NeedsPort"/> for any other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="unit">The unit that boards, or the ship, which stands on the same hex.</param>
    internal static string? HexProblem(GameMap map, MatchState state, MatchUnit unit) =>
        TransportHexes.CanBoard(map, state, unit.Owner, unit.Cell) ? null
        : map.Hexes.TryGetValue(unit.Cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water ? AtSea : NeedsPort;
}
