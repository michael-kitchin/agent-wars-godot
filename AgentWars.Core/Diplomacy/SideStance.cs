using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>How one side regards another.</summary>
/// <remarks>
/// <para>Purpose: Ports a row of <c>side_stances</c>: the stance, its reason and the two scores that a commander recorded.</para>
/// <para>When to use: In <see cref="MatchDiplomacy.Stances"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The side that holds the stance.</param>
/// <param name="Toward">The side that it is held toward.</param>
/// <param name="Stance">The stance.</param>
/// <param name="Reason">The cleaned reason.</param>
/// <param name="TurnNumber">The turn in which it was last updated.</param>
public sealed record SideStance(SeatId Seat, SeatId Toward, Stance Stance, string Reason, int TurnNumber)
{
    /// <summary>How much the side trusts the other.</summary>
    /// <remarks>
    /// <para>Purpose: Records the commander's own reading of the other side.</para>
    /// <para>When to use: Read by prompts for the commander itself.</para>
    /// <para>Expected outcome: A whole number from 0 to <see cref="RelationshipScores.Max"/>, or null when none was given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Trust { get; init; }

    /// <summary>How much of a threat the side finds the other.</summary>
    /// <remarks>
    /// <para>Purpose: Records the commander's own reading of the other side.</para>
    /// <para>When to use: Read by prompts for the commander itself.</para>
    /// <para>Expected outcome: A whole number from 0 to <see cref="RelationshipScores.Max"/>, or null when none was given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Threat { get; init; }
}
