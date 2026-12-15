using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Builds a drop-down list of values.</summary>
/// <remarks>
/// <para>Purpose: The Forces section and the Game Options popover both have many small lists of a few named values.</para>
/// <para>When to use: When a screen draws a choice from a fixed list.</para>
/// <para>Expected outcome: An option button that shows the current value, raises the chosen value, and can be set again without raising it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <typeparam name="T">The kind of value.</typeparam>
internal sealed class OptionPick<T>
{
    /// <summary>The values in the order of the list's items, so an item's index names its value.</summary>
    private readonly IReadOnlyList<T> _values;

    /// <summary>The control itself.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the caller place it and give it a tip.</para>
    /// <para>When to use: After the construction.</para>
    /// <para>Expected outcome: A drop-down that fills the width it is given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OptionButton Button { get; }

    /// <summary>Makes the list.</summary>
    /// <remarks>
    /// <para>Purpose: One item for each value, labelled by <paramref name="label"/>.</para>
    /// <para>When to use: When a screen is built.</para>
    /// <para>Expected outcome: The current value shown, and <paramref name="chosen"/> called when the player picks another.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="values">The values in the order of the list.</param>
    /// <param name="current">The value shown first.</param>
    /// <param name="label">Names a value.</param>
    /// <param name="chosen">Called with the value the player picks.</param>
    public OptionPick(IReadOnlyList<T> values, T current, Func<T, string> label, Action<T> chosen)
    {
        _values = values;
        Button = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, FocusMode = Control.FocusModeEnum.None, FitToLongestItem = false, ClipText = true };
        for (int index = 0; index < values.Count; index++)
        {
            Button.AddItem(label(values[index]), index);
        }

        Set(current);
        Button.ItemSelected += index => chosen(_values[(int)index]);
    }

    /// <summary>Shows a value without raising a choice.</summary>
    /// <remarks>
    /// <para>Purpose: The popover follows the options when something else changed them.</para>
    /// <para>When to use: When the options change.</para>
    /// <para>Expected outcome: The list shows the value, or the first one when it is not in the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="current">The value to show.</param>
    public void Set(T current)
    {
        int at = -1;
        for (int index = 0; index < _values.Count; index++)
        {
            if (EqualityComparer<T>.Default.Equals(_values[index], current))
            {
                at = index;
            }
        }

        Button.Selected = Math.Max(at, 0);
    }
}
