using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>An operation the seat could launch.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>OperationCandidate</c>. A commander picks a candidate by its place in the briefing's Operation Options table.</para>
/// <para>When to use: Made by the candidate lists and read by the menu and the launch.</para>
/// <para>Expected outcome: A value that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record OperationCandidate
{
    /// <summary>How the force gets there</summary>
    /// <remarks>
    /// <para>Purpose: Names the kind of operation.</para>
    /// <para>When to use: Read when the menu is built and when a candidate is launched.</para>
    /// <para>Expected outcome: Land, sea or air.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OperationChoiceMethod Method { get; init; }

    /// <summary>The enemy city</summary>
    /// <remarks>
    /// <para>Purpose: The target of the operation.</para>
    /// <para>When to use: Read when the menu is built and when a candidate is launched.</para>
    /// <para>Expected outcome: A city hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Objective { get; init; }

    /// <summary>Where the force gathers</summary>
    /// <remarks>
    /// <para>Purpose: The hex the units walk or sail to first.</para>
    /// <para>When to use: Read when the menu is built and when a candidate is launched.</para>
    /// <para>Expected outcome: A hex of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Muster { get; init; }

    /// <summary>Where the force lands</summary>
    /// <remarks>
    /// <para>Purpose: The hex the force unloads on.</para>
    /// <para>When to use: Read when the menu is built and when a candidate is launched.</para>
    /// <para>Expected outcome: The city itself for a land operation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Landing { get; init; }

    /// <summary>The ground units</summary>
    /// <remarks>
    /// <para>Purpose: The force.</para>
    /// <para>When to use: Read when the menu is built and when a candidate is launched.</para>
    /// <para>Expected outcome: At least the operation minimum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<UnitId> Units { get; init; }

    /// <summary>The ships or aircraft</summary>
    /// <remarks>
    /// <para>Purpose: The carriers of the force.</para>
    /// <para>When to use: Read when the menu is built and when a candidate is launched.</para>
    /// <para>Expected outcome: Empty for a land operation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<UnitId> Carriers { get; init; }

    /// <summary>The turns until the force reaches the city</summary>
    /// <remarks>
    /// <para>Purpose: Ranks the candidates.</para>
    /// <para>When to use: Read when the menu is built and when a candidate is launched.</para>
    /// <para>Expected outcome: A turn count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int EtaTurns { get; init; }

    /// <summary>The urban hexes of the city</summary>
    /// <remarks>
    /// <para>Purpose: Scores the gain.</para>
    /// <para>When to use: Read when the menu is built and when a candidate is launched.</para>
    /// <para>Expected outcome: A count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int UrbanCells { get; init; }

    /// <summary>Whether the city is in an enemy home region</summary>
    /// <remarks>
    /// <para>Purpose: Scores the gain.</para>
    /// <para>When to use: Read when the menu is built and when a candidate is launched.</para>
    /// <para>Expected outcome: True or false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool InEnemyHome { get; init; }

    /// <summary>The fortified hexes the seat knows in the city</summary>
    /// <remarks>
    /// <para>Purpose: Scores the cost.</para>
    /// <para>When to use: Read when the menu is built and when a candidate is launched.</para>
    /// <para>Expected outcome: A count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int KnownFortifiedCount { get; init; }

    /// <summary>The enemy units within the clear radius of the city</summary>
    /// <remarks>
    /// <para>Purpose: Shows what stands in the way.</para>
    /// <para>When to use: Read when the menu is built and when a candidate is launched.</para>
    /// <para>Expected outcome: A count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Defenders { get; init; }

    /// <summary>The enemy ground units that could reach the city in time</summary>
    /// <remarks>
    /// <para>Purpose: Shows what stands in the way.</para>
    /// <para>When to use: Read when the menu is built and when a candidate is launched.</para>
    /// <para>Expected outcome: A count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Reinforcers { get; init; }

    /// <summary>Whether no defender stands near the city</summary>
    /// <remarks>
    /// <para>Purpose: Marks a candidate that the engine may launch.</para>
    /// <para>When to use: Read when the menu is built and when a candidate is launched.</para>
    /// <para>Expected outcome: True when Defenders is 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Clear { get; init; }
}
