using AgentWars.Core.Logging;
using AgentWars.Host.Runner;

GameLog.Configure(LogLevel.Info, new ConsoleLogSink());
GameLog.Info("Agent Wars host started");
