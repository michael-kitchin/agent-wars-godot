using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>A dialog that asks one question and has a confirming button and Cancel.</summary>
/// <remarks>
/// <para>Purpose: Leaving a match, starting another and quitting end a match that cannot be opened again, so each asks first.</para>
/// <para>When to use: From the game menu.</para>
/// <para>Expected outcome: The dialog shows a heading and a sentence. Its confirming button raises <see cref="Confirmed"/>, and Cancel or Escape closes it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ConfirmDialog : ModalDialog
{
    /// <summary>The heading.</summary>
    private readonly Label _heading = Heading();

    /// <summary>The sentence.</summary>
    private readonly Label _copy = Copy();

    /// <summary>The confirming button.</summary>
    private readonly Button _confirm = DialogButton("Confirm", "Confirm");

    /// <summary>The Cancel button.</summary>
    private readonly Button _cancel = DialogButton("Cancel", "Cancel");

    /// <summary>Raised when the confirming button is pressed.</summary>
    public event Action? Confirmed;

    /// <summary>Builds the dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the heading, the sentence and the two buttons.</para>
    /// <para>When to use: When the chrome is made.</para>
    /// <para>Expected outcome: A closed dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConfirmDialog()
    {
        Name = "ConfirmDialog";
        Body.AddChild(_heading);
        Body.AddChild(_copy);
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 8);
        buttons.AddChild(_confirm);
        buttons.AddChild(_cancel);
        Body.AddChild(buttons);
        _confirm.Pressed += () =>
        {
            Close();
            Confirmed?.Invoke();
        };
        _cancel.Pressed += Close;
    }

    /// <summary>Asks a question.</summary>
    /// <remarks>
    /// <para>Purpose: The same dialog serves Leave match, New game and Quit.</para>
    /// <para>When to use: When one of them is chosen while a match runs.</para>
    /// <para>Expected outcome: The dialog opens with Cancel focused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="heading">The question.</param>
    /// <param name="copy">What happens.</param>
    /// <param name="confirm">The label of the confirming button.</param>
    public void Ask(string heading, string copy, string confirm)
    {
        _heading.Text = heading;
        _copy.Text = copy;
        _confirm.Text = confirm;
        Open();
        _cancel.GrabFocus();
    }

    /// <summary>Closes the dialog on Escape.</summary>
    /// <remarks>
    /// <para>Purpose: Escape cancels, and nothing underneath sees it.</para>
    /// <para>When to use: By the engine, for each key.</para>
    /// <para>Expected outcome: The dialog closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input.</param>
    public override void _Input(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Echo: false, Keycode: global::Godot.Key.Escape })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }
}
