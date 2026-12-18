using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>The window that says how a battle ended.</summary>
/// <remarks>
/// <para>Purpose: Shows the result sentence with one Ok button, as the reference's annihilation overlay does for a battle between AI seats. It blocks the map and the chrome while it shows, and Escape does not close it.</para>
/// <para>When to use: One for each match, inside the end dialog layer. <see cref="BattleHost"/> asks it when a battle ends and the result is to be read.</para>
/// <para>Expected outcome: <see cref="OkPressed"/> is raised once for each press of Ok. The button's tip says whether a timer also closes the window.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BattleResultDialog : ModalDialog
{
    /// <summary>The sentence.</summary>
    private readonly Label _copy = Copy();

    /// <summary>The Ok button.</summary>
    private readonly Button _ok = DialogButton("Ok", "Ok");

    /// <summary>Raised when Ok is pressed.</summary>
    public event Action? OkPressed;

    /// <summary>Makes the window with its sentence and button.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the window once.</para>
    /// <para>When to use: By the end dialog layer.</para>
    /// <para>Expected outcome: A hidden window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleResultDialog()
    {
        Name = "BattleResult";
        Body.AddChild(_copy);
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddChild(_ok);
        Body.AddChild(row);
        _ok.Pressed += () => OkPressed?.Invoke();
    }

    /// <summary>Opens the window.</summary>
    /// <remarks>
    /// <para>Purpose: Shows a sentence over the battle.</para>
    /// <para>When to use: When a battle has ended and the player is to read how.</para>
    /// <para>Expected outcome: The window shows, and Ok has focus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentence">The result.</param>
    /// <param name="timed">Whether a timer also closes the window.</param>
    public void Ask(string sentence, bool timed)
    {
        _copy.Text = sentence;
        _ok.SetTip(timed ? ControlTipKind.BattleResultTimedOk : ControlTipKind.BattleResultOk);
        Open();
        _ok.GrabFocus();
    }
}
