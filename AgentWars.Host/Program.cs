using AgentWars.Core.Logging;
using AgentWars.Host.Runner;

GameLog.Configure(LogLevel.Info, new ConsoleLogSink());
RunnerOptions options;
try
{
    options = RunnerOptions.Parse(args);
}
catch (FormatException exception)
{
    GameLog.Info("{0}", exception.Message);
    GameLog.Info("{0}", RunnerOptions.UsageText);
    return 2;
}

GameLog.Configure(options.LogLevel, new ConsoleLogSink());
using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};
try
{
    await MatchRunner.RunAsync(options, cancellation.Token).ConfigureAwait(false);
    return 0;
}
catch (OperationCanceledException exception)
{
    GameLog.Error(exception, "The match was cancelled");
    return 1;
}
catch (Exception exception) when (exception is InvalidOperationException or IOException or ArgumentException or TimeoutException or System.Net.Sockets.SocketException)
{
    GameLog.Error(exception, "The match failed");
    return 1;
}
