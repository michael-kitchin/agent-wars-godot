using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Memories;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Support;

/// <summary>Commander memories with every member filled, for the stored samples.</summary>
/// <remarks>
/// <para>Purpose: The coverage test fails until every stored member takes two values across the samples, and these three memories give each member its values, one with every optional part, one with different values and one with none.</para>
/// <para>When to use: By <see cref="StoredStates.Busy"/> and by the tests that need a filled memory.</para>
/// <para>Expected outcome: Memories that no real match would hold, with every list holding two entries.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StoredMemories
{
    /// <summary>A memory with every part set.</summary>
    /// <remarks>
    /// <para>Purpose: Reaches every member with its first value.</para>
    /// <para>When to use: For the first commander seat of a sample.</para>
    /// <para>Expected outcome: A memory that stores and reads back unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">At least six units.</param>
    /// <param name="land">At least eight hexes.</param>
    public static CommanderMemory Rich(MatchUnit[] units, HexCell[] land) => new()
    {
        Entries =
        [
            new MemoryEntry("plan", "Hold the coast.", MemoryTier.Persistent, 2) { ExpiresTurn = 9, RecurringInterval = 3, NextTriggerTurn = 6, LastTriggeredTurn = 3, Tags = ["coast", "defence"] },
            new MemoryEntry("watch", "Seen: two ships.", MemoryTier.Stored, 4) { Tags = [] },
        ],
        Callbacks = [new CallbackSubscription("unit_destroyed", "{\"side\":\"own\"}", 2), new CallbackSubscription("turns", "{\"n\":2}", 5)],
        TurnNotes =
        [
            new TurnNote(1, "Take the port.") { MessageText = "We ask for peace.", OwnLossJson = "{\"ranged\":[]}", EnemyLossJson = "{\"melee\":[]}" },
            new TurnNote(2, null),
        ],
        LossEvents =
        [
            new LossEvent(3, units[0].Id, Owner.Of(new SeatId(4)), LossEventCause.DirectFire, [units[1].Id, units[2].Id]),
            new LossEvent(4, units[3].Id, Owner.Neutral, LossEventCause.ReturnFire, []),
            new LossEvent(4, units[4].Id, Owner.Of(new SeatId(1)), LossEventCause.MeleeOrOther, [units[5].Id]),
        ],
        CombatSinceConsultation = [units[0].Id, units[2].Id],
        NewContacts = [units[5].Id, units[1].Id],
        Broadcasts = [new Broadcast(2, "Day 2. Our lines hold."), new Broadcast(3, "Day 3. We advance.")],
        SparedSides = [new SparedSide(new SeatId(1), 3), new SparedSide(new SeatId(2), 5)],
        PlannedAttacks = [new PlannedAttack(units[0].Id, land[0]), new PlannedAttack(units[1].Id, land[1])],
        LastConsultationTurn = 6,
        ToolLimitExceeded = true,
        LastAttackMix = new AttackMix(5, ["seat1", "seat2"], ["seat3"]),
        Campaign = new Campaign
        {
            Target = land[2],
            Staging = land[3],
            Phase = CampaignPhase.Assemble,
            Source = CampaignSource.Commander,
            ChosenTurn = 4,
            Approach = CampaignApproach.Land,
            LiftLaunchedTurn = 5,
            LiftCancelledTurn = 6,
            Skipped = new CampaignSkip(land[4], 3),
            NearestUnitReach = true,
        },
        Posture = new StoredPosture(Posture.Maritime, 3),
        Operations =
        [
            new Operation
            {
                Id = "seat4-op3",
                Method = OperationMethod.Sea,
                Objective = land[5],
                Muster = land[6],
                Landing = land[7],
                Units = [units[0].Id, units[1].Id],
                Carriers = [units[2].Id],
                Phase = OperationPhase.Transit,
                Source = OperationSource.Engine,
                LaunchedTurn = 3,
                PhaseTurn = 4,
                Purpose = OperationPurpose.Campaign,
                MinGroundUnits = 4,
                SailWatch = new SailWatch("a1-n1@" + land[6], 4),
                LandingRepicked = true,
            },
            new Operation
            {
                Id = "seat4-op5",
                Method = OperationMethod.Air,
                Objective = land[0],
                Muster = land[1],
                Units = [units[3].Id],
                Carriers = [units[4].Id],
                Phase = OperationPhase.Muster,
                Source = OperationSource.Commander,
                LaunchedTurn = 5,
                PhaseTurn = 5,
            },
        ],
        OperationOffer = new OperationOffer(4, 6),
        OperationEventTurn = 5,
        OperationNote = new OperationNote(5, "operations are full."),
    };

    /// <summary>A memory with different values in every part.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every member its second value.</para>
    /// <para>When to use: For the second commander seat of a sample.</para>
    /// <para>Expected outcome: A memory that stores and reads back unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">At least six units.</param>
    /// <param name="land">At least eight hexes.</param>
    public static CommanderMemory Variant(MatchUnit[] units, HexCell[] land) => new()
    {
        Entries = [new MemoryEntry("goal", "Take the capital.", MemoryTier.Stored, 7) { ExpiresTurn = 12, RecurringInterval = 2, NextTriggerTurn = 8, LastTriggeredTurn = 6, Tags = ["capital"] }],
        Callbacks = [new CallbackSubscription("unit_arrived", "{\"unitId\":\"a2-a5\"}", 7)],
        TurnNotes = [new TurnNote(5, "Hold.") { MessageText = "No terms.", OwnLossJson = "{\"melee\":[]}", EnemyLossJson = "{\"ranged\":[]}" }],
        LossEvents = [new LossEvent(6, units[2].Id, Owner.Of(new SeatId(6)), LossEventCause.MeleeOrOther, [units[0].Id])],
        CombatSinceConsultation = [units[4].Id],
        NewContacts = [units[3].Id],
        Broadcasts = [new Broadcast(6, "Day 6. We hold.")],
        SparedSides = [new SparedSide(new SeatId(3), 7)],
        PlannedAttacks = [new PlannedAttack(units[2].Id, land[5])],
        LastConsultationTurn = 8,
        LastAttackMix = new AttackMix(7, ["seat4"], ["seat5", "seat6"]),
        Campaign = new Campaign
        {
            Target = land[6],
            Staging = land[7],
            Phase = CampaignPhase.Assault,
            Source = CampaignSource.Engine,
            ChosenTurn = 6,
            Approach = CampaignApproach.Sea,
            LiftLaunchedTurn = 7,
            LiftCancelledTurn = 8,
            Skipped = new CampaignSkip(land[0], 5),
        },
        Posture = new StoredPosture(Posture.Blitz, 6),
        Operations =
        [
            new Operation
            {
                Id = "seat6-op6",
                Method = OperationMethod.Sea,
                Objective = land[1],
                Muster = land[2],
                Landing = land[3],
                Units = [units[5].Id],
                Carriers = [units[0].Id, units[1].Id],
                Phase = OperationPhase.Return,
                Source = OperationSource.Commander,
                LaunchedTurn = 6,
                PhaseTurn = 8,
                Purpose = OperationPurpose.Raid,
                MinGroundUnits = 2,
                SailWatch = new SailWatch("a3-n2@" + land[3], 7),
            },
        ],
        OperationOffer = new OperationOffer(7, null),
        OperationEventTurn = 8,
        OperationNote = new OperationNote(8, "operations name no city."),
    };

    /// <summary>A memory with only the required parts of a campaign and an operation.</summary>
    /// <remarks>
    /// <para>Purpose: Reaches the optional members with no value, so the writer and the reader are tried without them.</para>
    /// <para>When to use: For a third commander seat of a sample.</para>
    /// <para>Expected outcome: A memory that stores and reads back unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="land">At least four hexes.</param>
    public static CommanderMemory Minimal(HexCell[] land) => new()
    {
        Campaign = new Campaign { Target = land[0], Phase = CampaignPhase.Assemble, Source = CampaignSource.Engine, ChosenTurn = 2 },
        Posture = new StoredPosture(Posture.Strangle, 1),
        Operations = [new Operation { Id = "seat5-op2", Method = OperationMethod.Air, Objective = land[1], Muster = land[2], Phase = OperationPhase.Assault, Source = OperationSource.Engine, LaunchedTurn = 2, PhaseTurn = 2 }],
        TurnNotes = [new TurnNote(1, "Start.")],
        Entries = [new MemoryEntry("start", "Open.", MemoryTier.Stored, 1)],
    };
}
