namespace AgentWars.Core.Campaigns;

/// <summary>The stored intent of a commander.</summary>
/// <remarks>
/// <para>Purpose: Production, operations and the campaign read one posture instead of branching on a name.</para>
/// <para>When to use: When a reply is parsed, a posture is stored or its settings are read.</para>
/// <para>Expected outcome: One of four postures, with <c>Overland</c> as the default.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum Posture
{
    /// <summary>The default, which matches the rules that existed before postures.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the default, which matches the rules that existed before postures</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Overland,

    /// <summary>Favors ships and sea lifts.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where favors ships and sea lifts</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Maritime,

    /// <summary>Favors missiles and bigger credit cities.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where favors missiles and bigger credit cities</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Strangle,

    /// <summary>Favors air operations and an early assault.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where favors air operations and an early assault</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Blitz,
}
