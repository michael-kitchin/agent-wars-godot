using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>The sentence that teaches the callback events.</summary>
/// <remarks>
/// <para>Purpose: Lists each event with its parameters and meaning.</para>
/// <para>When to use: Read by the answer format.</para>
/// <para>Expected outcome: A static method.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CallbackVocabularyText
{
    /// <summary>The events a commander may subscribe to.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the taught list in the reference's order.</para>
    /// <para>When to use: Read by the clause and by the reply reader.</para>
    /// <para>Expected outcome: Six rows of event, parameters and meaning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly (string Event, string Parameters, string Meaning)[] Taught =
    [
        ("turns", "n", "fires after n turns have passed since the subscription"),
        ("unit_engaged", "unitId", "fires when that unit takes part in combat"),
        ("unit_destroyed", "side or unitId", "fires when an own or enemy unit, or a named unit, is destroyed"),
        ("unit_arrived", "unitId", "fires when that unit's standing march arrives"),
        ("threat_escalation", "unitId, severity", "fires when that unit's threat reaches the named severity"),
        ("infrastructure_destroyed", "targetType, hex (omit both for an unfiltered watch)", "fires when urban, airport, or seaport infrastructure at that briefing hex is destroyed; omitting targetType and hex watches any"),
    ];

    /// <summary>Writes the clause that lists the legal events.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the events and what each takes.</para>
    /// <para>When to use: Called when the callback contract is written.</para>
    /// <para>Expected outcome: A sentence run that begins with a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string Clause()
    {
        GameLog.Debug("Writing the callback vocabulary clause");
        string items = string.Join("; ", Taught.Select(row => $"{row.Event} ({row.Parameters}: {row.Meaning})"));
        return $" Legal events and their parameters: {items}.";
    }
}
