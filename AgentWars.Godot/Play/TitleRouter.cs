using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Does what a title button says and brings the title back.</summary>
/// <remarks>
/// <para>Purpose: Leads from the title screen to the new-game screen, a saved match, the recording dialog, Settings or the exit, so that the game client only switches between its screens.</para>
/// <para>When to use: Built once by <see cref="GameClient"/>, after the three screens exist.</para>
/// <para>Expected outcome: The matching screen shows. Watch a recording opens the system's file dialog through the new-game screen's own button.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="title">The title screen.</param>
/// <param name="lobby">The new-game screen.</param>
/// <param name="settings">The Settings dialog that works without a match.</param>
/// <param name="join">The flow that joins a match on another computer.</param>
/// <param name="owner">The node that quits the program.</param>
/// <param name="resume">Finds the saved match that Continue opens and opens the Load panel.</param>
internal sealed class TitleRouter(TitleScreen title, LobbyScreen lobby, SettingsDialog settings, JoinFlow join, Node owner, TitleContinue resume)
{
    /// <summary>Does what a title button says.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the title's choices.</para>
    /// <para>When to use: When the title screen raises a choice.</para>
    /// <para>Expected outcome: The matching screen shows, the dialog opens or the program quits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="action">The button's action.</param>
    public void Choose(TitleAction action)
    {
        switch (action)
        {
            case TitleAction.NewGame:
                title.Visible = false;
                lobby.Visible = true;
                lobby.ResetOptions();
                break;
            case TitleAction.JoinMultiplayer:
                title.Visible = false;
                join.Open();
                break;
            case TitleAction.HostMultiplayer:
                title.Visible = !join.Hosting.OpenHosted();
                break;
            case TitleAction.Continue or TitleAction.LoadGame:
                resume.Choose(action);
                break;
            case TitleAction.WatchRecording:
                lobby.PickRecording();
                break;
            case TitleAction.Settings:
                settings.Toggle();
                break;
            case TitleAction.Quit:
                ProgramExit.Quit(owner);
                break;
        }
    }

    /// <summary>Shows the title screen again.</summary>
    /// <remarks>
    /// <para>Purpose: The new-game screen's Back.</para>
    /// <para>When to use: When Back is pressed.</para>
    /// <para>Expected outcome: The title shows and the new-game screen hides with its choices kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Show()
    {
        lobby.Visible = false;
        title.Visible = true;
    }
}
