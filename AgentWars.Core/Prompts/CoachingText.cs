using System.Collections.Immutable;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>The coaching text of the system prompt.</summary>
/// <remarks>
/// <para>Purpose: Joins the coaching sections into the orders guidance and the strategic context.</para>
/// <para>When to use: Read by the system prompt.</para>
/// <para>Expected outcome: Static methods.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CoachingText
{
    /// <summary>Writes the Orders Guidance section.</summary>
    /// <remarks>
    /// <para>Purpose: Groups the bullets under their headings.</para>
    /// <para>When to use: Called when the system prompt is written.</para>
    /// <para>Expected outcome: A top level heading and its sub sections, or an empty string when there are none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The coaching gates</param>
    public static string OrdersGuidance(CoachingGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        ImmutableArray<CoachingSection> sections = gates.Battle ? BattleCoachingText.Sections(gates) : StrategicCoachingText.Sections(gates);
        GameLog.Debug("Writing the orders guidance of {0} sections", sections.Length);
        if (sections.IsEmpty)
        {
            return string.Empty;
        }

        string body = string.Join("\n\n", sections.Select(section => $"{HeadingText.Sub(section.Title)}\n\n{string.Join('\n', section.Bullets)}"));
        return $"{HeadingText.TopLevel(SectionHeadings.OrdersGuidance)}\n\n{body}";
    }
}
