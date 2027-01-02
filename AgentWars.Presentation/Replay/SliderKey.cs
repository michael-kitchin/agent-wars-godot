namespace AgentWars.Presentation.Replay;

/// <summary>A key that moves the step slider and that Godot's horizontal slider does not know.</summary>
/// <remarks>
/// <para>Purpose: Names the keys for <see cref="SliderKeys.Move"/> without a Godot type.</para>
/// <para>When to use: When a key is pressed while the slider has the focus.</para>
/// <para>Expected outcome: One of the four values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum SliderKey
{
    /// <summary>The Up arrow, one step later.</summary>
    Up,

    /// <summary>The Down arrow, one step earlier.</summary>
    Down,

    /// <summary>Page Up, a tenth of the recording later.</summary>
    PageUp,

    /// <summary>Page Down, a tenth of the recording earlier.</summary>
    PageDown,
}
