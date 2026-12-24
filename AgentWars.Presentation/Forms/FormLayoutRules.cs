namespace AgentWars.Presentation.Forms;

/// <summary>The spacing and limits of a form's columns.</summary>
/// <remarks>
/// <para>Purpose: Names every number that the layout uses, so that a screen can tune one without changing the model.</para>
/// <para>When to use: Pass <see cref="Standard"/> unless a form needs other gaps.</para>
/// <para>Expected outcome: An immutable value with the defaults below.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record FormLayoutRules
{
    /// <summary>The gap between a label (or its tag) and the control column.</summary>
    public float Gap { get; init; } = 10f;

    /// <summary>The gap between a lead and its label, and between a label and its tag.</summary>
    public float SideGap { get; init; } = 6f;

    /// <summary>The gap between two pair columns.</summary>
    public float PairGap { get; init; } = 18f;

    /// <summary>The width that a label column never shrinks below, unless its widest label is narrower.</summary>
    public float LabelFloor { get; init; } = 72f;

    /// <summary>The width that a label column never grows past: longer labels wrap.</summary>
    public float LabelCap { get; init; } = 220f;

    /// <summary>The smallest share of its kind width that a control may shrink to.</summary>
    public float ControlShrink { get; init; } = 0.7f;

    /// <summary>Whether a single-pair form with room to spare gives it to its lists, so that they end at the form's right edge.</summary>
    public bool ListsFillRoom { get; init; }

    /// <summary>The rules that most forms use.</summary>
    public static FormLayoutRules Standard { get; } = new();
}
