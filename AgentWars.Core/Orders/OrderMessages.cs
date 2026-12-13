using System.Globalization;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>The refusal texts of the fire, strike, drop, launch and ferry orders.</summary>
/// <remarks>
/// <para>Purpose: Keeps the reference's texts in one place so that every seat gets the same words.</para>
/// <para>When to use: By <see cref="FireRules"/>, <see cref="AirRules"/> and the checks of whole sets.</para>
/// <para>Expected outcome: Constants and small formatting methods that use the invariant culture.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OrderMessages
{
    /// <summary>The refusal for a ranged attack by an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Air units strike, they do not fire.</para>
    /// <para>When to use: By <see cref="FireRules"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AirUsesStrike = "Air units use Strike mode, not ranged attack mode";

    /// <summary>The refusal for a passenger that sits out the fight.</summary>
    /// <remarks>
    /// <para>Purpose: A land unit aboard at sea or in the air cannot attack.</para>
    /// <para>When to use: By <see cref="FireRules"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string EmbarkedCannotAttack = "Embarked land units cannot attack while at sea.";

    /// <summary>The refusal for a target hex that is not on the map.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by ranged attacks and strikes.</para>
    /// <para>When to use: By the order checks.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string TargetOffMap = "Target hex not on map";

    /// <summary>The refusal for a target with no enemy unit.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by ranged attacks and strikes at units. A seat is told this only for a hex it can see.</para>
    /// <para>When to use: By the order checks.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoEnemyUnits = "Target hex has no enemy units";

    /// <summary>The refusal for a strike by a unit that is not an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Only air units strike.</para>
    /// <para>When to use: By <see cref="AirRules"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OnlyAirStrikes = "Only air units can execute strikes";

    /// <summary>The refusal for a strike from a base without an intact airport.</summary>
    /// <remarks>
    /// <para>Purpose: An air unit strikes only from an airport that is not on a Neutral border hex.</para>
    /// <para>When to use: By <see cref="AirRules"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StrikeBase = "Air unit must be based at an intact airport to strike";

    /// <summary>The refusal for a drop by a unit that is not an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Only air units drop.</para>
    /// <para>When to use: By <see cref="AirRules"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OnlyAirDrops = "Only air units can air drop";

    /// <summary>The refusal for a drop from a base without an intact airport.</summary>
    /// <remarks>
    /// <para>Purpose: An air unit drops only from an airport that is not on a Neutral border hex.</para>
    /// <para>When to use: By <see cref="AirRules"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string DropBase = "Air unit must be based at an intact airport to drop";

    /// <summary>The refusal for a drop with no infantry aboard.</summary>
    /// <remarks>
    /// <para>Purpose: A drop needs cargo, and all of it infantry.</para>
    /// <para>When to use: By <see cref="AirRules"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string DropNeedsInfantry = "Air drop needs infantry aboard.";

    /// <summary>The refusal for a drop at the air unit's own hex.</summary>
    /// <remarks>
    /// <para>Purpose: Only a drop may not target the unit's own hex.</para>
    /// <para>When to use: By <see cref="AirRules"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string DropOwnHex = "Air drop cannot target the air unit's own hex.";

    /// <summary>The refusal for a launch by a unit that is not a missile.</summary>
    /// <remarks>
    /// <para>Purpose: Only missiles launch.</para>
    /// <para>When to use: By <see cref="FireRules"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OnlyMissilesLaunch = "Only missiles can launch.";

    /// <summary>The refusal for a missile target that is not on the map.</summary>
    /// <remarks>
    /// <para>Purpose: A launch needs a hex on the map.</para>
    /// <para>When to use: By <see cref="FireRules"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string LaunchOffMap = "That target is not on the map.";

    /// <summary>The refusal for a missile target that the seat has not explored.</summary>
    /// <remarks>
    /// <para>Purpose: A seat may not aim at a hex it has never seen.</para>
    /// <para>When to use: By <see cref="FireRules"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string LaunchUnexplored = "A missile can only target a hex its side has explored.";

    /// <summary>The refusal for a ferry by a unit that is not an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Only air units ferry.</para>
    /// <para>When to use: By <see cref="AirRules"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OnlyAirFerries = "Only air units can ferry";

    /// <summary>The refusal for a ferry destination that is not on the map.</summary>
    /// <remarks>
    /// <para>Purpose: A ferry needs a hex on the map.</para>
    /// <para>When to use: By <see cref="AirRules"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string DestinationOffMap = "Destination hex not on map";

    /// <summary>The refusal for a ferry from a hex with no intact airport.</summary>
    /// <remarks>
    /// <para>Purpose: A ferry starts at an airport.</para>
    /// <para>When to use: By <see cref="AirRules"/>.</para>
    /// <para>Expected outcome: The reference's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OriginNotIntact = "Origin airport is not intact";

    /// <summary>Words the refusal for a unit that is not found or not the seat's.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that does not exist and a unit of another seat get the same text, so a seat learns nothing about foreign units.</para>
    /// <para>When to use: By every order check.</para>
    /// <para>Expected outcome: <c>Unit not found: X</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public static string UnitNotFound(UnitId unit) => $"Unit not found: {UnitLabels.Of(unit)}";

    /// <summary>Words the refusal for a target beyond the weapon range.</summary>
    /// <remarks>
    /// <para>Purpose: Names the unit type and the range.</para>
    /// <para>When to use: By <see cref="FireRules"/> and <see cref="AirRules"/>.</para>
    /// <para>Expected outcome: <c>Target out of range (armor range 1)</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <param name="range">The weapon range.</param>
    public static string OutOfRange(UnitType type, int range) =>
        string.Create(CultureInfo.InvariantCulture, $"Target out of range ({type.ToString().ToLowerInvariant()} range {range})");

    /// <summary>Words the refusal for a unit with no ranged attack.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry and missiles can only fight in melee.</para>
    /// <para>When to use: By <see cref="FireRules"/>.</para>
    /// <para>Expected outcome: <c>infantry has no ranged attack (melee only)</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    public static string NoRangedAttack(UnitType type) => $"{type.ToString().ToLowerInvariant()} has no ranged attack (melee only)";

    /// <summary>Words the refusal for a missile target beyond its reach.</summary>
    /// <remarks>
    /// <para>Purpose: Names the reach of the map's missiles.</para>
    /// <para>When to use: By <see cref="FireRules"/>.</para>
    /// <para>Expected outcome: <c>That target is more than 4 hexes from the missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="range">The missile range in hexes.</param>
    public static string LaunchOutOfRange(int range) => string.Create(CultureInfo.InvariantCulture, $"That target is more than {range} hexes from the missile.");

    /// <summary>Words the refusal for a strike at infrastructure that is not there.</summary>
    /// <remarks>
    /// <para>Purpose: Names the missing city, airport or seaport.</para>
    /// <para>When to use: By <see cref="AirRules"/>.</para>
    /// <para>Expected outcome: The reference's text, or null when the count is above zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="target">What the strike hits.</param>
    /// <param name="urban">The urban count the seat may know.</param>
    /// <param name="airports">The airport count the seat may know.</param>
    /// <param name="seaports">The seaport count the seat may know.</param>
    public static string? InfrastructureGap(StrikeTarget target, int urban, int airports, int seaports) => target switch
    {
        StrikeTarget.Urban when urban <= 0 => "Target hex has no urban infrastructure",
        StrikeTarget.Airport when airports <= 0 => "Target hex has no airport",
        StrikeTarget.Seaport when seaports <= 0 => "Target hex has no seaport",
        _ => null,
    };
}
