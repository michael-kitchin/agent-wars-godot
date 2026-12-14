using System.Collections.Immutable;
using System.Globalization;

namespace AgentWars.Presentation.Replay;

/// <summary>What a typed turn number means.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>parseTurnEntry</c>. The text is trimmed and holds only digits, which is a whole number of at least 1 that names a recorded turn. Anything else is invalid and shows in red.</para>
/// <para>When to use: Whenever the turn field changes or is committed.</para>
/// <para>Expected outcome: An immutable value. <see cref="Index"/> is the step of a valid entry.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Index">The step the text names, or null when the text is invalid.</param>
public readonly record struct TurnEntry(int? Index)
{
    /// <summary>The largest number that the reference accepts, which is the largest whole number a script can hold exactly.</summary>
    private const long LargestSafeInteger = 9007199254740991;

    /// <summary>Tells whether the text names a recorded turn.</summary>
    /// <remarks>
    /// <para>Purpose: The field turns red when this is false.</para>
    /// <para>When to use: For each change of the field.</para>
    /// <para>Expected outcome: True when <see cref="Index"/> is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsValid => Index is not null;

    /// <summary>Reads a typed turn number.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the step of the recorded turn that the text names.</para>
    /// <para>When to use: When the turn field changes or is committed.</para>
    /// <para>Expected outcome: A valid entry for ' 12 ' on a recording that has turn 12, and an invalid one for an empty text, 0, a sign, a decimal point, a space inside, letters, a number too big to hold and a turn that was not recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">What was typed, or null.</param>
    /// <param name="turns">The turn number of each step, in order.</param>
    public static TurnEntry Parse(string? text, ImmutableArray<int> turns)
    {
        string trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length == 0 || !trimmed.All(char.IsAsciiDigit))
        {
            return default;
        }

        if (!long.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out long entered) || entered is < 1 or > LargestSafeInteger)
        {
            return default;
        }

        if (entered > int.MaxValue)
        {
            return default;
        }

        int index = turns.IsDefault ? -1 : turns.IndexOf((int)entered);
        return index < 0 ? default : new TurnEntry(index);
    }
}
