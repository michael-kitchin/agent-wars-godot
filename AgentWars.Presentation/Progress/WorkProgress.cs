namespace AgentWars.Presentation.Progress;

/// <summary>How long a piece of machine work can reasonably take, which decides what shows for it.</summary>
/// <remarks>
/// <para>Purpose: Work that can take 10 seconds or more gets a bar, and work that takes a few seconds gets a spinner.</para>
/// <para>When to use: The caller sets it when the work starts.</para>
/// <para>Expected outcome: <see cref="Lengthy"/> shows a bar and <see cref="Brief"/> shows a spinner.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum WorkLength
{
    /// <summary>Work that stays under about 10 seconds, shown as a spinner.</summary>
    Brief,

    /// <summary>Work that can take 10 seconds or more, shown as a bar.</summary>
    Lengthy,
}

/// <summary>What one piece of machine work reports about itself.</summary>
/// <remarks>
/// <para>Purpose: One shape for the bar and the spinner to read, so a load and any other work are shown by one rule.</para>
/// <para>When to use: The owner of the work updates it as the work goes, and passes it to <see cref="ProgressLook.Of"/> each frame.</para>
/// <para>Expected outcome: A value that holds the length, the fraction done when it is known, the step's text and the moment of the last advance.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Length">Whether a bar or a spinner suits the work.</param>
/// <param name="Fraction">The fraction done from 0 to 1, or null when it cannot be measured.</param>
/// <param name="Step">The text of the step, or an empty text.</param>
/// <param name="LastAdvance">The moment that the fraction last grew.</param>
public sealed record WorkProgress(WorkLength Length, double? Fraction, string Step, DateTimeOffset LastAdvance);
