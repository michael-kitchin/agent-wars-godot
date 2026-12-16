namespace AgentWars.Presentation.Forces;

/// <summary>A unit's status on the Forces tab.</summary>
/// <remarks>
/// <para>Purpose: Pairs the kind that filters and sorts with the text that the row shows.</para>
/// <para>When to use: Returned by <see cref="UnitStatuses.Of"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">The kind.</param>
/// <param name="Text">The text, such as "Moving → B4".</param>
public sealed record UnitStatus(UnitStatusKind Kind, string Text);
