namespace AgentWars.Host.Replay;

/// <summary>Says that a step is not in the viewer's timeline.</summary>
/// <remarks>
/// <para>Purpose: A hidden step and an unknown step fail in the same way, so a refusal never says that a battle took place.</para>
/// <para>When to use: Thrown by <see cref="ReplaySteps.Build(AgentWars.Core.Storage.Records.MatchRecordReader, AgentWars.Core.Maps.GameMap, AgentWars.Core.Timelines.TimelineStep, ReplayViewer, BattleSightIndex, bool)"/>.</para>
/// <para>Expected outcome: The message names no step.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TimelineStepMissingException : Exception
{
    /// <summary>Makes the exception.</summary>
    public TimelineStepMissingException()
        : base("The match file holds no replay step for that step.")
    {
    }

    /// <summary>Makes the exception with a message.</summary>
    /// <param name="message">The message.</param>
    public TimelineStepMissingException(string message)
        : base(message)
    {
    }

    /// <summary>Makes the exception with a message and a cause.</summary>
    /// <param name="message">The message.</param>
    /// <param name="inner">The cause.</param>
    public TimelineStepMissingException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
