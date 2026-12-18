using AgentWars.Core.Logging;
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

        if (!IsReady())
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
            Error error = GetViewport().GetTexture().GetImage().SavePng(Path);
            if (error == Error.Ok)
            {
                GameLog.Info("Screenshot saved to {0}", Path);
            }
            else
            {
                GameLog.Error(new IOException(error.ToString()), "The screenshot could not be saved to {0}", Path);
            }
        }

        ProgramExit.Quit(this);
    }
}
