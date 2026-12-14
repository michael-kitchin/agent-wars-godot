namespace AgentWars.Core.Production;

/// <summary>The cap guidance of the production prompt.</summary>
/// <remarks>
/// <para>Purpose: Gives the advice on capped queues one wording.</para>
/// <para>When to use: Read by the prompt builders and the production briefing.</para>
/// <para>Expected outcome: A constant.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ProductionCaps
{
    /// <summary>The advice on queues at a unit cap.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches that a capped type is not queued while another can be, and what to queue instead.</para>
    /// <para>When to use: Quoted by the coaching bullets and the production submit text.</para>
    /// <para>Expected outcome: The reference's paragraph, which has a sentence that starts with <c>A hex whose available types</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string QueueGuidance = "Do not queue types at maximum while other types can still be built; replace blocked queues with a still-available type. When every unit type a hex can build is at cap, queue credits and spend them on mercenaries. Queue fortification only in a city whose Exposed column says yes, and replace a fortification queue in a city that is not exposed with credits. A hex whose available types are marked \"all unit types at cap\" and which lists neither has no alternative — leave that queue as it is so it resumes when the cap frees up.";
}
