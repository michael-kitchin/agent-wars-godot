using AgentWars.Core.Logging;
using Godot;

namespace AgentWars.Godot;

/// <summary>Shows the folder of the engine's log in the system's file manager.</summary>
/// <remarks>
/// <para>Purpose: A player who reports a problem can find the log without knowing where the engine keeps it. The path is never shown or logged, because it holds the player's user name.</para>
/// <para>When to use: From the About tab, the loading screen's failure and the dialog that says a match stopped.</para>
/// <para>Expected outcome: The folder opens, and is made first when it is missing.</para>
/// <para>Exceptions: None. A failure logs one line with the engine's error code.</para>
/// </remarks>
internal static class LogFolder
{
    /// <summary>The engine's own default for the log file.</summary>
    private const string DefaultLogPath = "user://logs/godot.log";

    /// <summary>Opens the folder of the log file.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the project's log path setting and shows its folder.</para>
    /// <para>When to use: When a player presses Open log folder.</para>
    /// <para>Expected outcome: The system's file manager shows the folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static void Open()
    {
        string setting = ProjectSettings.GetSettingWithOverride("debug/file_logging/log_path").AsString();
        string logPath = string.IsNullOrWhiteSpace(setting) ? DefaultLogPath : setting;
        string folder = ProjectSettings.GlobalizePath(logPath.GetBaseDir());
        if (!DirAccess.DirExistsAbsolute(folder))
        {
            Error made = DirAccess.MakeDirRecursiveAbsolute(folder);
            if (made != Error.Ok)
            {
                GameLog.Info("The log folder could not be shown ({0})", made);
                return;
            }
        }

        Error shown = OS.ShellShowInFileManager(folder, true);
        if (shown != Error.Ok)
        {
            GameLog.Info("The log folder could not be shown ({0})", shown);
        }
    }
}
