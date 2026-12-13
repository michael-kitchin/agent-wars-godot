using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The button that ends planning.</summary>
/// <remarks>
/// <para>Purpose: Shows a <see cref="ReadyState"/>: its label, an optional second line and whether it can be pressed. It decides nothing; the state says which press the click means.</para>
/// <para>When to use: Add it to the top bar, call <see cref="Show"/> whenever the state changes, and listen to <see cref="PressedWith"/>.</para>
/// <para>Expected outcome: <see cref="PressedWith"/> is raised with the state's press when an enabled button is clicked.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ReadyButton : Button
{
    /// <summary>The press that a click means now.</summary>
    private ReadyPress _press;

    /// <summary>Raised when the button is clicked.</summary>
    /// <remarks>
    /// <para>Purpose: The game sends Ready, Un-ready or the next turn.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised only for a press other than none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ReadyPress>? PressedWith;

    /// <summary>Sets the size and connects the click.</summary>
    /// <remarks>
    /// <para>Purpose: A fixed width keeps the bar from moving when the label changes.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A button of 150 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(150f, 0f);
        Pressed += () =>
        {
            if (_press != ReadyPress.None)
            {
                PressedWith?.Invoke(_press);
            }
        };
    }

    /// <summary>Shows a state.</summary>
    /// <remarks>
    /// <para>Purpose: Copies the label, second line and enabled flag.</para>
    /// <para>When to use: When the state changes, and once a second for a changing time.</para>
    /// <para>Expected outcome: The button reads like the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    public void Show(ReadyState state)
    {
        _press = state.Press;
        Disabled = !state.IsEnabled;
        Text = state.SecondLine is { } second ? $"{state.Label}\n{second}" : state.Label;
    }
}
