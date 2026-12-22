using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Opens and closes the new-game screen over a match, and gives it the result of a finished one.</summary>
/// <remarks>
/// <para>Purpose: The game menu's New game sets up a game while a match goes on, and a finished match shows its result on the same screen. This holds those rules apart from the client.</para>
/// <para>When to use: One for the client, used when the game menu, the screen's close control or a finished match asks.</para>
/// <para>Expected outcome: The screen shows above the match with the player's choices kept.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class NewGameOverMatch
{
    /// <summary>The new-game screen.</summary>
    private readonly LobbyScreen _lobby;

    /// <summary>The control that holds the screens.</summary>
    private readonly Control _root;

    /// <summary>Gives the choices the player last made.</summary>
    private readonly Func<LobbyModel?> _chosen;

    /// <summary>Joins the screen and the choices.</summary>
    /// <remarks>
    /// <para>Purpose: The class draws nothing of its own.</para>
    /// <para>When to use: When the client is built.</para>
    /// <para>Expected outcome: An object that changes the screen on request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lobby">The new-game screen.</param>
    /// <param name="root">The control that holds the screens.</param>
    /// <param name="chosen">Gives the choices the player last made.</param>
    public NewGameOverMatch(LobbyScreen lobby, Control root, Func<LobbyModel?> chosen)
    {
        _lobby = lobby;
        _root = root;
        _chosen = chosen;
    }

    /// <summary>Opens the screen over the match.</summary>
    /// <remarks>
    /// <para>Purpose: New game in the game menu sets up a game while the match goes on. A screen that opens anew never shows an old result.</para>
    /// <para>When to use: When the match raises its new-game request.</para>
    /// <para>Expected outcome: The panel shows at the corner, expanded, above the match, with its choices kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasMatch">Whether a match is on screen.</param>
    public void Open(bool hasMatch)
    {
        if (!hasMatch)
        {
            return;
        }

        _lobby.SetOverMatch(true);
        _lobby.Reopen(_chosen());
        _lobby.Visible = true;
        _root.MoveChild(_lobby, -1);
    }

    /// <summary>Hides the new-game screen that shows a result, or shows it again, without closing it.</summary>
    /// <remarks>
    /// <para>Purpose: The replay of a finished match shows the result screen only on its last step. Its state stays as the player left it.</para>
    /// <para>When to use: When the replay moves off or back to the last step, and when it ends.</para>
    /// <para>Expected outcome: The screen is hidden or shown. Nothing happens when the screen is not over a match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="aside">True to hide the screen, false to show it.</param>
    public void SetAside(bool aside)
    {
        if (_lobby.OverMatch)
        {
            _lobby.Visible = !aside;
        }
    }

    /// <summary>Closes the screen and returns to the match.</summary>
    /// <remarks>
    /// <para>Purpose: The close button and Escape of the screen over a match.</para>
    /// <para>When to use: When the screen raises its close request.</para>
    /// <para>Expected outcome: The screen hides and its choices stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close()
    {
        _lobby.Visible = false;
        _lobby.SetOverMatch(false);
    }

    /// <summary>Shows the result of a finished match on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: When the screen is already open over the match, it switches to the result and keeps the player's choices, as the reference does when a match ends under its open dialog. Otherwise it opens first.</para>
    /// <para>When to use: When the match raises its result.</para>
    /// <para>Expected outcome: The screen shows the Result section above the Map section, with no close control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hasMatch">Whether a match is on screen.</param>
    /// <param name="result">The heading, the date line and the result line.</param>
    public void ShowResult(bool hasMatch, MatchResultText result)
    {
        if (!hasMatch)
        {
            return;
        }

        if (!(_lobby.Visible && _lobby.OverMatch))
        {
            Open(true);
        }

        _lobby.ShowResult(result);
    }
}
