using AgentWars.Core.Logging;
using AgentWars.Presentation.Diagnostics;
using Godot;

namespace AgentWars.Godot;

/// <summary>Sets up the client's log and writes its header.</summary>
/// <remarks>
/// <para>Purpose: Gathers what the log's first line says, and connects the logger to the engine's output.</para>
/// <para>When to use: <c>Main</c> starts it first and stops it when the client closes.</para>
/// <para>Expected outcome: The log has its header line before any other line of the run.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ClientDiagnostics
{
    /// <summary>Makes the object only <see cref="Start"/> uses.</summary>
    private ClientDiagnostics()
    {
    }

    /// <summary>Configures the logger and writes the header.</summary>
    /// <remarks>
    /// <para>Purpose: The log sink stamps and redacts each line. The header names the version, the system, Godot and the graphics, and nothing personal.</para>
    /// <para>When to use: Once, when the main scene is ready.</para>
    /// <para>Expected outcome: One header line in the log.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The running diagnostics.</returns>
    public static ClientDiagnostics Start()
    {
        string home = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
        GameLog.Configure(LogLevel.Info, new GodotLogSink(home, OperatingSystem.IsWindows()));
        var facts = new LogHeaderFacts(
            BuildVersion.Of(ClientVersion.Informational),
            OS.GetName() + " " + OS.GetVersion(),
            Engine.GetVersionInfo()["string"].AsString(),
            RenderingServer.GetCurrentRenderingMethod() + " (" + RenderingServer.GetCurrentRenderingDriverName() + ")",
            RenderingServer.GetVideoAdapterName(),
            DateTimeOffset.Now);
        GameLog.Info("{0}", LogHeader.Line(facts));
        return new ClientDiagnostics();
    }

    /// <summary>Silences the log.</summary>
    /// <remarks>
    /// <para>Purpose: A match that closes on the thread pool must not write to the engine's log after the engine has gone.</para>
    /// <para>When to use: When the client closes.</para>
    /// <para>Expected outcome: Later log lines go nowhere.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static void Stop() => GameLog.Configure(LogLevel.Info, null);
}
