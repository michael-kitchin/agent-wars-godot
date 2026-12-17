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
internal sealed class ClientDiagnostics : IDisposable
{
    /// <summary>The engine logger that counts errors.</summary>
    private readonly ErrorWatch _watch;

    /// <summary>Makes the object only <see cref="Start"/> uses.</summary>
    /// <remarks>
    /// <para>Purpose: Creates the count and the engine logger that feeds it.</para>
    /// <para>When to use: Only <see cref="Start"/> calls it.</para>
    /// <para>Expected outcome: Nothing is connected yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private ClientDiagnostics()
    {
        _watch = new ErrorWatch { Errors = Errors };
    }

    /// <summary>The unexpected errors of this run, for the notice.</summary>
    public UnexpectedErrors Errors { get; } = new();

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
        var diagnostics = new ClientDiagnostics();
        OS.AddLogger(diagnostics._watch);
        AppDomain.CurrentDomain.UnhandledException += diagnostics.OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        return diagnostics;
    }

    /// <summary>Disconnects the watchers and silences the log.</summary>
    /// <remarks>
    /// <para>Purpose: A match that closes on the thread pool must not write to the engine's log after the engine has gone, and an editor that reloads assemblies must not keep old handlers.</para>
    /// <para>When to use: When the client closes, through <c>Dispose</c>.</para>
    /// <para>Expected outcome: Later log lines go nowhere.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
        OS.RemoveLogger(_watch);
        _watch.Dispose();
        GameLog.Configure(LogLevel.Info, null);
    }

    /// <summary>Logs the exception that is about to end the process.</summary>
    /// <remarks>
    /// <para>Purpose: The process ends as .NET decides, and the log says why.</para>
    /// <para>When to use: .NET calls it for an exception on any thread that nothing caught.</para>
    /// <para>Expected outcome: One error line with the exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sender">Not used.</param>
    /// <param name="e">The event data.</param>
    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        Exception exception = e.ExceptionObject as Exception
            ?? new InvalidOperationException("A non-exception object was thrown: " + e.ExceptionObject?.GetType().Name);
        GameLog.Error(exception, "An unhandled error stops the client");
    }

    /// <summary>Logs a background task that failed without anyone looking.</summary>
    /// <remarks>
    /// <para>Purpose: The log gets the failure. It is not counted for the notice, which only engine and script errors raise, because a task that was walked away from can fail long after its cause, at the next garbage collection.</para>
    /// <para>When to use: .NET calls it when a faulted task is collected unobserved.</para>
    /// <para>Expected outcome: One error line and the failure marked as observed. The count does not change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sender">Not used.</param>
    /// <param name="e">The event data.</param>
    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        GameLog.Error(e.Exception, "A background task failed and nothing handled it");
        e.SetObserved();
    }
}
