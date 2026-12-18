namespace AgentWars.Core.State;

/// <summary>What an AI seat's commander has used so far.</summary>
/// <remarks>
/// <para>Purpose: Carries the cost, the number of consultations and the thinking time over a save and a load.</para>
/// <para>When to use: In <see cref="MatchSeat.Tally"/>, copied in from the running session just before a write.</para>
/// <para>Expected outcome: An immutable value. The file keeps the think time in whole milliseconds, rounded down.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="CostUsd">The money spent, in US dollars.</param>
/// <param name="Consultations">The number of consultations.</param>
/// <param name="ThinkTime">The time the models took.</param>
public sealed record CommanderTally(double CostUsd, int Consultations, TimeSpan ThinkTime)
{
    /// <summary>Gets the tally of a commander that has done nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The value of a new seat.</para>
    /// <para>When to use: As the default of <see cref="MatchSeat.Tally"/>.</para>
    /// <para>Expected outcome: Zero in every part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static CommanderTally Empty { get; } = new(0, 0, TimeSpan.Zero);
}
