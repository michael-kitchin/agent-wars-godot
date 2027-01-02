using System.Globalization;

namespace AgentWars.Presentation.Replay;

/// <summary>What the player typed into the step field, read against the number of steps.</summary>
/// <remarks>
/// <para>Purpose: The field takes a step's place on the timeline, from 1 to the number of steps, and shows anything else as invalid.</para>
/// <para>When to use: As the field's text changes and when Enter is pressed.</para>
/// <para>Expected outcome: A value with the step's index, or no index for anything else.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Index">The step that the entry names, from 0, or null when it names none.</param>
public readonly record struct StepEntry(int? Index)
{
    /// <summary>Whether the entry names a step.</summary>
    /// <remarks>
    /// <para>Purpose: The field turns red when it does not.</para>
    /// <para>When to use: By the panel.</para>
    /// <para>Expected outcome: True when <see cref="Index"/> is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsValid => Index is not null;

    /// <summary>Reads an entry.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts digits only, with spaces around them.</para>
    /// <para>When to use: On each change of the field.</para>
    /// <para>Expected outcome: The step of the typed place, or no step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The field's text.</param>
    /// <param name="count">How many steps there are.</param>
    public static StepEntry Parse(string? text, int count)
    {
        string trimmed = (text ?? string.Empty).Trim();
        return int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out int place) && place >= 1 && place <= count
            ? new StepEntry(place - 1)
            : default;
    }
}
