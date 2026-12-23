using System.Diagnostics;
using AgentWars.Core.Logging;
using AgentWars.Presentation.Map;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Runs a repaint on the main thread whenever the map palette changes.</summary>
/// <remarks>
/// <para>Purpose: <see cref="MapPaletteChoice.Changed"/> can be raised on a loader's worker, and nodes may only be touched on the main thread. This defers the repaint, and stops listening when it is disposed.</para>
/// <para>When to use: A map view, a battle view or a preview makes one when it is built, and disposes it when it leaves the tree.</para>
/// <para>Expected outcome: The repaint runs once for each change, in idle time. After <see cref="Dispose"/> it never runs again. The time it took is logged, so a slow repaint shows in the log.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class PaletteWatch : IDisposable
{
    /// <summary>The work to do on the main thread.</summary>
    private readonly Action _repaint;

    /// <summary>What the view is called in the log.</summary>
    private readonly string _name;

    /// <summary>Whether this watch has been disposed, which may happen on another thread than the change.</summary>
    private volatile bool _disposed;

    /// <summary>Starts listening.</summary>
    /// <remarks>
    /// <para>Purpose: Subscribes to the process's palette holder.</para>
    /// <para>When to use: When the view is built.</para>
    /// <para>Expected outcome: A watch that repaints on each change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The view's name for the log.</param>
    /// <param name="repaint">The repaint, which runs on the main thread.</param>
    public PaletteWatch(string name, Action repaint)
    {
        _name = name;
        _repaint = repaint;
        MapPaletteChoice.Process.Changed += OnChanged;
    }

    /// <summary>Stops listening.</summary>
    /// <remarks>
    /// <para>Purpose: A freed view must not be repainted.</para>
    /// <para>When to use: When the view leaves the tree.</para>
    /// <para>Expected outcome: No repaint after this call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        _disposed = true;
        MapPaletteChoice.Process.Changed -= OnChanged;
    }

    /// <summary>Defers the repaint to the main thread.</summary>
    /// <remarks>
    /// <para>Purpose: The handler of the event.</para>
    /// <para>When to use: By the event.</para>
    /// <para>Expected outcome: One deferred repaint.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="palette">The new palette, unused because the repaint reads the one in force.</param>
    private void OnChanged(MapPalette palette) => Callable.From(Run).CallDeferred();

    /// <summary>Does the repaint, and logs how long it took.</summary>
    private void Run()
    {
        if (_disposed)
        {
            return;
        }

        var clock = Stopwatch.StartNew();
        _repaint();
        GameLog.Info("Palette change repainted {0} in {1} ms", _name, clock.ElapsedMilliseconds);
    }
}
