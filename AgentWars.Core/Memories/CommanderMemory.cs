using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Memories;

/// <summary>Everything that one seat's commander remembers between turns.</summary>
/// <remarks>
/// <para>Purpose: Keeps the notes, the campaign, the posture, the operations and the marks of a model-led seat in one immutable value, so a save file and a loaded match carry it all.</para>
/// <para>When to use: As a property of the seat. A seat that no model leads has the empty memory.</para>
/// <para>Expected outcome: Values that no other seat and no client ever sees.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record CommanderMemory
{
    /// <summary>The notes of the commander.</summary>
    /// <remarks>
    /// <para>Purpose: Carries facts between turns.</para>
    /// <para>When to use: When the memory tools or the briefing read the notes.</para>
    /// <para>Expected outcome: Notes in the order they were stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<MemoryEntry> Entries { get; init; } = [];

    /// <summary>The events the commander subscribed to.</summary>
    /// <remarks>
    /// <para>Purpose: Event-driven consultation reads them.</para>
    /// <para>When to use: When events are evaluated.</para>
    /// <para>Expected outcome: Subscriptions in the order they were made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<CallbackSubscription> Callbacks { get; init; } = [];

    /// <summary>The notes of past strategic turns.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing shows recent turns and their losses.</para>
    /// <para>When to use: When the briefing is built.</para>
    /// <para>Expected outcome: One note for each turn that was captured, in turn order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TurnNote> TurnNotes { get; init; } = [];

    /// <summary>The loss notes of the tactical battles of this match.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's strategic loss rows with a battle id, one for each battle and turn, kept apart from the turn's own row.</para>
    /// <para>When to use: When a battle destroys a parent, and when the notes of a seat are shown.</para>
    /// <para>Expected outcome: Empty until a battle destroys a parent. It is held in memory only, so it is gone after a match file is loaded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<BattleLossEntry> BattleLosses { get; init; } = [];

    /// <summary>The strategy and broadcast the commander wrote in each beat of the tactical battles of this match.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's tactical strategy notes and tactical broadcasts, kept apart from the strategic turn notes.</para>
    /// <para>When to use: After a battle consultation succeeds, and when the Recent Beat Notes of a later beat are built.</para>
    /// <para>Expected outcome: Empty until a battle consultation succeeds. It is held in memory only, so it is gone after a match file is loaded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<BattleBeatEntry> BattleBeats { get; init; } = [];

    /// <summary>The units lost since the last consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Event rules and the briefing read them.</para>
    /// <para>When to use: After each turn and when the commander is consulted.</para>
    /// <para>Expected outcome: Loss events in turn order. A consultation clears them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<LossEvent> LossEvents { get; init; } = [];

    /// <summary>The units that fought since the last consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing names them.</para>
    /// <para>When to use: After each turn and when the commander is consulted.</para>
    /// <para>Expected outcome: A set of unit IDs. A consultation clears it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedSet<UnitId> CombatSinceConsultation { get; init; } = [];

    /// <summary>The enemy units that the seat saw for the first time since the last consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing lists them under fog of war.</para>
    /// <para>When to use: After each turn and when the commander is consulted.</para>
    /// <para>Expected outcome: Unit IDs in the order they were seen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitId> NewContacts { get; init; } = [];

    /// <summary>The public statements that the commander made.</summary>
    /// <remarks>
    /// <para>Purpose: Other commanders read them.</para>
    /// <para>When to use: When a reply carries a broadcast and when the briefing is built.</para>
    /// <para>Expected outcome: Statements in the order they were made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<Broadcast> Broadcasts { get; init; } = [];

    /// <summary>The sides whose units this commander's units do not fire at automatically.</summary>
    /// <remarks>
    /// <para>Purpose: Automatic fire skips a listed side.</para>
    /// <para>When to use: When automatic attacks are chosen.</para>
    /// <para>Expected outcome: Each spared side with the turn it was first listed, in the order they were listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SparedSide> SparedSides { get; init; } = [];

    /// <summary>The automatic attacks of the stored plan.</summary>
    /// <remarks>
    /// <para>Purpose: A later consultation tells such attacks from the commander's own.</para>
    /// <para>When to use: After a reply is applied and when the briefing is built.</para>
    /// <para>Expected outcome: Attacks in the order they were picked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PlannedAttack> PlannedAttacks { get; init; } = [];

    /// <summary>The last turn on which the commander was consulted.</summary>
    /// <remarks>
    /// <para>Purpose: The consultation rules count turns from it.</para>
    /// <para>When to use: When deciding whether to consult.</para>
    /// <para>Expected outcome: A turn number, or 0 when it has not been consulted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int LastConsultationTurn { get; init; }

    /// <summary>Whether the commander ran out of tool calls on its last consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The next briefing says so once.</para>
    /// <para>When to use: When the next consultation starts.</para>
    /// <para>Expected outcome: True until the mark is read and cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ToolLimitExceeded { get; init; }

    /// <summary>The attack mix of the last turn.</summary>
    /// <remarks>
    /// <para>Purpose: The attack-mix callback compares it with the current mix.</para>
    /// <para>When to use: When callbacks are evaluated.</para>
    /// <para>Expected outcome: The mix, or null before the first turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AttackMix? LastAttackMix { get; init; }

    /// <summary>The ground campaign of the commander.</summary>
    /// <remarks>
    /// <para>Purpose: Scoring, the briefing and the engine's lifts read it.</para>
    /// <para>When to use: When a campaign is planned or briefed.</para>
    /// <para>Expected outcome: The campaign, or null when none is stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Campaign? Campaign { get; init; }

    /// <summary>The posture that the commander declared.</summary>
    /// <remarks>
    /// <para>Purpose: Production, operations and the campaign read its settings.</para>
    /// <para>When to use: When a decision needs the settings.</para>
    /// <para>Expected outcome: The posture with its turn, or null for the default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StoredPosture? Posture { get; init; }

    /// <summary>The operations that the commander has under way.</summary>
    /// <remarks>
    /// <para>Purpose: The advance of operations and the briefing read them.</para>
    /// <para>When to use: Every turn.</para>
    /// <para>Expected outcome: Operations sorted by ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<Operation> Operations { get; init; } = [];

    /// <summary>The offer clock of the commander's operations.</summary>
    /// <remarks>
    /// <para>Purpose: The engine waits before it launches an operation.</para>
    /// <para>When to use: When operations are offered or launched.</para>
    /// <para>Expected outcome: An offer with turns, or the empty offer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OperationOffer OperationOffer { get; init; } = OperationOffer.Empty;

    /// <summary>The turn on which an operation event last asked for a consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Event-driven consultation reads it.</para>
    /// <para>When to use: When deciding whether to consult.</para>
    /// <para>Expected outcome: A turn number, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? OperationEventTurn { get; init; }

    /// <summary>The reason the commander's last operation order was refused.</summary>
    /// <remarks>
    /// <para>Purpose: The next briefing shows it once.</para>
    /// <para>When to use: When the next briefing is built.</para>
    /// <para>Expected outcome: A note, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OperationNote? OperationNote { get; init; }

    /// <summary>The memory of a seat that no model leads.</summary>
    /// <remarks>
    /// <para>Purpose: Every seat has a memory, and a scripted or human seat has none of the above.</para>
    /// <para>When to use: As the default of a seat.</para>
    /// <para>Expected outcome: A memory with every list empty and every mark unset.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static CommanderMemory Empty { get; } = new();

    /// <summary>Reads whether the seat spares a side.</summary>
    /// <remarks>
    /// <para>Purpose: Automatic fire asks it before it picks a target.</para>
    /// <para>When to use: When automatic attacks are chosen.</para>
    /// <para>Expected outcome: True when the side is on the list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="side">The side to look up.</param>
    public bool Spares(SeatId side) => !SparedSides.IsDefaultOrEmpty && SparedSides.Any(spared => spared.Side == side);
}
