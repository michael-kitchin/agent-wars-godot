using AgentWars.Core.Logging;
using AgentWars.Host.Runner;
using Godot;

namespace AgentWars.Godot;

/// <summary>Root node of the client's main scene.</summary>
/// <remarks>
/// <para>Purpose: Sets up logging and logs that the client is ready, which the load check reads. Naming a host type here makes the engine load the whole host assembly.</para>
/// <para>When to use: It is the script on <c>Main.tscn</c>; the engine creates it.</para>
/// <para>Expected outcome: One ready line naming the host assembly.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class Main : Node3D
{
    /// <summary>Sets the logger's sink and logs the ready line.</summary>
    public override void _Ready()
    {
        GameLog.Configure(LogLevel.Info, new GodotLogSink());
        GameLog.Info("Agent Wars client ready with {0}", typeof(ConsoleLogSink).Assembly.GetName().Name);
    }
}
