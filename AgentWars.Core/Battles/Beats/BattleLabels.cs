using System.Globalization;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>The names of battle sub-units as the sides read them.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>formatTacticalSubUnitDisplayName</c> and <c>tacticalSubUnitLabelForUserMessage</c>: the parent's name and the slot as two digits.</para>
/// <para>When to use: In every refusal and message that names a sub-unit.</para>
/// <para>Expected outcome: Pure functions of the id.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleLabels
{
    /// <summary>Gives the name of a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: Names a sub-unit by its parent and its slot.</para>
    /// <para>When to use: Whenever a text names a sub-unit.</para>
    /// <para>Expected outcome: The parent's label and the slot, for example <c>1st Infantry (02)</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The sub-unit's id.</param>
    public static string Of(SubUnitId id) => string.Create(CultureInfo.InvariantCulture, $"{UnitLabels.Of(id.Parent)} ({Math.Max(1, id.Slot):D2})");
}
