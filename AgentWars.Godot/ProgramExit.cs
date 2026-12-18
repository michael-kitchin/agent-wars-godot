using AgentWars.Core.Logging;
using AgentWars.Godot.Play;
using AgentWars.Host.Runner;
using Godot;

namespace AgentWars.Godot;

/// <summary>Ends the program once the match file is complete.</summary>
/// <remarks>
/// <para>Purpose: The last turns of a match are written on a worker, and a program that ends at once loses them. This node closes the screen, which closes its match, and quits when that is done. The main thread never blocks, so the window keeps answering.</para>
/// <para>When to use: One below <see cref="Main"/>. The window's close button reaches it by itself, and every other quit calls <see cref="Quit"/> in place of the engine's own.</para>
/// <para>Expected outcome: The program ends at once without a match, and otherwise within <see cref="PendingClosings.Limit"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class ProgramExit : CanvasLayer
{
    /// <summary>The group that <see cref="Quit"/> finds this node in.</summary>
    private static readonly StringName Group = "program_exit";

    /// <summary>The screen that is closed first.</summary>
    private readonly Node _screen;

    /// <summary>When the quit was asked for, in engine milliseconds, or null.</summary>
    private ulong? _since;

    /// <summary>The exit code to end with.</summary>
    private int _code;

    /// <summary>Creates the node.</summary>
    /// <param name="screen">The screen to close before the program ends.</param>
    public ProgramExit(Node screen)
    {
        _screen = screen;
        Name = nameof(ProgramExit);
        Layer = 100;
    }

    /// <summary>Asks the program to end.</summary>
    /// <remarks>
    /// <para>Purpose: The one way to quit, so that no path can skip the wait.</para>
    /// <para>When to use: In place of <see cref="SceneTree.Quit"/>, on the main thread.</para>
    /// <para>Expected outcome: The screen closes, and the program ends when the match file is complete. A second call does nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">A node in the tree.</param>
    /// <param name="code">The exit code.</param>
    public static void Quit(Node from, int code = 0)
    {
        SceneTree tree = from.GetTree();
        if (tree.GetFirstNodeInGroup(Group) is ProgramExit exit)
        {
            exit.Begin(code);
        }
        else
        {
            tree.Quit(code);
        }
    }

    /// <summary>Takes over the window's close button.</summary>
    public override void _Ready()
    {
        AddToGroup(Group);
        GetTree().AutoAcceptQuit = false;
        SetProcess(false);
    }

    /// <summary>Quits when the window's close button is pressed.</summary>
    /// <param name="what">The engine's notification.</param>
    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            Begin(0);
        }
    }

    /// <summary>Ends the program when the screen is gone and its match is closed.</summary>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        // The screen is freed at the end of a frame, and only then is its match counted.
        if (_since is not { } since || IsInstanceValid(_screen))
        {
            return;
        }

        PendingClosings closings = MatchSession.Closings;
        var waited = TimeSpan.FromMilliseconds(Time.GetTicksMsec() - since);
        if (!closings.MayQuit(waited))
        {
            return;
        }

        SetProcess(false);
        if (closings.Count > 0)
        {
            GameLog.Error(new TimeoutException("The match file was not finished in time"), "The program ends with {0} matches still closing, so their last turns may be missing", closings.Count);
        }
        else
        {
            GameLog.Info("The program ends after {0:0} ms, with every match closed", waited.TotalMilliseconds);
        }

        GetTree().Quit(_code);
    }

    /// <summary>Closes the screen and starts the wait.</summary>
    /// <param name="code">The exit code.</param>
    private void Begin(int code)
    {
        if (_since is not null)
        {
            return;
        }

        _since = Time.GetTicksMsec();
        _code = code;
        _screen.QueueFree();
        AddChild(Message());
        SetProcess(true);
    }

    /// <summary>Builds the sentence that shows while the file is written.</summary>
    private static CenterContainer Message()
    {
        var center = new CenterContainer();
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        center.AddChild(new Label { Text = "Saving the match…" });
        return center;
    }
}
