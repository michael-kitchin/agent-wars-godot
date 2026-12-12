using Godot;

namespace HexToy.Client;

/// <summary>Root node of the toy scene.</summary>
/// <remarks>
/// <para>Purpose: Owns the toy's startup and, later, its current state.</para>
/// <para>When to use: It is the script on <c>Main.tscn</c>; the engine creates it.</para>
/// <para>Expected outcome: Logs readiness as the last step of startup.</para>
/// </remarks>
public sealed partial class Main : Node3D
{
    public override void _Ready()
    {
        // Keep this call last: the load check waits for this line.
        ToyLog.Info("HexToy ready");
    }
}
