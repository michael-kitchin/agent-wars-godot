using System.Reflection;
using System.Runtime.InteropServices;
using AgentWars.Core.Logging;

namespace AgentWars.Host.Runner;

/// <summary>Sets up the host program's log and its handlers of errors that nothing caught.</summary>
/// <remarks>
/// <para>Purpose: The console's log reads like the client's: a time on every line, the home folder hidden, a header line, and a file that the operator can find and send. An error that no code caught is logged with its stack in place of ending the program in silence.</para>
/// <para>When to use: <see cref="Begin"/> first in the program, and <see cref="Start"/> once the options are parsed.</para>
/// <para>Expected outcome: Every line of the run reaches the console, and the file for <c>local</c>, <c>host</c> and <c>dedicated</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HostDiagnostics
{
    /// <summary>Starts the console log and subscribes the handlers of errors that nothing caught.</summary>
    /// <remarks>
    /// <para>Purpose: Lines written while the command line is read already have a time and no home folder.</para>
    /// <para>When to use: The first thing the program does.</para>
    /// <para>Expected outcome: The log goes to the console at the Info level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static void Begin()
    {
        GameLog.Configure(LogLevel.Info, Sink(null));
        AppDomain.CurrentDomain.UnhandledException += (_, eventArgs) =>
        {
            if (eventArgs.ExceptionObject is Exception exception)
            {
                GameLog.Error(exception, "An unhandled error stops the host");
            }
            else
            {
                GameLog.Error("An unhandled error stops the host");
            }
        };
        TaskScheduler.UnobservedTaskException += (_, eventArgs) =>
        {
            GameLog.Error(eventArgs.Exception, "A background task failed and nothing handled it");
            eventArgs.SetObserved();
        };
    }

    /// <summary>Opens the log file and writes the header.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the options' log level and, for the modes that write one, the file.</para>
    /// <para>When to use: After the options were parsed.</para>
    /// <para>Expected outcome: The file, or null for a joiner or when the file could not be made. The header and the path of the file come first, whatever the log level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The options.</param>
    public static HostLogFile? Start(RunnerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        HostLogFile? file = null;
        if (options.Mode != RunnerMode.Join && LogsFolder.For(options) is { } folder)
        {
            file = HostLogFile.Open(folder, DateTimeOffset.Now, Environment.ProcessId);
        }

        HostLogSink sink = Sink(file);
        GameLog.Configure(options.LogLevel, sink);
        string version = typeof(HostDiagnostics).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? string.Empty;
        sink.Write(LogLevel.Info, LogHeaders.Line(BuildVersion.Of(version), DateTimeOffset.Now, [RuntimeInformation.OSDescription, RuntimeInformation.FrameworkDescription, $"{options.Mode.ToString().ToLowerInvariant()} mode"]));
        if (file is not null)
        {
            sink.Write(LogLevel.Info, $"The log file is {file.Path}");
        }

        return file;
    }

    /// <summary>Makes the sink for the console and an optional file.</summary>
    /// <param name="file">The log file, or null.</param>
    private static HostLogSink Sink(HostLogFile? file) =>
        new(new ConsoleLogSink(), file, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), OperatingSystem.IsWindows());
}
