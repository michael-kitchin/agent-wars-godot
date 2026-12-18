using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Consultations;

/// <summary>The part of a match state that a commander's consultation may have changed.</summary>
/// <remarks>
/// <para>Purpose: A consultation works on a copy of the match while humans keep editing the live one. This holds what is the seat's own in the copy, so the host can put it into the live state and change nothing that another seat owns: the seat's memory, credits, hire orders, the number of its next hire, paused queues, standing orders, the production of the hexes it controls, the cargo of its units, and the mercenaries it dismissed.</para>
/// <para>When to use: Take it with <see cref="Of"/> or <see cref="Take"/> after a consultation, and put it back with <see cref="PutInto"/> on the live state.</para>
/// <para>Expected outcome: Taking it out of a state and putting it back into the same state changes nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record SeatPlanning
{
    /// <summary>The seat the plan belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: Names the only seat whose part is put back.</para>
    /// <para>When to use: Read by <see cref="PutInto"/>.</para>
    /// <para>Expected outcome: A seat of the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatId Seat { get; init; }

    /// <summary>The seat's memory.</summary>
    /// <remarks>
    /// <para>Purpose: Notes, callbacks, the campaign, operations, posture and the marks of the consultation.</para>
    /// <para>When to use: Put back as it is.</para>
    /// <para>Expected outcome: The memory of the copy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required CommanderMemory Memory { get; init; }

    /// <summary>The seat's credits.</summary>
    /// <remarks>
    /// <para>Purpose: Hires spend them.</para>
    /// <para>When to use: Put back as it is.</para>
    /// <para>Expected outcome: The credits of the copy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Credits { get; init; }

    /// <summary>The number of the seat's next hire.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps hire numbers from repeating across turns.</para>
    /// <para>When to use: Put back as it is.</para>
    /// <para>Expected outcome: The counter of the copy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int NextHireNumber { get; init; }

    /// <summary>The seat's hire orders.</summary>
    /// <remarks>
    /// <para>Purpose: Mercenaries the seat asked for this turn.</para>
    /// <para>When to use: Put back as they are.</para>
    /// <para>Expected outcome: The orders of the copy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<HireOrder> HireOrders { get; init; }

    /// <summary>The seat's paused build queues.</summary>
    /// <remarks>
    /// <para>Purpose: Hexes where the seat stopped building.</para>
    /// <para>When to use: Put back as they are.</para>
    /// <para>Expected outcome: The set of the copy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableSortedSet<HexCell> PausedQueues { get; init; }

    /// <summary>The standing orders of the seat's units.</summary>
    /// <remarks>
    /// <para>Purpose: What the seat's units do on their own.</para>
    /// <para>When to use: Put back for the units the seat still owns.</para>
    /// <para>Expected outcome: One entry for each ordered unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableSortedDictionary<UnitId, StandingOrder> StandingOrders { get; init; }

    /// <summary>The production of the hexes the seat controls.</summary>
    /// <remarks>
    /// <para>Purpose: Build queues the seat set.</para>
    /// <para>When to use: Put back on hexes the seat still controls.</para>
    /// <para>Expected outcome: One entry for each controlled hex that has production.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableSortedDictionary<HexCell, HexProduction> Production { get; init; }

    /// <summary>The hexes the seat controls.</summary>
    /// <remarks>
    /// <para>Purpose: Tells which hexes' production is the seat's to put back, including those it emptied.</para>
    /// <para>When to use: Read by <see cref="PutInto"/>.</para>
    /// <para>Expected outcome: The hexes of the copy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableSortedSet<HexCell> ControlledHexes { get; init; }

    /// <summary>The carrier of each of the seat's units, and of each mercenary it dismissed.</summary>
    /// <remarks>
    /// <para>Purpose: Embarking and unloading change them. A reply can take a mercenary off its ship and then dismiss it, and the live state refuses to dismiss one that is still aboard.</para>
    /// <para>When to use: Put back for the units the seat still owns.</para>
    /// <para>Expected outcome: Null for a unit that rides on no carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableSortedDictionary<UnitId, UnitId?> Carriers { get; init; }

    /// <summary>The mercenaries the seat dismissed.</summary>
    /// <remarks>
    /// <para>Purpose: A dismissal is repeated on the live state through the dismissal rule, so its checks and its effects are the live state's.</para>
    /// <para>When to use: Read by <see cref="PutInto"/>.</para>
    /// <para>Expected outcome: The units that the seat owned at the start and Neutral owns in the copy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<UnitId> Dismissed { get; init; }

    /// <summary>The numbers of the messages that this consultation showed and marked as seen.</summary>
    /// <remarks>
    /// <para>Purpose: A consultation works on its own copy of the state, so only the marks it made are carried to the live state. Messages that were stored meanwhile stay as they are.</para>
    /// <para>When to use: Read by <see cref="PutInto"/>.</para>
    /// <para>Expected outcome: Empty when the consultation marked none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<int> SeenMessages { get; init; } = [];

    /// <summary>The decisions about agreements that this consultation stored.</summary>
    /// <remarks>
    /// <para>Purpose: Carries only what the seat decided, by agreement number, so that an agreement closed or recorded meanwhile is not overwritten.</para>
    /// <para>When to use: Read by <see cref="PutInto"/>.</para>
    /// <para>Expected outcome: Empty when the seat decided nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SideAgreement> Decisions { get; init; } = [];

    /// <summary>Whether the live callbacks stay, because no answer was applied.</summary>
    /// <remarks>
    /// <para>Purpose: A consultation that failed, ran out of time or ended without an answer holds the callbacks that the seat had when it started. A battle may have ended since and brought back the callbacks that it had put away, and the old list would overwrite them. In the reference only an applied answer replaces the list.</para>
    /// <para>When to use: Set when the consultation gave no answer that was applied. Read by <see cref="PutInto"/>.</para>
    /// <para>Expected outcome: False, so the callbacks of the copy replace the live ones, as when an answer was applied.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool KeepsLiveCallbacks { get; init; }

    /// <summary>Takes the seat's part out of a consultation's workspace.</summary>
    /// <remarks>
    /// <para>Purpose: Reads what the consultation changed, as it stands now.</para>
    /// <para>When to use: After the consultation, or after the workspace was closed at a deadline.</para>
    /// <para>Expected outcome: The seat's part of the workspace's current state.</para>
    /// <para>Exceptions: An argument null exception when the workspace is missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    public static SeatPlanning Take(ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        return Of(workspace.View.State, workspace.State, workspace.Seat);
    }

    /// <summary>Takes the seat's part out of a state.</summary>
    /// <remarks>
    /// <para>Purpose: The same as <see cref="Take"/> when there is no workspace, such as for a seat that was not consulted.</para>
    /// <para>When to use: With the state the consultation started from and the state it ended with.</para>
    /// <para>Expected outcome: The seat's part of the current state. The dismissed units are those the seat owned at the start and Neutral owns now.</para>
    /// <para>Exceptions: An argument null exception when a state is missing.</para>
    /// </remarks>
    /// <param name="start">The state the consultation started from.</param>
    /// <param name="current">The state it ended with.</param>
    /// <param name="seat">The seat.</param>
    public static SeatPlanning Of(MatchState start, MatchState current, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(current);
        Owner owner = Owner.Of(seat);
        MatchSeat own = current.Seats.First(candidate => candidate.Id == seat);
        ImmutableSortedSet<HexCell> controlled = [.. current.Control.Where(pair => pair.Value == owner).Select(pair => pair.Key)];
        ImmutableArray<UnitId> dismissed = [.. start.Units.Where(unit => unit.Owner == owner && unit.IsMercenary && current.Units.Any(now => now.Id == unit.Id && now.Owner.Seat is null)).Select(unit => unit.Id)];
        return new SeatPlanning
        {
            Seat = seat,
            Memory = own.Memory,
            Credits = own.Credits,
            NextHireNumber = own.NextHireNumber,
            HireOrders = own.HireOrders,
            PausedQueues = own.PausedQueues,
            StandingOrders = current.StandingOrders.Where(pair => pair.Value.Owner == owner).ToImmutableSortedDictionary(pair => pair.Key, pair => pair.Value),
            Production = current.Production.Where(pair => controlled.Contains(pair.Key)).ToImmutableSortedDictionary(pair => pair.Key, pair => pair.Value),
            ControlledHexes = controlled,
            Carriers = current.Units.Where(unit => unit.Owner == owner || dismissed.Contains(unit.Id)).ToImmutableSortedDictionary(unit => unit.Id, unit => unit.Carrier),
            Dismissed = dismissed,
            SeenMessages = [.. current.Diplomacy.Messages.Where(message => message.IsSeen && start.Diplomacy.Messages.Any(before => before.Id == message.Id && !before.IsSeen)).Select(message => message.Id)],
            Decisions = [.. current.Diplomacy.Agreements.Where(row => row.Seat == seat && row.DecisionTurn is not null && start.Diplomacy.Agreements.Any(before => before.Id == row.Id && (before.Decision != row.Decision || before.DecisionTurn != row.DecisionTurn || !string.Equals(before.DecisionReason, row.DecisionReason, StringComparison.Ordinal))))],
        };
    }

    /// <summary>Puts the seat's part into the live state.</summary>
    /// <remarks>
    /// <para>Purpose: Applies a consultation's result to a match that other seats edited meanwhile. It changes nothing that another seat owns.</para>
    /// <para>When to use: When a consultation settles, on the host's thread.</para>
    /// <para>Expected outcome: The live state with the seat's memory, credits, hires, queues, standing orders, production, cargo and dismissals as the consultation left them. A dismissal the live state now refuses is dropped and logged.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    /// <param name="live">The live state.</param>
    public MatchState PutInto(GameMap map, MatchState live)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(live);
        GameLog.Debug("Putting the plan of {0} into the live state", Seat);
        Owner owner = Owner.Of(Seat);
        MatchState state = live.WithSeat(Seat, own => own with
        {
            Memory = KeepsLiveCallbacks ? Memory with { Callbacks = own.Memory.Callbacks } : Memory,
            Credits = Credits,
            NextHireNumber = NextHireNumber,
            HireOrders = HireOrders,
            PausedQueues = PausedQueues,
        });
        HashSet<UnitId> owned = [.. state.Units.Where(unit => unit.Owner == owner).Select(unit => unit.Id)];
        state = state with
        {
            StandingOrders = state.StandingOrders.RemoveRange(state.StandingOrders.Where(pair => pair.Value.Owner == owner).Select(pair => pair.Key))
                .AddRange(StandingOrders.Where(pair => owned.Contains(pair.Key))),
            Units = [.. state.Units.Select(unit => unit.Owner == owner && Carriers.TryGetValue(unit.Id, out UnitId? carrier) ? unit with { Carrier = carrier } : unit)],
        };
        foreach (HexCell cell in ControlledHexes.Where(cell => state.Control.TryGetValue(cell, out Owner controller) && controller == owner))
        {
            state = state.WithProduction(cell, Production.TryGetValue(cell, out HexProduction? production) ? production : new HexProduction([], 0, null));
        }

        foreach (UnitId unit in Dismissed)
        {
            DismissResult result = Dismissal.Dismiss(map, state, Seat, unit);
            if (result.Refusal is { } refusal)
            {
                GameLog.Info("The dismissal of {0} by {1} was dropped: {2}", unit, Seat, refusal);
                continue;
            }

            state = result.State;
        }

        return PutDiplomacy(state);
    }

    /// <summary>Puts the marks and decisions of the consultation into the live state.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the shown messages as seen and stores each decision on an agreement that is still active, while agreements are still in play. Nothing else of the copy's diplomacy is put back.</para>
    /// <para>When to use: By <see cref="PutInto"/>.</para>
    /// <para>Expected outcome: The live state with the marks and the decisions that still hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="live">The live state.</param>
    private MatchState PutDiplomacy(MatchState live)
    {
        MatchDiplomacy diplomacy = SeenMessages.IsDefaultOrEmpty ? live.Diplomacy : MessageRules.MarkSeen(live.Diplomacy, SeenMessages);
        bool inPlay = DiplomacyGates.AgreementsEnabled(live, true);
        foreach (SideAgreement decision in Decisions.IsDefaultOrEmpty ? [] : Decisions)
        {
            SideAgreement? row = AgreementRecords.Find(diplomacy, decision.Id);
            bool counterpartActive = row is not null && live.Seats.FirstOrDefault(seat => seat.Id == row.Counterpart)?.IsActive == true;
            if (!inPlay || row is null || row.Seat != Seat || AgreementRules.Standing(row.Status, row.EndTurn, live.TurnNumber, counterpartActive) != AgreementStanding.Active || decision.Decision is not { } kept)
            {
                GameLog.Info("The decision of {0} on agreement {1} was dropped", Seat, decision.Id);
                continue;
            }

            diplomacy = AgreementRecords.SetDecision(diplomacy, decision.Id, kept, decision.DecisionReason ?? string.Empty, decision.DecisionTurn ?? live.TurnNumber).Diplomacy;
        }

        return live with { Diplomacy = diplomacy };
    }
}
