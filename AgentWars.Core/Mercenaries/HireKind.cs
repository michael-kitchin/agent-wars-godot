namespace AgentWars.Core.Mercenaries;

/// <summary>The two ways to hire a mercenary.</summary>
/// <remarks>
/// <para>Purpose: A seat either raises a new unit in one of its cities or hires a Neutral unit that stands somewhere.</para>
/// <para>When to use: In a hire order.</para>
/// <para>Expected outcome: One of two values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum HireKind
{
    /// <summary>Raise a new unit.</summary>
    /// <remarks>
    /// <para>Purpose: Pays credits for a new mercenary that appears in a city at the end of the turn.</para>
    /// <para>When to use: As the kind of a hire order.</para>
    /// <para>Expected outcome: A new unit of the ordered type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Raise,

    /// <summary>Hire a Neutral unit.</summary>
    /// <remarks>
    /// <para>Purpose: Pays credits to take back a unit that deserted or was dismissed.</para>
    /// <para>When to use: As the kind of a hire order.</para>
    /// <para>Expected outcome: The Neutral unit changes owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Rehire,
}
