using AgentWars.Core.Logging;
using AgentWars.Host.Runner;

GameLog.Configure(LogLevel.Info, new ConsoleLogSink());
RunnerOptions options;
try
{
    options = RunnerOptions.Parse(args);
    PackFolders.Check(options);
}
catch (FormatException exception)
{
    // One sentence, as the save-file document promises: no exception type and no stack trace.
    GameLog.Info("The command line is not valid: {0}", exception.Message);
    GameLog.Info("{0}", RunnerOptions.UsageText);
    return 2;
}

GameLog.Configure(options.LogLevel, new ConsoleLogSink());
using var cancellation = new CancellationTokenSource();
var finished = new TaskCompletionSource();

// The dedicated host also hears the stop signal and a closed window, and its handlers wait until the stop is done.
using DedicatedStop? stop = options.Mode == RunnerMode.Dedicated ? new DedicatedStop(cancellation, finished.Task) : null;
if (stop is null)
{
    Console.CancelKeyPress += (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellation.Cancel();
    };
}

try
{
    await MatchRunner.RunAsync(options, cancellation.Token).ConfigureAwait(false);
    return 0;
}
catch (Exception exception)
{
    return ProgramExit.Report(exception);
}
finally
{
    finished.TrySetResult();
}
