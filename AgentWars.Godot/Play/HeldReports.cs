using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;

namespace AgentWars.Godot.Play;

/// <summary>The reports of turns that wait for a battle to close.</summary>
/// <remarks>
/// <para>Purpose: The reference holds the whole update of a turn during a battle, so the Reports entry and the toast of a turn that opened a battle wait until it closes. This keeps the arguments of each <see cref="MatchReports.OnView"/> call and makes the calls later, in order. <see cref="MatchReports"/> itself does not change.</para>
/// <para>When to use: The battle host holds a turn's report when it opens a battle, and releases them when the last battle has closed.</para>
/// <para>Expected outcome: The calls come in the order that they were held, once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HeldReports
{
    /// <summary>The calls that wait.</summary>
    private readonly Queue<(GameMap Map, MatchView View, SeatId? Viewer, TurnPlayback? Playback, ImmutableArray<TurnReport> Reports)> _held = new();

    /// <summary>Tells whether a call waits.</summary>
    /// <remarks>
    /// <para>Purpose: The host asks whether a toast is still due.</para>
    /// <para>When to use: At any time.</para>
    /// <para>Expected outcome: True while a call is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Any => _held.Count > 0;

    /// <summary>Keeps the arguments of a call.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the call later.</para>
    /// <para>When to use: In place of <see cref="MatchReports.OnView"/> while a battle is open or about to open.</para>
    /// <para>Expected outcome: The call is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="viewer">The seat that sees it.</param>
    /// <param name="playback">The turn's playback, or null.</param>
    /// <param name="reports">The turn's reports.</param>
    public void Hold(GameMap map, MatchView view, SeatId? viewer, TurnPlayback? playback, ImmutableArray<TurnReport> reports) =>
        _held.Enqueue((map, view, viewer, playback, reports));

    /// <summary>Makes the held calls, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Files the reports and shows the toasts when the battle has closed.</para>
    /// <para>When to use: When the last battle has closed.</para>
    /// <para>Expected outcome: Every held call is made once and none is left.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the reports are null.</para>
    /// </remarks>
    /// <param name="reports">The match's reports.</param>
    public void Release(MatchReports reports)
    {
        ArgumentNullException.ThrowIfNull(reports);
        while (_held.TryDequeue(out var call))
        {
            reports.OnView(call.Map, call.View, call.Viewer, call.Playback, call.Reports);
        }
    }
}
