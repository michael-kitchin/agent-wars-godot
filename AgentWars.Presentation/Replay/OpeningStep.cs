using System.Collections.Immutable;
using AgentWars.Core.Timelines;

namespace AgentWars.Presentation.Replay;

/// <summary>Chooses the step on which a playback opens.</summary>
/// <remarks>
/// <para>Purpose: Playback starts where the player already is.</para>
/// <para>When to use: Once, when the list of steps has arrived.</para>
/// <para>Expected outcome: A place in the list.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OpeningStep
{
    /// <summary>Gives the place of the step to open on.</summary>
    /// <remarks>
    /// <para>Purpose: Over a finished match the result is on the last step. Inside a battle it is the beat on screen, or the newest recorded beat of that battle. Otherwise it is the newest turn.</para>
    /// <para>When to use: When playback opens.</para>
    /// <para>Expected outcome: A place in the list, or 0 for an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="steps">The timeline, in order.</param>
    /// <param name="battleOnScreen">The ID of the battle that the client shows, or null.</param>
    /// <param name="beatOnScreen">The beat that it shows.</param>
    /// <param name="isFinished">Whether the match is over.</param>
    public static int Of(ImmutableArray<TimelineStep> steps, string? battleOnScreen, int beatOnScreen, bool isFinished)
    {
        if (steps.IsDefaultOrEmpty)
        {
            return 0;
        }

        int last = steps.Length - 1;
        if (isFinished)
        {
            return last;
        }

        if (battleOnScreen is not null)
        {
            int beat = Newest(steps, step => string.Equals(step.Battle, battleOnScreen, StringComparison.Ordinal) && step.Beat == beatOnScreen);
            if (beat < 0)
            {
                beat = Newest(steps, step => string.Equals(step.Battle, battleOnScreen, StringComparison.Ordinal));
            }

            if (beat >= 0)
            {
                return beat;
            }
        }

        int turn = Newest(steps, step => !step.IsBeat);
        return turn < 0 ? last : turn;
    }

    /// <summary>Chooses the step that a recording opens on.</summary>
    /// <remarks>
    /// <para>Purpose: A named turn opens that turn's own step, also when battles come before it in the timeline.</para>
    /// <para>When to use: While a recording loads.</para>
    /// <para>Expected outcome: The turn's step, or the last step when no turn is named or the recording lacks it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="steps">The steps of the recording.</param>
    /// <param name="turn">The turn that was asked for, or null.</param>
    /// <returns>The index of the step, or 0 for no steps.</returns>
    public static int OfTurn(ImmutableArray<TimelineStep> steps, int? turn)
    {
        if (steps.IsDefaultOrEmpty)
        {
            return 0;
        }

        int found = turn is { } wanted ? Newest(steps, step => !step.IsBeat && step.Turn == wanted) : -1;
        return found < 0 ? steps.Length - 1 : found;
    }

    /// <summary>The place of the last step that passes, or -1.</summary>
    private static int Newest(ImmutableArray<TimelineStep> steps, Func<TimelineStep, bool> passes)
    {
        for (int index = steps.Length - 1; index >= 0; index--)
        {
            if (passes(steps[index]))
            {
                return index;
            }
        }

        return -1;
    }
}
