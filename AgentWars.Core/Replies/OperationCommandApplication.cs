using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.Memories;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Replies;

/// <summary>Applies the <c>operations</c> commands of a reply: cancels first, then at most one launch.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>applyOperationCommands</c>. Every command is resolved against the operations as stored, so a cancel and a launch of one reply do not see each other's units twice. Only when something applied are the operations, the actions that start or end them, the event turn and the offer written.</para>
/// <para>When to use: By <see cref="ReplyApplication"/>, once for each final reply, in a strategic consultation with orders on.</para>
/// <para>Expected outcome: The workspace holds the operations. A land launch changes the campaign target, and stores no operation.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OperationCommandApplication
{
    private const string CampaignCancel = "operations cancel dropped: the land campaign cannot be cancelled; launch a land option to give it a new target.";

    /// <summary>Applies the commands.</summary>
    /// <remarks>
    /// <para>Purpose: Resolves every command first, then writes the result once.</para>
    /// <para>When to use: Once for each final reply that has commands.</para>
    /// <para>Expected outcome: The number applied, which counts cancels and a launch of a sea or air operation, and the reasons for the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="commands">The commands as read.</param>
    /// <param name="offered">The rows of the table of operations that the prompt offered, in order.</param>
    /// <param name="keptOrders">The units, as written, that the reply gave or cancelled a standing order for.</param>
    public static (int Applied, ImmutableArray<string> Reasons) Apply(ConsultWorkspace workspace, ImmutableArray<OperationCommand> commands, ImmutableArray<OperationCandidate> offered, IReadOnlySet<string> keptOrders)
    {
        var resolution = new Resolution(workspace, offered);
        resolution.Run(commands, keptOrders);
        if (resolution.Applied > 0)
        {
            Write(workspace, resolution);
        }

        return (resolution.Applied, [.. resolution.Reasons]);
    }

    private static void Write(ConsultWorkspace workspace, Resolution resolution)
    {
        int turn = workspace.View.State.TurnNumber;
        workspace.TryApply(state =>
        {
            MatchState acted = OperationActions.Apply(workspace.Map, state, workspace.Seat, resolution.Actions).State;
            return acted.WithSeat(workspace.Seat, seat =>
            {
                CommanderMemory memory = seat.Memory with
                {
                    Operations = [.. resolution.Operations.OrderBy(operation => operation.Id, StringComparer.Ordinal)],
                    OperationEventTurn = turn,
                    OperationOffer = resolution.Launched ? seat.Memory.OperationOffer with { ClearOfferTurn = null } : seat.Memory.OperationOffer,
                };
                foreach (HexCell target in resolution.CancelledLiftTargets)
                {
                    if (memory.Campaign is { } campaign && campaign.Target == target)
                    {
                        memory = memory with { Campaign = campaign with { LiftCancelledTurn = turn } };
                    }
                }

                return seat with { Memory = memory };
            });
        });
    }

    private sealed class Resolution
    {
        private readonly ConsultWorkspace _workspace;
        private readonly ImmutableArray<OperationCandidate> _offered;
        private readonly CommanderView _view;
        private readonly ImmutableArray<Operation> _stored;
        private readonly Dictionary<string, Operation?> _replaced = new(StringComparer.Ordinal);

        public Resolution(ConsultWorkspace workspace, ImmutableArray<OperationCandidate> offered)
        {
            _workspace = workspace;
            _offered = offered.IsDefault ? [] : offered;
            _view = workspace.View;
            _stored = workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.Operations;
            Operations = _stored;
        }

        public int Applied { get; private set; }

        public bool Launched { get; private set; }

        public List<string> Reasons { get; } = [];

        public List<OperationAction> Actions { get; } = [];

        public List<HexCell> CancelledLiftTargets { get; } = [];

        public ImmutableArray<Operation> Operations { get; private set; }

        public void Run(ImmutableArray<OperationCommand> commands, IReadOnlySet<string> keptOrders)
        {
            foreach (OperationCommand.Cancel cancel in commands.OfType<OperationCommand.Cancel>())
            {
                ResolveCancel(cancel.Id, keptOrders);
            }

            Operations = [.. _stored.Select(operation => _replaced.TryGetValue(operation.Id, out Operation? next) ? next : operation).OfType<Operation>()];
            OperationCommand? launch = commands.FirstOrDefault(command => command is not OperationCommand.Cancel);
            if (launch is null)
            {
                return;
            }

            Launch launched = launch is OperationCommand.LaunchOption option ? ResolveOption(option.Option) : ResolveNamed((OperationCommand.LaunchObjective)launch);
            Reasons.AddRange(launched.Reasons);
            if (launched.Step is null)
            {
                return;
            }

            Actions.AddRange(launched.Step.Actions);
            if (launched.Step.Next is { } next)
            {
                Operations = Operations.Add(next);
            }

            Applied++;
            Launched = true;
        }

        private void ResolveCancel(string id, IReadOnlySet<string> keptOrders)
        {
            if (id == OperationIds.Campaign)
            {
                Reasons.Add(CampaignCancel);
                return;
            }

            Operation? operation = _stored.FirstOrDefault(row => row.Id == id);
            if (operation is null || _replaced.ContainsKey(operation.Id))
            {
                Reasons.Add($"operations cancel dropped: {id} is not one of your operations.");
                return;
            }

            if (operation.Phase == OperationPhase.Return)
            {
                Reasons.Add($"operations cancel dropped: {id} is already returning.");
                return;
            }

            OperationStep step = OperationAdvance.Cancel(operation, OperationFactsBuilder.Build(_view, operation, _workspace.State));
            _replaced[id] = step.Next;
            if (operation.PurposeOrRaid == OperationPurpose.Campaign)
            {
                CancelledLiftTargets.Add(operation.Objective);
            }

            Actions.AddRange(step.Actions.Where(action => !KeptByReply(action, keptOrders)));
            Applied++;
        }

        private static bool KeptByReply(OperationAction action, IReadOnlySet<string> keptOrders) =>
            action.Kind is OperationActionKind.CancelOrder or OperationActionKind.March or OperationActionKind.Defend && keptOrders.Contains(action.Unit.ToString());

        private Launch ResolveOption(string letter)
        {
            int index = OperationRules.OptionLetters.IndexOf(letter);
            if (index < 0 || index >= _offered.Length)
            {
                return Launch.Refused($"operations launch dropped: option {letter} is not listed this turn.");
            }

            OperationCandidate candidate = _offered[index];
            return candidate.Method == OperationChoiceMethod.Land
                ? LandLaunch(candidate.Objective, _view.Codes.Code(candidate.Objective))
                : Accept(candidate, $"operations launch dropped: option {letter} is no longer available.");
        }

        private Launch ResolveNamed(OperationCommand.LaunchObjective command)
        {
            if (_view.Codes.TryCell(command.Objective) is not { } objective)
            {
                return Launch.Refused($"operations launch dropped: {command.Objective} is not a hex code on this map.");
            }

            if (command.Method == OperationChoiceMethod.Land)
            {
                return LandLaunch(objective, command.Objective);
            }

            string method = command.Method == OperationChoiceMethod.Air ? "air" : "sea";
            CampaignCity? city = CampaignObjectiveFlow.KnownCitiesFor(_view, ImmutableHashSet<SeatId>.Empty).FirstOrDefault(row => row.Cell == objective);
            if (city is null)
            {
                return Launch.Refused($"operations launch dropped: {command.Objective} is not a known enemy city.");
            }

            OperationMethod kind = command.Method == OperationChoiceMethod.Air ? OperationMethod.Air : OperationMethod.Sea;
            MatchSeat own = _view.State.Seats.First(seat => seat.Id == _workspace.Seat);
            int running = Operations.Count(operation => operation.Method == kind && operation.PurposeOrRaid != OperationPurpose.Campaign);
            if (running >= OperationCandidates.SlotsFor(_view.State, kind, PostureSettings.ForSeat(own)))
            {
                return Launch.Refused($"operations launch dropped: you already have as many {method} operations as you can run.");
            }

            if (kind == OperationMethod.Air && (city.KnownFortifiedCount > 0 || _workspace.State.Units.Any(unit => unit.Owner != Owner.Of(_workspace.Seat) && unit.Cell == objective)))
            {
                return Launch.Refused($"operations launch dropped: {command.Objective} is defended, and an air drop needs an empty, unfortified city.");
            }

            OperationCandidate? candidate = OperationCandidates.ForSeat(new OperationCandidateRequest { View = _view, Active = Operations, Only = new OperationFocus(objective, command.Method) }).FirstOrDefault();
            return candidate is null
                ? Launch.Refused($"operations launch dropped: {command.Objective} cannot be reached by {method} with the units you have free.")
                : Accept(candidate, $"operations launch dropped: {command.Objective} cannot be reached by {method} with the units you have free.");
        }

        private Launch Accept(OperationCandidate candidate, string unavailable)
        {
            HashSet<UnitId> busy = [.. Operations.SelectMany(operation => operation.Units.Concat(operation.Carriers))];
            if (candidate.Units.Concat(candidate.Carriers).Any(busy.Contains))
            {
                return Launch.Refused(unavailable);
            }

            int turn = _view.State.TurnNumber;
            var operation = new Operation
            {
                Id = OperationIds.Next(ReferenceSeatText.Of(_view.State.Seats, _workspace.Seat), _stored.Concat(Operations), turn),
                Method = candidate.Method == OperationChoiceMethod.Air ? OperationMethod.Air : OperationMethod.Sea,
                Objective = candidate.Objective,
                Muster = candidate.Muster,
                Landing = candidate.Method == OperationChoiceMethod.Air ? candidate.Landing : null,
                Units = candidate.Units,
                Carriers = candidate.Carriers,
                Phase = OperationPhase.Muster,
                Source = OperationSource.Commander,
                LaunchedTurn = turn,
                PhaseTurn = turn,
            };
            return new Launch(OperationAdvance.Advance(operation, OperationFactsBuilder.Build(_view, operation, _workspace.State)), []);
        }

        private Launch LandLaunch(HexCell objective, string label)
        {
            ReplyChoiceResult result = CampaignTargetOverride.ApplyTarget(_workspace.Map, _workspace.State, _workspace.Seat, objective, label, false);
            _workspace.TryApply(_ => result.State);
            const string prefix = "campaignTarget dropped: ";
            return new Launch(null, [.. result.DropReasons.Select(reason => reason.StartsWith(prefix, StringComparison.Ordinal) ? $"operations launch dropped: {reason[prefix.Length..]}" : reason)]);
        }
    }

    private sealed record Launch(OperationStep? Step, ImmutableArray<string> Reasons)
    {
        public static Launch Refused(string reason) => new(null, [reason]);
    }
}
