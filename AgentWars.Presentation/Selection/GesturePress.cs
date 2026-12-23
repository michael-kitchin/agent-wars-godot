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
    /// <para>Purpose: Supplies when the gesture's selection snapshot was taken, or 0 when there is none.</para>
    /// <para>When to use: Set it when a <see cref="GesturePress"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required long SnapshotAtMs { get; init; }

    /// <summary>The screen x of the press that took the snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the screen x of the press that took the snapshot.</para>
    /// <para>When to use: Set it when a <see cref="GesturePress"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double SnapshotX { get; init; }

    /// <summary>The screen y of the press that took the snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the screen y of the press that took the snapshot.</para>
    /// <para>When to use: Set it when a <see cref="GesturePress"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double SnapshotY { get; init; }

    /// <summary>How many units the snapshot holds.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies how many units the snapshot holds.</para>
    /// <para>When to use: Set it when a <see cref="GesturePress"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int SnapshotUnitCount { get; init; }

    /// <summary>Whether the live selection differs from the snapshot.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the live selection differs from the snapshot.</para>
    /// <para>When to use: Set it when a <see cref="GesturePress"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool LiveSelectionDiffers { get; init; }

    /// <summary>Whether Shift is held.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether Shift is held.</para>
    /// <para>When to use: Set it when a <see cref="GesturePress"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Shift { get; init; }

    /// <summary>The screen x of this press.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the screen x of this press.</para>
    /// <para>When to use: Set it when a <see cref="GesturePress"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double X { get; init; }

    /// <summary>The screen y of this press.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the screen y of this press.</para>
    /// <para>When to use: Set it when a <see cref="GesturePress"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Y { get; init; }

    /// <summary>The time of this press.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the time of this press.</para>
    /// <para>When to use: Set it when a <see cref="GesturePress"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required long NowMs { get; init; }
}
