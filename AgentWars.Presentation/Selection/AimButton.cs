using AgentWars.Core.Combat;
using AgentWars.Core.Units;
using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Selection;

/// <summary>The state of one aim button of the selection panel.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>selectionSupportAction</c> and the air-drop button's rule. One button aims a ranged attack, a strike or a launch, as the selection allows, and a second aims an air drop.</para>
/// <para>When to use: Build with <see cref="Support"/> or <see cref="Drop"/> each time the selection changes.</para>
/// <para>Expected outcome: Whether the button shows, whether it can be pressed, and the reason when it is greyed out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">The aim that the button turns on.</param>
/// <param name="IsVisible">Whether the button shows.</param>
/// <param name="IsEnabled">Whether it can be pressed.</param>
/// <param name="Reason">Why it is off, or null.</param>
public sealed record AimButton(AimMode Kind, bool IsVisible, bool IsEnabled, string? Reason)
{
    /// <summary>The reason that infantry cannot aim.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry has no ranged weapon on the world map.</para>
    /// <para>When to use: By <see cref="Support"/>.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string InfantryCannotFire = "Infantry can't fire on the world map.";

    /// <summary>The reason that a strike needs air units only.</summary>
    /// <remarks>
    /// <para>Purpose: Air mixed with another type cannot aim.</para>
    /// <para>When to use: By <see cref="Support"/>.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StrikeNeedsAirOnly = "Strike needs a selection of air units only.";

    /// <summary>The reason that a launch needs missiles only.</summary>
    /// <remarks>
    /// <para>Purpose: Missiles mixed with another type cannot aim.</para>
    /// <para>When to use: By <see cref="Support"/>.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string LaunchNeedsMissilesOnly = "A launch needs a selection of missiles only.";

    /// <summary>Works out the ranged, strike or launch button for a selection.</summary>
    /// <remarks>
    /// <para>Purpose: All air aims a strike, all missiles a launch, and units that can all fire (armor and fleets) a ranged attack. Any other mix greys the button out with its reason. An empty selection hides it.</para>
    /// <para>When to use: Each time the selection changes.</para>
    /// <para>Expected outcome: The button state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="types">The types of the selected units.</param>
    public static AimButton Support(IReadOnlyCollection<UnitType> types)
    {
        if (types.Count == 0)
        {
            return new AimButton(AimMode.Ranged, false, false, null);
        }

        if (types.All(type => type == UnitType.Missile))
        {
            return new AimButton(AimMode.Launch, true, true, null);
        }

        if (types.All(type => type == UnitType.Air))
        {
            return new AimButton(AimMode.Strike, true, true, null);
        }

        if (types.All(type => type != UnitType.Air && CombatValues.WeaponRange(type) >= 1))
        {
            return new AimButton(AimMode.Ranged, true, true, null);
        }

        if (types.Any(type => type == UnitType.Missile))
        {
            return new AimButton(AimMode.Launch, true, false, LaunchNeedsMissilesOnly);
        }

        if (types.Any(type => type == UnitType.Air))
        {
            return new AimButton(AimMode.Strike, true, false, StrikeNeedsAirOnly);
        }

        return new AimButton(AimMode.Ranged, true, false, types.Any(type => type == UnitType.Infantry) ? InfantryCannotFire : null);
    }

    /// <summary>The reason that missiles cannot aim inside a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A battle has no missile launches.</para>
    /// <para>When to use: By <see cref="InBattle"/>.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MissilesCannotFireInBattle = "Missiles cannot fire or launch during a battle.";

    /// <summary>Works out the ranged or strike button for a selection in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>selectionSupportAction</c> with a battle active: infantry may fire, missiles never can and there is no launch button, all air aims a strike, and any other mix greys the button out.</para>
    /// <para>When to use: Each time the selection changes in a battle.</para>
    /// <para>Expected outcome: The button state. An empty selection hides it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="types">The types of the selected units.</param>
    public static AimButton InBattle(IReadOnlyCollection<UnitType> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        if (types.Count == 0)
        {
            return new AimButton(AimMode.Ranged, false, false, null);
        }

        if (types.All(type => type == UnitType.Air))
        {
            return new AimButton(AimMode.Strike, true, true, null);
        }

        if (types.All(type => type is not (UnitType.Air or UnitType.Missile)))
        {
            return new AimButton(AimMode.Ranged, true, true, null);
        }

        if (types.Any(type => type == UnitType.Missile))
        {
            return new AimButton(AimMode.Launch, true, false, MissilesCannotFireInBattle);
        }

        return new AimButton(types.Any(type => type == UnitType.Air) ? AimMode.Strike : AimMode.Ranged, true, false, types.Any(type => type == UnitType.Air) ? StrikeNeedsAirOnly : null);
    }

    /// <summary>Works out the air-drop button for a selection.</summary>
    /// <remarks>
    /// <para>Purpose: The button shows when every selected unit is air and at least one carries infantry. It is on only when every selected air unit does.</para>
    /// <para>When to use: Each time the selection or the cargo changes.</para>
    /// <para>Expected outcome: The button state. An empty or mixed selection hides it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The selected units' types and whether each carries infantry.</param>
    public static AimButton Drop(IReadOnlyCollection<(UnitType Type, bool CarriesInfantry)> units)
    {
        bool allAir = units.Count > 0 && units.All(unit => unit.Type == UnitType.Air);
        bool any = allAir && units.Any(unit => unit.CarriesInfantry);
        bool all = allAir && units.All(unit => unit.CarriesInfantry);
        return new AimButton(AimMode.Drop, any, all, any && !all ? "Every selected air unit needs infantry aboard." : null);
    }
}
