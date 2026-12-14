namespace AgentWars.Core.Consultations;

/// <summary>When a commander is consulted.</summary>
/// <remarks>
/// <para>Purpose: The reference's event-driven switch.</para>
/// <para>When to use: In the options of a match.</para>
/// <para>Expected outcome: One of two values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ConsultMode
{
    /// <summary>Consult when an event, an idle seat or something the seat can see calls for it.</summary>
    /// <remarks>
    /// <para>Purpose: The default.</para>
    /// <para>When to use: Most matches.</para>
    /// <para>Expected outcome: Some turns pass without a consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Events,

    /// <summary>Consult at the start of every turn.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's mode with its event-driven switch off. No event is evaluated, no new contact is consumed and no combat is added.</para>
    /// <para>When to use: When a match asks for it.</para>
    /// <para>Expected outcome: A consultation on every turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    EveryTurn,
}
