using System.Collections.Immutable;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Battles;

/// <summary>Gives the flag code of each world unit, for the sub-units of a battle.</summary>
/// <remarks>
/// <para>Purpose: A battle's view names its sub-units but not their birthplaces, so the battle's coins, callout and panel take the flag of the world unit that each sub-unit came from. Without it they show the gray placeholder.</para>
/// <para>When to use: When the battle's board is built.</para>
/// <para>Expected outcome: A code for every unit that the world view or the birth facts name with one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleUnitOrigins
{
    /// <summary>Gathers the flag codes.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's own units and the units it sees carry their codes in the world view. The birth facts add the units that the view no longer shows, such as ones that went into the battle from a hex the seat cannot see.</para>
    /// <para>When to use: By the battle host for each board.</para>
    /// <para>Expected outcome: The codes by unit. Empty when there is no world view and no birth facts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The newest world view of the seat, or null.</param>
    /// <param name="births">The birth facts of the units, or a default array.</param>
    public static ImmutableDictionary<UnitId, string?> Of(MatchView? world, ImmutableArray<UnitBirth> births)
    {
        ImmutableDictionary<UnitId, string?>.Builder codes = ImmutableDictionary.CreateBuilder<UnitId, string?>();
        foreach (UnitBirth birth in births.IsDefault ? [] : births.Where(birth => birth.OriginCode is not null))
        {
            codes[birth.Unit] = birth.OriginCode;
        }

        if (world is not null)
        {
            foreach ((UnitId id, string? code) in world.Own.Units.Select(unit => (unit.Id, unit.OriginCode)).Concat(world.OtherUnits.Select(unit => (unit.Id, unit.OriginCode))))
            {
                if (code is not null)
                {
                    codes[id] = code;
                }
            }
        }

        return codes.ToImmutable();
    }
}
