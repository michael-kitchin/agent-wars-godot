namespace AgentWars.Presentation.Selection;

/// <summary>A press on the map, with where and when it happened.</summary>
/// <remarks>
/// <para>Purpose: The input of <see cref="MapGesture.Press"/>, ported from <c>MapGesturePressInput</c>.</para>
/// <para>When to use: Built by the map input for each left press.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public readonly record struct GesturePress
{
    /// <summary>When the gesture's selection snapshot was taken, or 0 when there is none.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether this press falls inside the double-click window of the press that took the snapshot.</para>
    /// <para>When to use: <c>MapInput</c> sets it on each left press from the time of its snapshot; <see cref="MapGesture.Press"/> compares it with <see cref="NowMs"/> and <see cref="MapGesture.FreezeMs"/>.</para>
    /// <para>Expected outcome: Milliseconds on the client's clock; 0 means there is no snapshot, so the press starts a new gesture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required long SnapshotAtMs { get; init; }

    /// <summary>The horizontal screen position of the press that took the snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether this press is close enough to the first one to continue its gesture.</para>
    /// <para>When to use: <c>MapInput</c> sets it on each left press from its snapshot; <see cref="MapGesture.Press"/> compares it with <see cref="X"/>.</para>
    /// <para>Expected outcome: Pixels on the screen; a press more than <see cref="MapGesture.AnchorTolerancePx"/> away starts a new gesture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double SnapshotX { get; init; }

    /// <summary>The vertical screen position of the press that took the snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether this press is close enough to the first one to continue its gesture.</para>
    /// <para>When to use: <c>MapInput</c> sets it on each left press from its snapshot; <see cref="MapGesture.Press"/> compares it with <see cref="Y"/>.</para>
    /// <para>Expected outcome: Pixels on the screen; a press more than <see cref="MapGesture.AnchorTolerancePx"/> away starts a new gesture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double SnapshotY { get; init; }

    /// <summary>The number of units in the selection snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a press from continuing a gesture whose snapshot holds nothing to restore.</para>
    /// <para>When to use: <c>MapInput</c> sets it on each left press from its snapshot's units; <see cref="MapGesture.Press"/> reads it.</para>
    /// <para>Expected outcome: A count; 0 makes the press start a new gesture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int SnapshotUnitCount { get; init; }

    /// <summary>Whether the live selection differs from the snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether a press that continues the gesture puts the snapshot's selection back.</para>
    /// <para>When to use: <c>MapInput</c> sets it on each left press by comparing the snapshot with the current selection; <see cref="MapGesture.Press"/> passes it on as the decision to restore.</para>
    /// <para>Expected outcome: True restores the snapshot's selection when the press continues the gesture; false keeps the selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool LiveSelectionDiffers { get; init; }

    /// <summary>Whether Shift is held during this press.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a Shift press from continuing a gesture, so that it toggles units instead.</para>
    /// <para>When to use: <c>MapInput</c> sets it on each left press from the press; <see cref="MapGesture.Press"/> reads it.</para>
    /// <para>Expected outcome: True always starts a new gesture; false lets the press continue one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Shift { get; init; }

    /// <summary>The horizontal screen position of this press.</summary>
    /// <remarks>
    /// <para>Purpose: Is compared with the snapshot's press to tell whether the gesture continues.</para>
    /// <para>When to use: <c>MapInput</c> sets it on each left press from the press position; <see cref="MapGesture.Press"/> reads it.</para>
    /// <para>Expected outcome: Pixels on the screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double X { get; init; }

    /// <summary>The vertical screen position of this press.</summary>
    /// <remarks>
    /// <para>Purpose: Is compared with the snapshot's press to tell whether the gesture continues.</para>
    /// <para>When to use: <c>MapInput</c> sets it on each left press from the press position; <see cref="MapGesture.Press"/> reads it.</para>
    /// <para>Expected outcome: Pixels on the screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Y { get; init; }

    /// <summary>The time of this press.</summary>
    /// <remarks>
    /// <para>Purpose: Is compared with the snapshot's time to tell whether the press falls in the double-click window.</para>
    /// <para>When to use: <c>MapInput</c> sets it on each left press from the press time; <see cref="MapGesture.Press"/> reads it.</para>
    /// <para>Expected outcome: Milliseconds on the same clock as <see cref="SnapshotAtMs"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required long NowMs { get; init; }
}
