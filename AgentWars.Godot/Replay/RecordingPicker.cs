using Godot;

namespace AgentWars.Godot.Replay;

/// <summary>The button that picks an Electron recording to watch.</summary>
/// <remarks>
/// <para>Purpose: "Watch a recording…" opens the system's file dialog, filtered to <c>*.agentwars</c>, and raises the chosen path. It reads nothing itself.</para>
/// <para>When to use: The new-game screen's bar holds one.</para>
/// <para>Expected outcome: <see cref="Chosen"/> is raised once for each file that the player picks. Cancelling the dialog raises nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class RecordingPicker : Button
{
    /// <summary>The file dialog.</summary>
    private readonly FileDialog _dialog = new()
    {
        Name = "RecordingDialog",
        Title = "Watch a recording",
        FileMode = FileDialog.FileModeEnum.OpenFile,
        Access = FileDialog.AccessEnum.Filesystem,
        UseNativeDialog = true,
    };

    /// <summary>Raised with the path of the file that the player picked.</summary>
    /// <remarks>
    /// <para>Purpose: The game client opens the recording on a worker.</para>
    /// <para>When to use: Listen to it once. The path is never logged.</para>
    /// <para>Expected outcome: Raised once for each pick.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? Chosen;

    /// <summary>Builds the button and its dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the text and the filter.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A button that opens the dialog when pressed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        Name = "WatchRecording";
        Text = "Watch a recording…";
        AgentWars.Godot.Chrome.ControlTip.SetTip(this, "Replay a match that the Electron game recorded.");
        FocusMode = FocusModeEnum.None;
        _dialog.AddFilter("*.agentwars", "Agent Wars recording");
        _dialog.FileSelected += path => Chosen?.Invoke(path);
        AddChild(_dialog);
        Pressed += Open;
    }

    /// <summary>Opens the file dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Lets another screen open the same dialog as the button.</para>
    /// <para>When to use: When a recording is asked for.</para>
    /// <para>Expected outcome: The dialog shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Open() => _dialog.PopupCenteredRatio(0.6f);
}
