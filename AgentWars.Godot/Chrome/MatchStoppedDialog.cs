using AgentWars.Presentation.Diagnostics;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The dialog that says a match ended in an error and offers the way out.</summary>
/// <remarks>
/// <para>Purpose: The reference runs its match in the window's own process, so it has no such screen. Here the host can stop while the client still shows the last view, and without this the player could only close the window. One button leaves the match and goes back to the new-game screen.</para>
/// <para>When to use: The client opens it when the connection to the host ends before the match is over.</para>
/// <para>Expected outcome: A modal dialog with a heading, a sentence and a "New game" button that raises <see cref="LeaveRequested"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MatchStoppedDialog : ModalDialog
{
    /// <summary>Raised when the button is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The client frees the match and shows the new-game screen.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised after the dialog closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? LeaveRequested;

    /// <summary>Builds the dialog's words and button.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the heading, the sentence and the button.</para>
    /// <para>When to use: Once, when the end dialogs are built.</para>
    /// <para>Expected outcome: A hidden dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchStoppedDialog()
    {
        Body.AddChild(Heading("The match stopped"));
        Label copy = Copy();
        copy.Text = FailureTexts.MatchStopped;
        Body.AddChild(copy);
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        Button leave = DialogButton("New game", "Leave");
        leave.Pressed += () =>
        {
            Close();
            LeaveRequested?.Invoke();
        };
        Button openLog = DialogButton(FailureTexts.OpenLogFolder, "OpenLog");
        openLog.Pressed += LogFolder.Open;
        buttons.AddChild(openLog);
        buttons.AddChild(leave);
        Body.AddChild(buttons);
    }
}
