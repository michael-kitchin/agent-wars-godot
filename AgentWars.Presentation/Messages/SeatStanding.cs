using AgentWars.Presentation.Commanders;

namespace AgentWars.Presentation.Messages;

/// <summary>What the host says about one commander.</summary>
/// <remarks>
/// <para>Purpose: Electron resolves the reason for a silent tab from the seat's knockout turn and its commander status, and this is that input.</para>
/// <para>When to use: By <see cref="AbsenceText.Line"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Phase">The commander's state.</param>
/// <param name="OutTurn">The turn the seat was knocked out on, or null.</param>
/// <param name="TimedOutTurn">The turn the commander timed out on, or null.</param>
public sealed record SeatStanding(CommanderPhase Phase, int? OutTurn, int? TimedOutTurn)
{
    /// <summary>Whether the host reported that the consult failed.</summary>
    /// <remarks>
    /// <para>Purpose: The host has no such state yet, so it stays false until it has.</para>
    /// <para>When to use: Set by the caller that knows.</para>
    /// <para>Expected outcome: Defaults to false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ConsultFailed { get; init; }

    /// <summary>Whether the host reported that no model is set.</summary>
    /// <remarks>
    /// <para>Purpose: The built-in commander is not an error, so this is true only for a seat that was meant to have a model.</para>
    /// <para>When to use: Set by the caller that knows.</para>
    /// <para>Expected outcome: Defaults to false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool NoModel { get; init; }
}
