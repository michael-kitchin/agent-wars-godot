using System.Collections.Immutable;

namespace AgentWars.Core.Operations;

/// <summary>The limits of operations.</summary>
/// <remarks>
/// <para>Purpose: Holds the numbers that the prompt text quotes.</para>
/// <para>When to use: Read by the prompt builders and, once ported, by the campaign and operation rules.</para>
/// <para>Expected outcome: Constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class OperationRules
{
    /// <summary>The fewest ground units that an operation needs</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MinGroundUnits = 2;

    /// <summary>The most rows that Operation Options lists</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MenuSize = 5;

    /// <summary>The turns a sea operation waits at its port for its force to gather</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MusterTimeoutTurns = 10;

    /// <summary>The share of its ground units that the ships must carry for a sea operation to sail after the timeout</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 0.75.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double SeaRaidTimeoutMinShare = 0.75;

    /// <summary>The most sea operations of each size</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the operation rules.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxSeaPerSize = 1;

    /// <summary>The most campaign lifts of each size</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the operation rules.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int CampaignLiftMaxPerSize = 1;

    /// <summary>The most air operations of each size</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the operation rules.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxAirPerSize = 1;

    /// <summary>The most air rows that Operation Options lists</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the operation rules.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MenuAirRows = 2;

    /// <summary>The most land rows that Operation Options lists</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the operation rules.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MenuLandRows = 2;

    /// <summary>The turns an air operation may stay in transit</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the operation rules.</para>
    /// <para>Expected outcome: 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int AirTransitTimeoutTurns = 6;

    /// <summary>The most ports tried for a sea force</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the operation rules.</para>
    /// <para>Expected outcome: 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MusterCandidateLimit = 6;

    /// <summary>The most land steps from a port to a unit that may muster there</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the operation rules.</para>
    /// <para>Expected outcome: 8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MusterMaxLandSteps = 8;

    /// <summary>The most cities tested for a sea operation</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the operation rules.</para>
    /// <para>Expected outcome: 8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int ObjectiveTestLimit = 8;

    /// <summary>The turns an operation may stay in transit</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the operation rules.</para>
    /// <para>Expected outcome: 20.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int TransitTimeoutTurns = 20;

    /// <summary>The turns a ship may sit still before the sailing is cancelled</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the operation rules.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int SailStallTurns = 3;

    /// <summary>The turns an operation may stay in its assault</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the operation rules.</para>
    /// <para>Expected outcome: 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int AssaultTimeoutTurns = 6;

    /// <summary>The letters of the option rows</summary>
    /// <remarks>
    /// <para>Purpose: Names the rows of Operation Options, as the reference does.</para>
    /// <para>When to use: Read when the menu is built and when a reply picks a row.</para>
    /// <para>Expected outcome: A to E, one for each of <see cref="MenuSize"/> rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> OptionLetters = ["A", "B", "C", "D", "E"];

    /// <summary>Decides whether the engine may launch a candidate by itself.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>engineMayLaunchOperation</c>. The engine launches when the objective is not held by a pact partner and the candidate is clear or has no more defenders than the posture allows.</para>
    /// <para>When to use: By the turn flow when it picks the candidate to launch.</para>
    /// <para>Expected outcome: True when the engine may launch.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="candidate">The candidate.</param>
    /// <param name="maxDefenders">The most defenders the seat's posture accepts.</param>
    /// <param name="holderIsPartner">Whether a pact partner of the seat holds the objective.</param>
    public static bool EngineMayLaunch(OperationCandidate candidate, int maxDefenders, bool holderIsPartner)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        return !holderIsPartner && (candidate.Clear || candidate.Defenders <= maxDefenders);
    }
}
