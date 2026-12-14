using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.Logging;
using AgentWars.Core.State;

namespace AgentWars.Core.Prompts;

/// <summary>Writes the air employment rules of a prompt.</summary>
/// <remarks>
/// <para>Purpose: States how air units ferry, strike, carry and drop.</para>
/// <para>When to use: Called by the rules sections and the rules tool.</para>
/// <para>Expected outcome: Static text that equals the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AirRuleText
{
    /// <summary>Writes the air employment rule.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches air power to a seat that has an air unit.</para>
    /// <para>When to use: Called when the rules are written.</para>
    /// <para>Expected outcome: An empty text when the seat has no air unit, otherwise four paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The facts that choose the clauses.</param>
    public static string Build(RuleTextGates gates)
    {
        GameLog.Trace("Writing the air employment rule, has air {0}", gates.HasAirUnits);
        if (!gates.HasAirUnits)
        {
            return string.Empty;
        }

        int ferry = WeatherRules.FerryHopRange(WeatherState.Mild, [], BonusLevel.Off);
        int snowHop = WeatherRules.FerryHopRange(WeatherState.Snow, [], BonusLevel.Low);
        int strike = CombatValues.AirStrikeRange;
        int capacity = CargoSlots.AirSlots / CargoSlots.InfantryCost;
        return string.Join(
            "\n\n",
            $"An air unit ferries any distance in one turn by hopping controlled intact airports. Each hop is at most {ferry} hexes, or {snowHop} into snow when the unit lacks the snow tag.",
            $"It strikes within {strike} hexes of its current airport. It does not strike from the end of a ferry on the same turn.",
            $"It carries up to {capacity} infantry units. embark with that air unit's id in navalUnitId loads one infantry unit on the same hex; give one embark row per unit. disembark clears the assignment and then marches the infantry by normal land movement. The destination does not have to be a port or a coast. A destination of the current hex unloads and stays. ferryOrders carries the infantry along. While aboard, the infantry cannot fight and is destroyed if the air unit is destroyed.",
            $"airDrops lands every infantry unit aboard on a land hex within {strike} of the current airport, including an enemy hex, and the air unit stays based where it is. Enemy units there may shoot the air unit down; if they do, all of that infantry is lost. A drop and a strike cannot both be ordered. A drop and a ferry cannot both be ordered.",
            "When infantry cannot reach the fight by land this turn, embark it on air and drop it, or ferry it through airports, when a chain exists. Use a ship when no airport chain reaches.");
    }
}
