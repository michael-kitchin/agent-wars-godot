namespace AgentWars.Core.Units;

/// <summary>The five kinds of unit.</summary>
/// <remarks>
/// <para>Purpose: Names what a unit is, which sets its cost, its cap and the letter in its ID.</para>
/// <para>When to use: Wherever a rule depends on the kind of unit.</para>
/// <para>Expected outcome: Every unit has exactly one type.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum UnitType
{
    /// <summary>Foot soldiers, ID letter <c>i</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The cheapest land unit.</para>
    /// <para>When to use: For infantry units.</para>
    /// <para>Expected outcome: A land unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Infantry,

    /// <summary>Tanks and other armor, ID letter <c>t</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The heavy land unit.</para>
    /// <para>When to use: For armor units.</para>
    /// <para>Expected outcome: A land unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Armor,

    /// <summary>Ships, ID letter <c>n</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The unit that sails.</para>
    /// <para>When to use: For naval units.</para>
    /// <para>Expected outcome: A sea unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Naval,

    /// <summary>Aircraft, ID letter <c>a</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The unit that flies.</para>
    /// <para>When to use: For air units.</para>
    /// <para>Expected outcome: An air unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Air,

    /// <summary>Missiles, ID letter <c>m</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The long-range strike unit.</para>
    /// <para>When to use: For missile units.</para>
    /// <para>Expected outcome: A strike unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Missile,
}
