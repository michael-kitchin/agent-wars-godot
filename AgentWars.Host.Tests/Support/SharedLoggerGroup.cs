using AgentWars.Core.Logging;

namespace AgentWars.Host.Tests.Support;

/// <summary>The shared logger is process-wide state, so every test that sets it runs while no other test does.</summary>
/// <remarks>
/// <para>Purpose: Names the xUnit collection that turns off parallelism for logger tests. xUnit looks for this definition in the test project itself, so the one of the core tests does not count here, and without it the collection runs beside other tests whose log lines would reach its sink.</para>
/// <para>When to use: Mark any test class that calls <see cref="GameLog.Configure"/>.</para>
/// <para>Expected outcome: Tests in the collection never overlap with any other test.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[CollectionDefinition("SharedLogger", DisableParallelization = true)]
public sealed class SharedLoggerGroup;
