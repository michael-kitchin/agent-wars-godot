namespace AgentWars.Presentation.Selection;

/// <summary>A press on the map, with where and when it happened.</summary>
/// <remarks>
/// <para>Purpose: The input of <see cref="MapGesture.Press"/>, ported from <c>MapGesturePressInput</c>.</para>
/// <para>When to use: Built by the map input for each left press.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SnapshotAtMs">When the gesture's selection snapshot was taken, or 0 when there is none.</param>
/// <param name="SnapshotX">The screen x of the press that took the snapshot.</param>
/// <param name="SnapshotY">The screen y of the press that took the snapshot.</param>
/// <param name="SnapshotUnitCount">How many units the snapshot holds.</param>
/// <param name="LiveSelectionDiffers">Whether the live selection differs from the snapshot.</param>
/// <param name="Shift">Whether Shift is held.</param>
/// <param name="X">The screen x of this press.</param>
/// <param name="Y">The screen y of this press.</param>
/// <param name="NowMs">The time of this press.</param>
public readonly record struct GesturePress(
    long SnapshotAtMs,
    double SnapshotX,
    double SnapshotY,
    int SnapshotUnitCount,
    bool LiveSelectionDiffers,
    bool Shift,
    double X,
    double Y,
    long NowMs);
