using System.Collections.Immutable;

namespace AgentWars.Presentation.Replay;

/// <summary>Decides which parts run on the way into a step.</summary>
/// <remarks>
/// <para>Purpose: The one place that says when the timeline animates, glides or cuts between the world map and a battle.</para>
/// <para>When to use: When a step's frame has arrived.</para>
/// <para>Expected outcome: A plan that ends with <see cref="StepPart.Show"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StepPlans
{
    /// <summary>Makes the plan of one step.</summary>
    /// <remarks>
    /// <para>Purpose: A part is left out when its data is missing, and only Play animates.</para>
    /// <para>When to use: For every step that is shown.</para>
    /// <para>Expected outcome: The parts in order: a battle's end, leaving a battle, the turn before, entering a battle, its beat and the picture.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null frame.</para>
    /// </remarks>
    /// <param name="frame">The step's frame.</param>
    /// <param name="shown">The map on screen: null for the world map, or a battle's ID.</param>
    /// <param name="isPlaying">Whether Play runs.</param>
    /// <param name="cuts">Whether the camera cuts, as for a slider drag or reduced motion.</param>
    public static StepPlan For(ReplayFrame frame, string? shown, bool isPlaying, bool cuts)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ImmutableArray<StepPart>.Builder parts = ImmutableArray.CreateBuilder<StepPart>();
        string? target = frame.Step.Battle;
        bool playsEnd = isPlaying && frame.BattleEnd is { } end && string.Equals(end.View.Id, shown, StringComparison.Ordinal);
        bool playsTurn = isPlaying && frame.PlaysTurn && frame.Script is not null && frame.StartBoard is not null;
        bool playsBeat = isPlaying && target is not null && string.Equals(target, shown, StringComparison.Ordinal) && frame.Battle is { Before: not null, Playback: not null };
        if (playsEnd)
        {
            parts.Add(StepPart.PlayBattleEnd);
        }

        string? on = shown;
        if (on is not null && (playsEnd || playsTurn || !string.Equals(on, target, StringComparison.Ordinal)))
        {
            parts.Add(StepPart.LeaveBattle);
            on = null;
        }

        if (playsTurn)
        {
            parts.Add(StepPart.PlayTurn);
        }

        if (target is not null && !string.Equals(on, target, StringComparison.Ordinal))
        {
            parts.Add(StepPart.EnterBattle);
        }

        if (playsBeat)
        {
            parts.Add(StepPart.PlayBeat);
        }

        parts.Add(StepPart.Show);
        return new StepPlan(parts.ToImmutable(), cuts);
    }
}
