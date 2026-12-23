namespace AgentWars.Presentation.Forms;

/// <summary>What a form's control is, so that controls of one kind in a column share one width.</summary>
/// <remarks>
/// <para>Purpose: Groups the controls of a column by kind, because text fields, drop-downs and check boxes each look best at their own size.</para>
/// <para>When to use: Every <see cref="FormRowSize"/> names one.</para>
/// <para>Expected outcome: <see cref="FormColumnLayout"/> gives every control of one kind in one pair column the largest width of that kind.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum FieldKind
{
    /// <summary>A drop-down list.</summary>
    List,

    /// <summary>A one-line text field.</summary>
    Text,

    /// <summary>A bare check box whose label is in the label column, or one that carries its own text.</summary>
    Check,

    /// <summary>A slider.</summary>
    Slider,

    /// <summary>A push button.</summary>
    Button,

    /// <summary>Read-only text.</summary>
    Value,

    /// <summary>A composite cell, such as a slider with its percentage.</summary>
    Other,
}
