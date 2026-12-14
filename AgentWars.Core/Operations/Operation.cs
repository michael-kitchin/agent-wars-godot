using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>The objective, the force and the phase of one operation, kept between turns.</summary>
/// <remarks>
/// <para>Purpose: One seat may have several operations. Each survives a save and a load until it ends or the seat is removed.</para>
/// <para>When to use: By the turn advance, the briefing and the match file.</para>
/// <para>Expected outcome: Ground units and ships, with a landing hex only after they load. A transit or a return also keeps a sail watch, and a transit that picked another landing keeps the repick mark.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record Operation
{
    /// <summary>Stable ID of the operation.</summary>
    /// <remarks>
    /// <para>Purpose: Briefing bullets, logs and a later cancel name the operation by it.</para>
    /// <para>When to use: When an operation is stored, listed or cancelled.</para>
    /// <para>Expected outcome: A non-empty text, unique among the seat's operations and built from the seat and the launch turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Id { get; init; }

    /// <summary>How the force travels.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the advance function.</para>
    /// <para>When to use: When an operation is advanced.</para>
    /// <para>Expected outcome: <c>Sea</c> or <c>Air</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OperationMethod Method { get; init; }

    /// <summary>The enemy city that the force lands against.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing and the landing choice use it.</para>
    /// <para>When to use: When an operation is briefed or its landing is chosen.</para>
    /// <para>Expected outcome: A city that was a known enemy city when the operation was launched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Objective { get; init; }

    /// <summary>The port the force gathers at, or the port a return sails toward.</summary>
    /// <remarks>
    /// <para>Purpose: The march orders of the muster and return phases use it.</para>
    /// <para>When to use: When an operation is in the muster or the return phase.</para>
    /// <para>Expected outcome: A seaport hex while mustering. A return may replace it with the chosen home port.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Muster { get; init; }

    /// <summary>The hex where the ships unload.</summary>
    /// <remarks>
    /// <para>Purpose: The march orders of the transit phase use it.</para>
    /// <para>When to use: When an operation is in transit.</para>
    /// <para>Expected outcome: Null until the ships are loaded, then a landing hex beside the objective.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? Landing { get; init; }

    /// <summary>The ground units that are assigned to the operation.</summary>
    /// <remarks>
    /// <para>Purpose: The march, embark and unload actions and the campaign exclusion use them.</para>
    /// <para>When to use: When an operation moves, loads or unloads its force.</para>
    /// <para>Expected outcome: Infantry and armor that still belong to the seat. The list is empty when the force is gone, and its order carries no meaning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitId> Units { get; init; } = [];

    /// <summary>The ships or the air unit that carry the force.</summary>
    /// <remarks>
    /// <para>Purpose: The ship marches and the unload loop use them.</para>
    /// <para>When to use: When an operation moves or unloads.</para>
    /// <para>Expected outcome: Units that still belong to the seat. The list is empty after every ship has unloaded or left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitId> Carriers { get; init; } = [];

    /// <summary>The current stage of the operation.</summary>
    /// <remarks>
    /// <para>Purpose: The advance rules and the briefing bullet read it.</para>
    /// <para>When to use: When an operation is advanced or briefed.</para>
    /// <para>Expected outcome: The stage that the last tick left it in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OperationPhase Phase { get; init; }

    /// <summary>Who started the operation.</summary>
    /// <remarks>
    /// <para>Purpose: Logs and a later menu read it.</para>
    /// <para>When to use: When an operation is stored or listed.</para>
    /// <para>Expected outcome: <c>Engine</c> for a launch from the turn advance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required OperationSource Source { get; init; }

    /// <summary>The planning turn on which the operation was stored.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the ID and the logs.</para>
    /// <para>When to use: When an operation is launched or listed.</para>
    /// <para>Expected outcome: The turn number at launch.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int LaunchedTurn { get; init; }

    /// <summary>The planning turn on which the current phase began.</summary>
    /// <remarks>
    /// <para>Purpose: Muster, transit and assault timeouts count turns from it.</para>
    /// <para>When to use: When a timeout is checked.</para>
    /// <para>Expected outcome: The turn number when the phase last changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int PhaseTurn { get; init; }

    /// <summary>Why the operation was launched.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the slot, the landing hexes and the briefing words.</para>
    /// <para>When to use: When an operation is launched or briefed.</para>
    /// <para>Expected outcome: Null means a raid, which is what every operation stored without a purpose is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OperationPurpose? Purpose { get; init; }

    /// <summary>The fewest troops at the port with which a campaign lift may sail when its muster times out.</summary>
    /// <remarks>
    /// <para>Purpose: The muster timeout of a sea operation reads it.</para>
    /// <para>When to use: When a campaign lift times out.</para>
    /// <para>Expected outcome: A positive count, or null for the usual minimum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? MinGroundUnits { get; init; }

    /// <summary>Where the ships stood and since when, during a transit or a return.</summary>
    /// <remarks>
    /// <para>Purpose: The stall rule reads it each planning turn.</para>
    /// <para>When to use: When the phase is transit or return.</para>
    /// <para>Expected outcome: A record, or null. A change of phase drops it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SailWatch? SailWatch { get; init; }

    /// <summary>Whether a stalled transit has already picked another landing.</summary>
    /// <remarks>
    /// <para>Purpose: A second stall turns the ships back instead of picking again.</para>
    /// <para>When to use: When a transit stalls.</para>
    /// <para>Expected outcome: True only after one repick. A change of phase drops it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool LandingRepicked { get; init; }

    /// <summary>Reads the purpose of the operation with its default.</summary>
    /// <remarks>
    /// <para>Purpose: Every reader applies the same default for a row stored without a purpose.</para>
    /// <para>When to use: Wherever code branches on the purpose.</para>
    /// <para>Expected outcome: <c>Raid</c> when no purpose is stored, otherwise the stored purpose.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OperationPurpose PurposeOrRaid => Purpose ?? OperationPurpose.Raid;
}
