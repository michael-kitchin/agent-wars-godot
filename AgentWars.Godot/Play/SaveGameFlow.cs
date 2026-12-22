using AgentWars.Core.Logging;
using AgentWars.Host.Replay;
using AgentWars.Presentation.Lobby;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Saves a copy of the running match to a file the player chooses.</summary>
/// <remarks>
/// <para>Purpose: The game menu's Save game…: the system's Save dialog, then a copy written on a worker, then a toast.</para>
/// <para>When to use: One for each played match, added to its chrome. <see cref="Open"/> is called when Save game… is chosen.</para>
/// <para>Expected outcome: A complete copy with the extension <c>.agentwars</c>. A failure shows one sentence and logs the exception type only, never the path. Cancel shows nothing.</para>
/// <para>Exceptions: None thrown to the caller.</para>
/// </remarks>
internal sealed partial class SaveGameFlow : Node
{
    /// <summary>The system's Save dialog.</summary>
    private readonly FileDialog _dialog = new()
    {
        Name = "SaveGameDialog",
        Title = "Save game",
        FileMode = FileDialog.FileModeEnum.SaveFile,
        Access = FileDialog.AccessEnum.Filesystem,
        UseNativeDialog = true,
    };

    /// <summary>This computer's settings, which remember the folder.</summary>
    private readonly ClientSettings _settings;

    /// <summary>Gives the access to the match file.</summary>
    private readonly Func<MatchFileAccess?> _files;

    /// <summary>Gives the suggested name for the file.</summary>
    private readonly Func<string> _suggest;

    /// <summary>Shows a sentence on the map.</summary>
    private readonly Action<string> _toast;

    /// <summary>The copy that is being written, or null.</summary>
    private Task? _writing;

    /// <summary>The name of the file being written.</summary>
    private string _writingName = string.Empty;

    /// <summary>The folder of the file being written.</summary>
    private string _writingFolder = string.Empty;

    /// <summary>Sets the flow up.</summary>
    /// <remarks>
    /// <para>Purpose: Takes what the flow reads and what it shows.</para>
    /// <para>When to use: When the match's chrome is built.</para>
    /// <para>Expected outcome: A node to add to the tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">This computer's settings.</param>
    /// <param name="files">Gives the access to the match file, or null when this computer does not hold it.</param>
    /// <param name="suggest">Gives the suggested file name.</param>
    /// <param name="toast">Shows a sentence on the map.</param>
    public SaveGameFlow(ClientSettings settings, Func<MatchFileAccess?> files, Func<string> suggest, Action<string> toast)
    {
        _settings = settings;
        _files = files;
        _suggest = suggest;
        _toast = toast;
        Name = "SaveGameFlow";
        AddChild(_dialog);
        _dialog.AddFilter("*.agentwars", "Agent Wars save");
        _dialog.FileSelected += Write;
    }

    /// <summary>Opens the Save dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Starts a save at the last folder, or at the documents folder.</para>
    /// <para>When to use: When Save game… is chosen and allowed.</para>
    /// <para>Expected outcome: The dialog shows with the suggested name. Nothing happens while a copy is being written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Open()
    {
        if (_writing is not null)
        {
            return;
        }

        string folder = _settings.Current.SaveFolder;
        _dialog.CurrentDir = Directory.Exists(folder) ? folder : OS.GetSystemDir(OS.SystemDir.Documents);
        _dialog.CurrentFile = _suggest();
        _dialog.PopupCenteredRatio(0.6f);
    }

    /// <summary>Checks the copy that is being written.</summary>
    /// <remarks>
    /// <para>Purpose: Reports the result on the main thread.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: One toast when the copy ends, and the folder is remembered after a success.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (_writing is not { IsCompleted: true } done)
        {
            return;
        }

        _writing = null;
        if (done.IsCompletedSuccessfully)
        {
            _settings.SaveFolder(_writingFolder);
            _toast(SaveLoadMessages.Saved(_writingName));
            return;
        }

        GameLog.Info("A save failed ({0})", done.Exception?.GetBaseException().GetType().Name ?? "unknown");
        _toast(SaveLoadMessages.SaveFailed);
    }

    /// <summary>Starts writing the copy to the chosen file.</summary>
    private void Write(string chosen)
    {
        MatchFileAccess? files = _files();
        if (files is null || _writing is not null)
        {
            return;
        }

        string name = SaveFileName.WithExtension(Path.GetFileName(chosen));
        _writingFolder = Path.GetDirectoryName(chosen) ?? string.Empty;
        _writingName = name;
        string target = Path.Combine(_writingFolder, name);
        _writing = Task.Run(() => files.SaveCopyAsync(target, CancellationToken.None));
    }
}
