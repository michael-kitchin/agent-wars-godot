namespace AgentWars.Presentation.Selection;

/// <summary>What a press does to the gesture's snapshot of the selection.</summary>
/// <remarks>
/// <para>Purpose: A double-click uses the selection from the start of the gesture, not what the second press hovered.</para>
/// <para>When to use: The result of <see cref="MapGesture.Press"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="RefreshSnapshot">Whether to take a new snapshot of the selection.</param>
/// <param name="RestoreSnapshotSelection">Whether to put the snapshot's units back as the selection.</param>
/// <param name="SuppressIconRetarget">Whether the second press must not retarget the selection to the coin under it.</param>
public readonly record struct GestureDecision(bool RefreshSnapshot, bool RestoreSnapshotSelection, bool SuppressIconRetarget);
