using AgentWars.Presentation.Forms;
using Godot;

namespace AgentWars.Godot.Chrome.Forms;

/// <summary>What a <see cref="FormColumns"/> entry is.</summary>
/// <remarks>
/// <para>Purpose: Tells the container how to place an entry.</para>
/// <para>When to use: Set by the container's Add methods.</para>
/// <para>Expected outcome: One of five roles.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal enum FormRole
{
    /// <summary>A label and its control.</summary>
    Pair,

    /// <summary>A check box with its own text, on a row of its own.</summary>
    Check,

    /// <summary>A muted wrapping line under a field, on a row of its own.</summary>
    Note,

    /// <summary>A control that spans the whole form.</summary>
    Wide,

    /// <summary>A mark that ends the current row.</summary>
    EndRow,
}

/// <summary>One entry of a form, and the handle that a screen gets for a pair.</summary>
/// <remarks>
/// <para>Purpose: Holds a pair's label, control and kind, with an optional lead, tag and alignment control, so the container knows which child is which.</para>
/// <para>When to use: The container makes one for each Add call. A screen sets <see cref="Lead"/>, <see cref="Tag"/> and <see cref="AlignTo"/> on the handle of <see cref="FormColumns.AddPair"/>.</para>
/// <para>Expected outcome: Setting a lead or a tag adds that control to the form as a child.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class FormPair
{
    private readonly Action<Control> _adopt;
    private Control? _lead;
    private Control? _tag;

    /// <summary>Makes an entry.</summary>
    /// <remarks>
    /// <para>Purpose: Records the role, label, control and kind.</para>
    /// <para>When to use: Only <see cref="FormColumns"/> makes one.</para>
    /// <para>Expected outcome: An entry that adds a lead or tag through <paramref name="adopt"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="role">What the entry is.</param>
    /// <param name="control">The control, or null for an end-of-row mark.</param>
    /// <param name="adopt">Adds a child to the form.</param>
    public FormPair(FormRole role, Control? control, Action<Control> adopt)
    {
        Role = role;
        Control = control;
        _adopt = adopt;
    }

    /// <summary>What the entry is.</summary>
    public FormRole Role { get; }

    /// <summary>The label of a pair.</summary>
    public Label? Label { get; init; }

    /// <summary>The control, check box, note or wide control.</summary>
    public Control? Control { get; }

    /// <summary>What kind of control a pair holds.</summary>
    public FieldKind Kind { get; init; }

    /// <summary>The control inside a composite cell that the label lines up with.</summary>
    public Control? AlignTo { get; set; }

    /// <summary>A narrow control before the label, such as a seat badge.</summary>
    public Control? Lead
    {
        get => _lead;
        set
        {
            _lead = value;
            if (value is not null)
            {
                _adopt(value);
            }
        }
    }

    /// <summary>A narrow control after the label, such as a NEW tag.</summary>
    public Control? Tag
    {
        get => _tag;
        set
        {
            _tag = value;
            if (value is not null)
            {
                _adopt(value);
            }
        }
    }

    /// <summary>A wrapping check box's whole label, or null when it does not wrap.</summary>
    public string? FullText { get; init; }

    /// <summary>The label broken to the box's column in the latest measure.</summary>
    public string? Wrapped { get; set; }

    /// <summary>The box's width with <see cref="Wrapped"/>.</summary>
    public float WrappedWidth { get; set; }

    /// <summary>The height that <see cref="Wrapped"/> adds to what the box shows now.</summary>
    public float ExtraHeight { get; set; }

    /// <summary>The check mark's vertical offset that keeps it level with the first line of <see cref="Wrapped"/>.</summary>
    public int BoxOffset { get; set; }

    /// <summary>The row index in the model's input, set during a pass.</summary>
    public int Row { get; set; }

    /// <summary>The pair column in the model's input, set during a pass.</summary>
    public int Slot { get; set; }
}
