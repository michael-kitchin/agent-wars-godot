namespace AgentWars.Presentation.Lobby;

/// <summary>Work cut into ordered steps, run one at a time, so that a frame can be drawn between them.</summary>
/// <remarks>
/// <para>Purpose: Building a large map's scene at once stops the screen for most of a second.</para>
/// <para>When to use: Add the steps in order, run one each frame while <see cref="HasMore"/>, and <see cref="Drop"/> them when the work is no longer
/// wanted.</para>
/// <para>Expected outcome: Each step runs once, in the order added.</para>
/// <para>Exceptions: None of its own. A step's exception passes on, and that step is not run again.</para>
/// </remarks>
public sealed class FrameSteps
{
    /// <summary>The steps still to run.</summary>
    private readonly Queue<Action> _steps = new();

    /// <summary>Gets whether a step is left to run.</summary>
    public bool HasMore => _steps.Count > 0;

    /// <summary>Adds steps after the ones already there.</summary>
    /// <remarks>
    /// <para>Purpose: Sets up the work.</para>
    /// <para>When to use: Before the first run.</para>
    /// <para>Expected outcome: The steps wait in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="steps">The steps.</param>
    public void Add(params ReadOnlySpan<Action> steps)
    {
        foreach (Action step in steps)
        {
            _steps.Enqueue(step);
        }
    }

    /// <summary>Runs the next step, if any.</summary>
    /// <remarks>
    /// <para>Purpose: One piece of the work.</para>
    /// <para>When to use: Once a frame.</para>
    /// <para>Expected outcome: The oldest waiting step runs. Nothing happens with none.</para>
    /// <para>Exceptions: Whatever the step throws.</para>
    /// </remarks>
    public void RunNext()
    {
        if (_steps.TryDequeue(out Action? step))
        {
            step();
        }
    }

    /// <summary>Forgets every waiting step.</summary>
    /// <remarks>
    /// <para>Purpose: A preview that was closed or replaced must not go on building.</para>
    /// <para>When to use: When the work is abandoned.</para>
    /// <para>Expected outcome: Nothing is left to run.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Drop() => _steps.Clear();
}
