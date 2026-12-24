using AgentWars.Core.Logging;
using AgentWars.Godot.DocShots;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot;

/// <summary>Saves a picture of the map once it is drawn, then quits.</summary>
/// <remarks>
/// <para>Purpose: Lets a run with <c>screenshot=&lt;file&gt;</c> produce a picture for review. It waits until the map is loaded, 30 frames have been drawn and no map detail is loading, saves the viewport as a PNG, logs the path and quits. Without a window there is no picture, so it logs an error when the display server is headless.</para>
/// <para>When to use: The map view adds one when the launch option is given.</para>
/// <para>Expected outcome: A PNG at the path, and the program ends.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class MapScreenshot : Node
{
    /// <summary>The frames to draw after the map is loaded.</summary>
    /// <remarks>
    /// <para>Purpose: Lets shadows and mipmaps settle.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: 30.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int SettleFrames = 30;

    /// <summary>The frames drawn since the map loaded.</summary>
    /// <remarks>
    /// <para>Purpose: Counts to <see cref="SettleFrames"/>.</para>
    /// <para>When to use: By <see cref="_Process"/>.</para>
    /// <para>Expected outcome: 0 before the load.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _frames;

    /// <summary>The frames since the screen that the panel opens from was first shown.</summary>
    /// <remarks>
    /// <para>Purpose: A limit that only catches a hang: a panel that cannot be opened in this many frames ends the run with an error.</para>
    /// <para>When to use: By <see cref="_Process"/>, with <see cref="Panel"/>.</para>
    /// <para>Expected outcome: 0 until the screen is shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _panelFrames;

    /// <summary>Opens the named dialog, or null before the first frame that needs it.</summary>
    private LaunchPanelOpener? _opener;

    /// <summary>Whether the named dialog is open.</summary>
    private bool _panelOpen;

    /// <summary>The frames that a panel gets to open once its screen is shown. It only catches a hang.</summary>
    private const int PanelFrames = 1800;

    /// <summary>The file to write.</summary>
    /// <remarks>
    /// <para>Purpose: The path from the launch option.</para>
    /// <para>When to use: Set before adding the node.</para>
    /// <para>Expected outcome: A file path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Path { get; set; } = string.Empty;

    /// <summary>Tells whether the map is loaded and ready.</summary>
    /// <remarks>
    /// <para>Purpose: Polled each frame.</para>
    /// <para>When to use: Set before adding the node.</para>
    /// <para>Expected outcome: A function that returns true once everything to be drawn is there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<bool> IsReady { get; set; } = () => true;

    /// <summary>The dialog to open before the picture.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the picture show one named dialog, so that each can be checked by eye. With a panel the picture waits for the dialog to open, and not for <see cref="IsReady"/>, which waits for a match that a hosted lobby never starts. The Match tab also waits for the drawn match.</para>
    /// <para>When to use: Set before adding the node.</para>
    /// <para>Expected outcome: <see cref="LaunchPanel.None"/> leaves the picture as it was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LaunchPanel Panel { get; set; }

    /// <summary>The documentation shot to stage before the picture.</summary>
    /// <remarks>
    /// <para>Purpose: With a shot the picture waits until the client's state stands, then the crop rectangle is written beside it. See <see cref="DocShotDirector"/>.</para>
    /// <para>When to use: Set before adding the node.</para>
    /// <para>Expected outcome: <see cref="DocShot.None"/> leaves the picture as it was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public DocShot DocShot { get; set; }

    /// <summary>Stages the documentation shot, or null without one.</summary>
    private DocShotDirector? _director;

    /// <summary>Prepares the window for a documentation shot.</summary>
    /// <remarks>
    /// <para>Purpose: A shot needs a borderless window of the size that <c>--resolution</c> gave.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: Nothing changes without a shot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        if (DocShot != DocShot.None)
        {
            _director = new DocShotDirector(DocShot) { FailurePicture = Path + ".failed.png" };
            _director.PrepareWindow();
        }
    }

    /// <summary>Tells whether the map will never be ready.</summary>
    /// <remarks>
    /// <para>Purpose: Ends a run whose map or battle could not be loaded, so a script does not wait for a picture that never comes.</para>
    /// <para>When to use: Set before adding the node.</para>
    /// <para>Expected outcome: A function that returns true once the load has failed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<bool> HasFailed { get; set; } = () => false;

    /// <summary>Counts frames and saves the picture.</summary>
    /// <remarks>
    /// <para>Purpose: The wait described above.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The program quits after saving, or with exit code 1 when the load failed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (HasFailed())
        {
            SetProcess(false);
            GameLog.Error(new InvalidOperationException("Nothing to draw"), "No screenshot was saved, because the map or battle could not be loaded");
            ProgramExit.Quit(this, 1);
            return;
        }

        if (_director is not null)
        {
            if ((_director.WaitsForClient && !IsReady()) || !_director.Step(GetTree()))
            {
                if (_director.Failed)
                {
                    SetProcess(false);
                    ProgramExit.Quit(this, 1);
                }

                return;
            }
        }
        else if (Panel != LaunchPanel.None ? !PanelReady() : !IsReady())
        {
            return;
        }

        if (++_frames < SettleFrames || GetTree().GetFirstNodeInGroup(MapMeasurement.LoadingGroup) is not null)
        {
            return;
        }

        SetProcess(false);
        if (DisplayServer.GetName() == "headless")
        {
            GameLog.Error(new InvalidOperationException("No window"), "A screenshot needs a window, and the display server is headless");
        }
        else
        {
            Error error = (_director?.Picture(GetTree()) ?? GetViewport().GetTexture().GetImage()).SavePng(Path);
            if (error == Error.Ok)
            {
                GameLog.Info("Screenshot saved to {0}", Path);
                _director?.WriteSidecar(GetTree(), Path);
            }
            else
            {
                GameLog.Error(new IOException(error.ToString()), "The screenshot could not be saved to {0}", Path);
            }
        }

        ProgramExit.Quit(this);
    }

    /// <summary>Opens the named dialog and tells whether it is open.</summary>
    /// <remarks>
    /// <para>Purpose: The picture waits for it. The limit counts only from the first frame on which the screen is shown, so a slow map read does not count.</para>
    /// <para>When to use: Each frame while <see cref="Panel"/> is set.</para>
    /// <para>Expected outcome: True once the dialog is open. After <see cref="PanelFrames"/> frames without it the run logs an error and exits with 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool PanelReady()
    {
        if (_panelOpen)
        {
            return true;
        }

        _opener ??= new LaunchPanelOpener(Panel);
        if (!_opener.CanTry(GetTree()) || (Panel == LaunchPanel.SettingsMatch && !IsReady()))
        {
            return false;
        }

        if (_opener.TryOpen(GetTree()))
        {
            _panelOpen = true;
            return true;
        }

        if (++_panelFrames > PanelFrames)
        {
            SetProcess(false);
            GameLog.Error(new InvalidOperationException("Panel not open"), "The panel {0} could not be opened, so no screenshot was saved", LaunchPanels.Name(Panel));
            ProgramExit.Quit(this, 1);
        }

        return false;
    }
}
