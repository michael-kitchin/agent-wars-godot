using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The dialog that announces the end of the match.</summary>
/// <remarks>
/// <para>Purpose: Names the winner with its numbered seat flag, or says that no side won. New game returns to the new-game screen.</para>
/// <para>When to use: The match chrome owns one and opens it with <see cref="Show"/>.</para>
/// <para>Expected outcome: Closes only by its button.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MatchOverDialog : ModalDialog
{
    /// <summary>The winner's flag and the sentence.</summary>
    private readonly MatchOverLine _line = new(300f);

    /// <summary>Raised by New game.</summary>
    /// <remarks>
    /// <para>Purpose: The client frees the match and returns to the new-game screen.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised after the dialog closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? NewGameRequested;

    /// <summary>Builds the sentence and the button.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the content up once.</para>
    /// <para>When to use: By the game.</para>
    /// <para>Expected outcome: A hidden dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchOverDialog()
    {
        Body.AddChild(Heading("Match over"));
        Body.AddChild(_line);
        var again = DialogButton("New game", "NewGame");
        again.Pressed += () =>
        {
            Close();
            NewGameRequested?.Invoke();
        };
        Body.AddChild(again);
    }

    /// <summary>Opens the dialog with its words.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the winner's flag and the sentence.</para>
    /// <para>When to use: When the match has ended.</para>
    /// <para>Expected outcome: The dialog is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The words.</param>
    public void Show(MatchOverText text)
    {
        _line.Show(text);
        Open();
    }
}
