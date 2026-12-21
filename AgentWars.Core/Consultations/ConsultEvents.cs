using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Briefings.Units;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Operations;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Consultations;

/// <summary>Decides whether a commander is consulted at the opening of a planning turn.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>evaluateMandatoryOverrides</c>, <c>evaluateSubscriptionEvents</c>, <c>computePostResolutionConsultTriggers</c> and the strategic part of <c>afterResolution</c>. The facts of the last turn are read for the seat itself and for every other seat, where the reference asks about its one human.</para>
/// <para>When to use: At the opening of each planning turn, for each seat a model leads. The first turn has no facts of a last one, and neither has a match that was loaded from a file without them, so <c>first_consultation</c> fires there. Messages that a seat has not read also call for a consultation in the reference, and wait for the milestone that brings messages.</para>
/// <para>Expected outcome: A <see cref="ConsultDecision"/>. In every-turn mode the state is not touched and the answer is yes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ConsultEvents
{
    /// <summary>How many turns a seat can go without a consultation.</summary>
    /// <remarks>
    /// <para>Purpose: A quiet seat is still consulted now and then.</para>
    /// <para>When to use: By <see cref="Mandatory"/>.</para>
    /// <para>Expected outcome: Five turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int DeadmanTurns = 5;

    /// <summary>Evaluates the events of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Consuming the new contacts and adding the units that fought change the state even when the answer is no.</para>
    /// <para>When to use: Once for each led seat at the opening of a turn.</para>
    /// <para>Expected outcome: The decision.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match at the opening of the turn.</param>
    /// <param name="seat">The led seat.</param>
    /// <param name="facts">The facts of the turn that was just resolved, or null on the first turn and after a load from a file that holds none.</param>
    /// <param name="mode">When commanders are consulted.</param>
    /// <param name="ordersEnabled">Whether the orders tool group is on for the seat.</param>
    public static ConsultDecision Evaluate(GameMap map, MatchState state, SeatId seat, TurnFacts? facts, ConsultMode mode, bool ordersEnabled)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Evaluating the events of {0} on turn {1}", seat, state.TurnNumber);
        if (mode == ConsultMode.EveryTurn)
        {
            return new ConsultDecision(state, [], [], true, false);
        }

        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        TurnFacts known = facts ?? TurnFacts.Empty;
        ImmutableArray<UnitId> combatants = known.Combatants.GetValueOrDefault(seat, []);
        ImmutableArray<UnitId> removedOwn = known.RemovedBySeat.GetValueOrDefault(seat, []);
        List<ConsultOverride> overrides = [.. Mandatory(map, state, own, combatants, removedOwn, ordersEnabled)];
        MatchState next = Consumed(state, seat, combatants);
        ImmutableArray<FiredSubscription> fired = Subscriptions(state, own, new SubscriptionFacts([.. combatants.Select(id => id.ToString())], [.. known.Removed.Select(id => id.ToString())], [.. removedOwn.Select(id => id.ToString())], known.Destroyed));
        bool idle = !SeatActed(known, seat);
        bool observable = known.Observed.GetValueOrDefault(seat);
        bool consult = overrides.Count > 0 || !fired.IsEmpty || idle || observable;
        return new ConsultDecision(next, [.. overrides], fired, consult, consult && overrides.Count == 0 && fired.IsEmpty);
    }

    /// <summary>Tells whether the seat did something last turn.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that neither marched nor fought is idle and is consulted.</para>
    /// <para>When to use: By <see cref="Evaluate"/>.</para>
    /// <para>Expected outcome: True when a unit marched or fought.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">What the last turn left behind.</param>
    /// <param name="seat">The seat.</param>
    private static bool SeatActed(TurnFacts facts, SeatId seat) =>
        facts.Marched.GetValueOrDefault(seat) || facts.Combatants.GetValueOrDefault(seat, []).Length > 0;

    /// <summary>Marks the turn's events as read.</summary>
    /// <remarks>
    /// <para>Purpose: An event calls for one consultation only, and the attack mix is compared with the turn before.</para>
    /// <para>When to use: Once for each evaluation, whether the seat is consulted or not.</para>
    /// <para>Expected outcome: The state with the seat's contacts emptied, its combatants added and its attack mix renewed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="combatants">The seat's units that fought last turn.</param>
    private static MatchState Consumed(MatchState state, SeatId seat, ImmutableArray<UnitId> combatants) =>
        state.WithSeat(seat, own => own with
        {
            Memory = own.Memory with
            {
                NewContacts = [],
                CombatSinceConsultation = own.Memory.CombatSinceConsultation.Union(combatants),
                LastAttackMix = Mix(state, own.Id),
            },
        });

    /// <summary>Lists the events that call for a consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's mandatory events in their order, because the prompt lists them that way.</para>
    /// <para>When to use: By <see cref="Evaluate"/>.</para>
    /// <para>Expected outcome: One entry for each event, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="own">The seat.</param>
    /// <param name="combatants">The seat's units that fought last turn.</param>
    /// <param name="removedOwn">The seat's units that were lost last turn.</param>
    /// <param name="ordersEnabled">Whether the order tools are on.</param>
    private static IEnumerable<ConsultOverride> Mandatory(GameMap map, MatchState state, MatchSeat own, ImmutableArray<UnitId> combatants, ImmutableArray<UnitId> removedOwn, bool ordersEnabled)
    {
        CommanderMemory memory = own.Memory;
        if (memory.LastConsultationTurn == 0)
        {
            yield return new ConsultOverride("first_consultation");
        }

        foreach (UnitId unit in combatants)
        {
            if (!memory.CombatSinceConsultation.Contains(unit))
            {
                yield return new ConsultOverride("first_combat", unit);
                break;
            }
        }

        foreach (UnitId unit in memory.NewContacts)
        {
            yield return new ConsultOverride("new_contact", unit);
        }

        foreach (UnitId unit in removedOwn)
        {
            yield return new ConsultOverride("unit_destroyed", unit);
        }

        foreach (MatchUnit unit in state.Units.Where(candidate => candidate.Owner == Owner.Of(own.Id)))
        {
            if (!state.StandingOrders.TryGetValue(unit.Id, out StandingOrder? order))
            {
                yield return new ConsultOverride("unordered_unit", unit.Id);
            }
            else if (UnitRules.WarningStatuses.Contains(StoredText.Of(order.Status)))
            {
                yield return new ConsultOverride("standing_order_blocked", unit.Id);
            }
        }

        if (memory.LastConsultationTurn > 0 && state.TurnNumber - memory.LastConsultationTurn >= DeadmanTurns)
        {
            yield return new ConsultOverride("deadman", null, state.TurnNumber - memory.LastConsultationTurn);
        }

        if (MixChange(state, own) is { } change)
        {
            yield return change;
        }

        if (CampaignReady(map, state, own, ordersEnabled))
        {
            yield return new ConsultOverride("campaign_ready");
        }

        if (ordersEnabled && memory.OperationEventTurn == state.TurnNumber)
        {
            yield return new ConsultOverride("operation_update");
        }
    }

    /// <summary>Lists who could attack whom right now.</summary>
    /// <remarks>
    /// <para>Purpose: A change in it means the front moved.</para>
    /// <para>When to use: By <see cref="Consumed"/> and <see cref="MixChange"/>.</para>
    /// <para>Expected outcome: The seat's units with a target in reach, and those targets, in ordinal order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    private static AttackMix Mix(MatchState state, SeatId seat)
    {
        Owner own = Owner.Of(seat);
        HashSet<UnitId> attackers = [];
        HashSet<UnitId> targets = [];
        foreach (MatchUnit mine in state.Units.Where(unit => unit.Owner == own))
        {
            foreach (MatchUnit other in state.Units.Where(unit => unit.Owner.Seat is not null && unit.Owner != own))
            {
                if (CanHitNow(mine, other))
                {
                    attackers.Add(mine.Id);
                    targets.Add(other.Id);
                }
            }
        }

        return new AttackMix(state.TurnNumber, [.. attackers.Select(id => id.ToString()).Order(StringComparer.Ordinal)], [.. targets.Select(id => id.ToString()).Order(StringComparer.Ordinal)]);
    }

    /// <summary>Tells whether one unit could attack another from where it stands.</summary>
    /// <remarks>
    /// <para>Purpose: A unit with a weapon range reaches that far, and one without reaches its own hex. Missiles do not count.</para>
    /// <para>When to use: By <see cref="Mix"/>.</para>
    /// <para>Expected outcome: False when no distance can be measured.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="attacker">The attacker.</param>
    /// <param name="target">The target.</param>
    private static bool CanHitNow(MatchUnit attacker, MatchUnit target)
    {
        if (attacker.Type == UnitType.Missile)
        {
            return false;
        }

        int? distance = HexRange.Distance(attacker.Cell, target.Cell);
        if (distance is null)
        {
            return false;
        }

        int range = CombatValues.WeaponRange(attacker.Type);
        return range > 0 ? distance <= range : distance == 0;
    }

    /// <summary>Compares the attack mix with the one of the turn before.</summary>
    /// <remarks>
    /// <para>Purpose: Calls for a consultation when a unit came into or left reach.</para>
    /// <para>When to use: By <see cref="Mandatory"/>.</para>
    /// <para>Expected outcome: The event with the four counts, or null when nothing changed or the last mix is not from the turn before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="own">The seat.</param>
    private static ConsultOverride? MixChange(MatchState state, MatchSeat own)
    {
        AttackMix current = Mix(state, own.Id);
        AttackMix? last = own.Memory.LastAttackMix;
        if (state.TurnNumber <= 1 || last is null || last.TurnNumber != state.TurnNumber - 1)
        {
            return null;
        }

        bool same = last.Attackers.ToHashSet(StringComparer.Ordinal).SetEquals(current.Attackers) && last.Targets.ToHashSet(StringComparer.Ordinal).SetEquals(current.Targets);
        return same ? null : new ConsultOverride("attack_mix_changed") { AttackersBefore = last.Attackers.Length, AttackersAfter = current.Attackers.Length, TargetsBefore = last.Targets.Length, TargetsAfter = current.Targets.Length };
    }

    /// <summary>Tells whether the campaign can start its assault.</summary>
    /// <remarks>
    /// <para>Purpose: The commander should decide when enough units stand near the target.</para>
    /// <para>When to use: By <see cref="Mandatory"/>.</para>
    /// <para>Expected outcome: True when enough free ground units are close enough.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="own">The seat.</param>
    /// <param name="ordersEnabled">Whether the order tools are on.</param>
    private static bool CampaignReady(GameMap map, MatchState state, MatchSeat own, bool ordersEnabled)
    {
        if (!ordersEnabled || own.Memory.Campaign is not { } campaign)
        {
            return false;
        }

        HashSet<UnitId> inOperation = [.. own.Memory.Operations.SelectMany(operation => operation.Units)];
        List<HexCell> ground = [.. state.Units.Where(unit => unit.Owner == Owner.Of(own.Id) && unit.Type is UnitType.Infantry or UnitType.Armor && unit.Carrier is null && !inOperation.Contains(unit.Id)).Select(unit => unit.Cell)];
        return CampaignRules.AssaultReady(campaign, ground, HexRange.Distance, CampaignObjectiveFlow.AssaultMinUnitsOf(own));
    }

    /// <summary>Finds the subscriptions that fired.</summary>
    /// <remarks>
    /// <para>Purpose: The commander chose these events itself, so their parameters are untrusted text. A battle reads the same rules with sub-unit IDs in the sets.</para>
    /// <para>When to use: By <see cref="Evaluate"/> and by the battle's after-beat evaluation.</para>
    /// <para>Expected outcome: The fired ones in the order they were stored. An event that the reference never raises does not fire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="own">The seat, whose memory holds the subscriptions.</param>
    /// <param name="facts">What the last turn or beat left behind.</param>
    internal static ImmutableArray<FiredSubscription> Subscriptions(MatchState state, MatchSeat own, SubscriptionFacts facts)
    {
        HashSet<string> combat = [.. facts.Combatants];
        HashSet<string> removed = [.. facts.Removed];
        HashSet<string> removedMine = [.. facts.RemovedOwn];
        List<FiredSubscription> fired = [];
        foreach (CallbackSubscription subscription in own.Memory.Callbacks)
        {
            JsonObject parameters = Parameters(subscription.Parameters);
            string? unit = parameters["unitId"] is JsonValue id && id.TryGetValue(out string? text) ? text : null;
            switch (subscription.EventType)
            {
                case "turns":
                    // The model writes the count, so it can be a fraction or too large for an int.
                    double n = parameters["n"] is JsonValue number && number.GetValueKind() == JsonValueKind.Number ? number.GetValue<double>() : 0;
                    if (state.TurnNumber >= subscription.SubscribedTurn + n)
                    {
                        fired.Add(new FiredSubscription("turns", parameters));
                    }

                    break;
                case "unit_engaged" when !string.IsNullOrEmpty(unit) && combat.Contains(unit):
                    fired.Add(Named("unit_engaged", parameters, unit));
                    break;
                case "unit_destroyed":
                    DestroyedEvent(fired, parameters, removed, removedMine);
                    break;
                case "unit_arrived" when !string.IsNullOrEmpty(unit) && UnitId.TryParse(unit) is { } arrived && state.StandingOrders.TryGetValue(arrived, out StandingOrder? order) && StoredText.Of(order.Status) == "arrived":
                    fired.Add(new FiredSubscription("unit_arrived", parameters, arrived));
                    break;
                case "infrastructure_destroyed":
                    InfrastructureEvent(fired, parameters, facts.Destroyed);
                    break;
            }
        }

        return [.. fired];
    }

    /// <summary>Makes a fired subscription that names a unit or a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: A strategic ID and a battle's sub-unit ID never read as each other, so one of the two fields is set.</para>
    /// <para>When to use: By the unit events.</para>
    /// <para>Expected outcome: The fired subscription.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The event name.</param>
    /// <param name="parameters">The subscription's parameters.</param>
    /// <param name="text">The ID the model wrote.</param>
    private static FiredSubscription Named(string name, JsonObject parameters, string text) =>
        new(name, parameters, UnitId.TryParse(text)) { SubUnit = Battles.SubUnitId.TryParse(text) };

    /// <summary>Checks a subscription to destroyed units.</summary>
    /// <remarks>
    /// <para>Purpose: It can ask for the seat's own units, for enemy units, or for one unit by ID.</para>
    /// <para>When to use: By <see cref="Subscriptions"/>.</para>
    /// <para>Expected outcome: One entry is added when it fired.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fired">The fired subscriptions so far.</param>
    /// <param name="parameters">The subscription's parameters.</param>
    /// <param name="removed">Every unit that was lost last turn.</param>
    /// <param name="removedMine">Those of the seat.</param>
    private static void DestroyedEvent(List<FiredSubscription> fired, JsonObject parameters, HashSet<string> removed, HashSet<string> removedMine)
    {
        string? side = parameters["side"] is JsonValue value && value.TryGetValue(out string? text) ? text : null;
        if (side == "own" && removedMine.Count > 0)
        {
            fired.Add(new FiredSubscription("unit_destroyed", parameters));
        }
        else if (side == "enemy" && removed.Any(id => !removedMine.Contains(id)))
        {
            fired.Add(new FiredSubscription("unit_destroyed", parameters));
        }
        else if (side is not null && side != "own" && side != "enemy" && removed.Contains(side))
        {
            fired.Add(Named("unit_destroyed", parameters, side));
        }
    }

    /// <summary>Checks a subscription to destroyed infrastructure.</summary>
    /// <remarks>
    /// <para>Purpose: It can name a kind, a hex, both or neither.</para>
    /// <para>When to use: By <see cref="Subscriptions"/>.</para>
    /// <para>Expected outcome: One entry is added for the first event that matches, with what was found.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fired">The fired subscriptions so far.</param>
    /// <param name="parameters">The subscription's parameters.</param>
    /// <param name="events">What was destroyed last turn.</param>
    private static void InfrastructureEvent(List<FiredSubscription> fired, JsonObject parameters, ImmutableArray<Losses.InfrastructureEvent> events)
    {
        string targetType = parameters["targetType"] is JsonValue type && type.TryGetValue(out string? typeText) ? typeText : string.Empty;
        string hex = parameters["h3Index"] is JsonValue cell && cell.TryGetValue(out string? hexText) ? hexText : string.Empty;
        foreach (Losses.InfrastructureEvent found in events)
        {
            string foundType = found.Type.ToString().ToLowerInvariant();
            if ((targetType.Length == 0 || foundType == targetType) && (hex.Length == 0 || found.Cell.ToString() == hex))
            {
                JsonObject matched = (JsonObject)parameters.DeepClone();
                matched["matchedTargetType"] = foundType;
                matched["matchedH3Index"] = found.Cell.ToString();
                matched["changedRubbleCount"] = found.Rubble;
                matched["destroyedAirUnitsCount"] = found.AirUnits;
                fired.Add(new FiredSubscription("infrastructure_destroyed", matched));
                return;
            }
        }
    }

    /// <summary>Reads the stored parameters of a subscription.</summary>
    /// <remarks>
    /// <para>Purpose: They are stored as JSON text.</para>
    /// <para>When to use: By <see cref="Subscriptions"/>.</para>
    /// <para>Expected outcome: The object, or an empty one when the text is not an object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The stored text.</param>
    private static JsonObject Parameters(string text)
    {
        try
        {
            return JsonNode.Parse(text) as JsonObject ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
