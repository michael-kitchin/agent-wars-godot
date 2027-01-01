using System.Text.Json.Serialization;

namespace AgentWars.Core.Timelines;

/// <summary>One entry of a match's playback timeline: a strategic turn, or one beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: Names a stop of playback in a form that the host, the wire and the panel share. It is a value type, so a client's message cannot make it null.</para>
/// <para>When to use: Wherever a step of the timeline is listed, asked for or shown.</para>
/// <para>Expected outcome: A turn has no battle and beat 0. A beat names its battle and its number, which is 1 for the opening position.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turn">The strategic turn.</param>
/// <param name="Battle">The battle's ID, or null for a turn.</param>
/// <param name="Beat">The beat number, or 0 for a turn.</param>
public readonly record struct TimelineStep(int Turn, string? Battle, int Beat)
{
    /// <summary>Whether the step is a beat of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A beat shows a battle's map, and a turn the world map.</para>
    /// <para>When to use: When the two kinds of step are handled differently.</para>
    /// <para>Expected outcome: True when <see cref="Battle"/> is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [JsonIgnore]
    public bool IsBeat => Battle is not null;
}
