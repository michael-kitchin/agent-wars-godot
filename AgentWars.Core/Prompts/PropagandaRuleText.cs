using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>The paragraph that teaches the propaganda field.</summary>
/// <remarks>
/// <para>Purpose: Keeps the broadcast rule in one wording.</para>
/// <para>When to use: Read by the answer format.</para>
/// <para>Expected outcome: A static method.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PropagandaRuleText
{
    /// <summary>The most characters of a broadcast.</summary>
    /// <remarks>
    /// <para>Purpose: Quotes the limit in the paragraph and caps the answer.</para>
    /// <para>When to use: Read by the paragraph and the reply reader.</para>
    /// <para>Expected outcome: 280.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxChars = 280;

    /// <summary>Writes the propaganda paragraph.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the persona and the limit of a broadcast.</para>
    /// <para>When to use: Called when the answer format is written.</para>
    /// <para>Expected outcome: One paragraph for a turn, or for a beat of a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="period">The word for one round of play, turn or beat.</param>
    public static string FieldParagraph(string period = "turn")
    {
        GameLog.Trace("Writing the propaganda field paragraph");
        return $"The \"propaganda\" field is one short broadcast, at most {MaxChars} characters, to the people of your own nation this {period}. Speak as their leader, in one persona that fits your nation's history, culture, and way of speaking, and keep that persona from {period} to {period}. Give that persona a voice of its own, with its own sayings and images, not a generic call to the citizens. The {SideSectionHeadings.Broadcasts} section, when present, shows your recent broadcasts. Say something new each {period} about what has just happened in the war. Never repeat or lightly reword one of those broadcasts, and do not open two in a row the same way. Rally your people and show them the war as you want them to see it. Every other AI commander can read it, so never reveal your plans or where your units are.";
    }
}
