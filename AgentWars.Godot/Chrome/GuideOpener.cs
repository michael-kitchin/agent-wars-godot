using AgentWars.Core.Logging;
using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Opens the How to play guide in the player's web browser.</summary>
/// <remarks>
/// <para>Purpose: The game menu's How to play entry and the top bar's Help both open the one guide page. A browser that cannot be opened is told to the player in an error toast and logged in one line, as the reference does.</para>
/// <para>When to use: When How to play or Help is pressed.</para>
/// <para>Expected outcome: The system's browser shows the guide, or the toast says that it could not be opened.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class GuideOpener
{
    /// <summary>Opens the guide and reports a failure.</summary>
    /// <remarks>
    /// <para>Purpose: Calls the system to open the fixed address. The log line names the error and no address, because the address is fixed.</para>
    /// <para>When to use: On a press of How to play or Help.</para>
    /// <para>Expected outcome: Nothing more when the system accepted the address, otherwise one log line and one error toast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="showError">Shows a sentence on an error toast.</param>
    public static void Open(Action<string> showError)
    {
        ArgumentNullException.ThrowIfNull(showError);
        Error result = OS.ShellOpen(HowToPlayGuide.Url);
        if (result == Error.Ok)
        {
            return;
        }

        GameLog.Info("The How to play guide could not be opened ({0})", result);
        showError(HowToPlayGuide.FailedText);
    }
}
