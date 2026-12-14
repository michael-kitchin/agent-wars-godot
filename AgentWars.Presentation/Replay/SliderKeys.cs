namespace AgentWars.Presentation.Replay;

/// <summary>Where a key moves the turn slider.</summary>
/// <remarks>
/// <para>Purpose: The reference's slider is a browser's range input, so its keys are the browser's: Up and Down move one step, and Page Up and Page Down a tenth of the range, but at least one step.</para>
/// <para>When to use: By the row that holds the slider. Left, Right, Home and End need no rule, because Godot's slider moves with them as a browser's does.</para>
/// <para>Expected outcome: A step inside the recording.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SliderKeys
{
    /// <summary>The share of the range that Page Up and Page Down move.</summary>
    /// <remarks>
    /// <para>Purpose: The browser's own number.</para>
    /// <para>When to use: By <see cref="Move"/>.</para>
    /// <para>Expected outcome: 10, for a tenth.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double PagesInRange = 10;

    /// <summary>Gives the step that a key moves the slider to.</summary>
    /// <remarks>
    /// <para>Purpose: As in the browser, the target is kept inside the range first and then rounded to a whole step, with a half rounded up.</para>
    /// <para>When to use: For every press and repeat of the key.</para>
    /// <para>Expected outcome: A step from 0 to <paramref name="last"/>. It is <paramref name="step"/> itself when the slider is already at that end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The key.</param>
    /// <param name="step">The step under the thumb, counted from 0.</param>
    /// <param name="last">The last step of the slider.</param>
    public static int Move(SliderKey key, int step, int last)
    {
        double page = Math.Max(1, last / PagesInRange);
        double target = key switch
        {
            SliderKey.Up => step + 1,
            SliderKey.Down => step - 1,
            SliderKey.PageUp => step + page,
            _ => step - page,
        };
        return (int)Math.Floor(Math.Clamp(target, 0, Math.Max(0, last)) + 0.5);
    }
}
