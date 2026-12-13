namespace AgentWars.Core.Orders;

/// <summary>What an air strike hits.</summary>
/// <remarks>
/// <para>Purpose: A strike goes at the units of a hex or at one kind of its infrastructure.</para>
/// <para>When to use: In <see cref="AirStrike"/>.</para>
/// <para>Expected outcome: One of four values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum StrikeTarget
{
    /// <summary>The enemy units in the hex.</summary>
    Units,

    /// <summary>The city cells of the hex.</summary>
    Urban,

    /// <summary>The airports of the hex.</summary>
    Airport,

    /// <summary>The seaports of the hex.</summary>
    Seaport,
}
