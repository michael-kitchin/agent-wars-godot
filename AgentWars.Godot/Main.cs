using AgentWars.Core.Logging;
using AgentWars.Host.Runner;
using AgentWars.Presentation.Map;
using AgentWars.Godot.Play;
using Godot;

namespace AgentWars.Godot;

/// <summary>Root node of the client's main scene.</summary>
/// <remarks>
/// <para>Purpose: Sets up logging, logs that the client is ready, which the load check reads, and adds the map proof or the game from the launch options. Naming a host type here makes the engine load the whole host assembly.</para>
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
        if (MapLaunchOptions.Parse(OS.GetCmdlineUserArgs()).OpensMapProof)
        {
            AddChild(GD.Load<PackedScene>("res://MapView.tscn").Instantiate());
        }
        else
        {
            AddChild(new GameClient { Name = "GameClient" });
        }
    }

    /// <summary>Silences the log when the client closes.</summary>
    /// <remarks>
    /// <para>Purpose: A match that closes on the thread pool must not write to the engine's log after the engine has gone.</para>
    /// <para>When to use: Called by the engine when the root leaves the tree, after its children.</para>
    /// <para>Expected outcome: Later log lines go nowhere.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _ExitTree() => GameLog.Configure(LogLevel.Info, null);
}
