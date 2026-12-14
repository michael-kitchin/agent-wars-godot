using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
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
    /// <summary>The reason for a cancel that names the land campaign.</summary>
    /// <remarks>
    /// <para>Purpose: The land campaign is not an operation that can end. A model changes it by launching a land option, which gives it a new target.</para>
    /// <para>When to use: When a cancel command carries the campaign's operation ID.</para>
    /// <para>Expected outcome: The sentence that the cancel was dropped, with what to do instead.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string CampaignCancel = "operations cancel dropped: the land campaign cannot be cancelled; launch a land option to give it a new target.";

    /// <summary>The reason when the commands could not be applied at all.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text. The model reads it in its next briefing.</para>
    /// <para>When to use: When an error stopped the commands.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string ApplyFailed = "operations dropped: the engine could not apply them.";

    /// <summary>Applies the commands.</summary>
    /// <remarks>
    /// <para>Purpose: Resolves every command first, then writes the result once. An error drops the commands and no other part of the reply, as in the reference.</para>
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
        MatchState before = workspace.State;
        try
        {
            var resolution = new Resolution(workspace, offered);
            resolution.Run(commands, keptOrders);
            if (resolution.Applied > 0)
            {
                Write(workspace, resolution);
            }

            return (resolution.Applied, [.. resolution.Reasons]);
        }
#pragma warning disable CA1031 // The rest of the reply must still be applied, whatever went wrong here.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The operation commands of {0} could not be applied", workspace.Seat);
            workspace.TryApply(_ => before);
            return (0, [ApplyFailed]);
        }
    }

    /// <summary>Writes a resolved set of commands into the workspace.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the actions that start or end operations, stores the operations sorted by ID, sets the event turn, clears the offer's pending clear turn after a launch, and marks a campaign whose lift was cancelled.</para>
    /// <para>When to use: By <see cref="Apply"/>, only when at least one command applied.</para>
    /// <para>Expected outcome: The workspace's state holds the seat's new operations and memory marks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="resolution">The resolved commands.</param>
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

    /// <summary>The working record of one reply's operation commands.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what the commands decided, without touching the workspace, so <see cref="Write"/> can apply it once.</para>
    /// <para>When to use: Built by <see cref="Apply"/>, then run once.</para>
    /// <para>Expected outcome: After <c>Run</c>, its properties hold the count applied, the reasons, the actions and the new operations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Resolution
    {
        /// <summary>The consultation's workspace.</summary>
        /// <remarks>
        /// <para>Purpose: Gives access to the map, the current state and the seat.</para>
        /// <para>When to use: By the resolution steps that read the state or a land launch that writes the campaign target.</para>
        /// <para>Expected outcome: The workspace passed to the constructor.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ConsultWorkspace _workspace;

        /// <summary>The operations the prompt offered, in table order.</summary>
        /// <remarks>
        /// <para>Purpose: A launch by option letter picks a row of this table, so the letters mean what the model saw.</para>
        /// <para>When to use: By <c>ResolveOption</c>.</para>
        /// <para>Expected outcome: The offered rows, never the default array.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ImmutableArray<OperationCandidate> _offered;

        /// <summary>The commander's view at the start of the consultation.</summary>
        /// <remarks>
        /// <para>Purpose: Codes, known cities and seats are read from the view the model was shown, not from later changes.</para>
        /// <para>When to use: By every step that names a hex or a seat.</para>
        /// <para>Expected outcome: The view of the workspace.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly CommanderView _view;

        /// <summary>The operations as stored before any command ran.</summary>
        /// <remarks>
        /// <para>Purpose: Every command is resolved against this list, so a cancel and a launch of one reply do not see each other's changes twice.</para>
        /// <para>When to use: By cancels and by the ID of a new operation.</para>
        /// <para>Expected outcome: The seat's stored operations.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly ImmutableArray<Operation> _stored;

        /// <summary>The stored operations that a cancel replaced, by operation ID.</summary>
        /// <remarks>
        /// <para>Purpose: A cancel turns an operation into its returning form, or removes it when the value is null. A second cancel of the same ID is refused.</para>
        /// <para>When to use: By <c>ResolveCancel</c>, and by <c>Run</c> when it builds the operations that remain.</para>
        /// <para>Expected outcome: One entry for each cancelled operation, with its replacement or null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private readonly Dictionary<string, Operation?> _replaced = new(StringComparer.Ordinal);

        /// <summary>Starts a resolution for one reply.</summary>
        /// <remarks>
        /// <para>Purpose: Reads the stored operations once, so every command sees the same list.</para>
        /// <para>When to use: By <see cref="Apply"/>.</para>
        /// <para>Expected outcome: A resolution whose operations equal the stored ones.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="workspace">The consultation's workspace.</param>
        /// <param name="offered">The rows of the table of operations the prompt offered. May be the default array.</param>
        public Resolution(ConsultWorkspace workspace, ImmutableArray<OperationCandidate> offered)
        {
            _workspace = workspace;
            _offered = offered.IsDefault ? [] : offered;
            _view = workspace.View;
            _stored = workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Memory.Operations;
            Operations = _stored;
        }

        /// <summary>The number of commands that took effect.</summary>
        /// <remarks>
        /// <para>Purpose: <see cref="Apply"/> reports it, and <see cref="Write"/> runs only when it is above zero.</para>
        /// <para>When to use: After <c>Run</c>.</para>
        /// <para>Expected outcome: Cancels that applied, plus one for a launch of a sea or air operation.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public int Applied { get; private set; }

        /// <summary>Whether a sea or air operation was launched.</summary>
        /// <remarks>
        /// <para>Purpose: A launch clears the operation offer's pending clear turn, which a cancel alone does not.</para>
        /// <para>When to use: By <see cref="Write"/>.</para>
        /// <para>Expected outcome: True after a launch that produced a step.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public bool Launched { get; private set; }

        /// <summary>The reasons for the commands that were refused.</summary>
        /// <remarks>
        /// <para>Purpose: The model reads them in its next prompt.</para>
        /// <para>When to use: After <c>Run</c>.</para>
        /// <para>Expected outcome: One text for each refusal, in command order.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public List<string> Reasons { get; } = [];

        /// <summary>The orders that starting or ending operations produce for the units.</summary>
        /// <remarks>
        /// <para>Purpose: Cancels and launches change what the units are told to do, such as a march or a cancelled order.</para>
        /// <para>When to use: By <see cref="Write"/>, which passes them to the operation actions.</para>
        /// <para>Expected outcome: The actions in command order. Cancel, march and defend actions for a unit the reply gave its own order are left out.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public List<OperationAction> Actions { get; } = [];

        /// <summary>The objectives of cancelled operations that belong to the campaign.</summary>
        /// <remarks>
        /// <para>Purpose: The campaign records the turn its lift to that target was cancelled.</para>
        /// <para>When to use: By <see cref="Write"/>, which matches each target against the campaign's target.</para>
        /// <para>Expected outcome: One objective for each cancelled operation with the campaign purpose.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public List<HexCell> CancelledLiftTargets { get; } = [];

        /// <summary>The operations that stand after the commands.</summary>
        /// <remarks>
        /// <para>Purpose: It starts as the stored list, then drops or replaces the cancelled operations and adds a launched one.</para>
        /// <para>When to use: By <see cref="Write"/>, and by the launch checks that count running operations and busy units.</para>
        /// <para>Expected outcome: The seat's operations as they should be stored.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public ImmutableArray<Operation> Operations { get; private set; }

        /// <summary>Resolves the commands in order: every cancel, then the first launch.</summary>
        /// <remarks>
        /// <para>Purpose: Cancels free units before the launch looks for free ones. Only one launch counts, which the reader already limited to one.</para>
        /// <para>When to use: Once, after construction.</para>
        /// <para>Expected outcome: The properties of the resolution hold the result. The workspace is not written, except by a land launch, which sets the campaign target at once.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="commands">The commands as read.</param>
        /// <param name="keptOrders">The units, as written, that the reply gave or cancelled a standing order for.</param>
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

        /// <summary>Resolves one cancel command.</summary>
        /// <remarks>
        /// <para>Purpose: Refuses the campaign, an ID that is not stored or already cancelled in this reply, and an operation that is already returning. Otherwise it asks the operation to cancel, records its replacement and keeps its actions.</para>
        /// <para>When to use: By <c>Run</c>, once for each cancel command.</para>
        /// <para>Expected outcome: Either a reason is added, or the operation is replaced, its actions added and <c>Applied</c> raised.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="id">The operation ID as written.</param>
        /// <param name="keptOrders">The units, as written, that the reply gave or cancelled a standing order for.</param>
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

        /// <summary>Tells whether the reply already ordered the unit of an action.</summary>
        /// <remarks>
        /// <para>Purpose: A cancel's own cancel, march or defend action would overwrite an order the model wrote in the same reply, so it is dropped.</para>
        /// <para>When to use: By <c>ResolveCancel</c>, for each action of a cancelled operation.</para>
        /// <para>Expected outcome: True for a cancel-order, march or defend action whose unit is in the kept set.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="action">The action an operation's cancel produced.</param>
        /// <param name="keptOrders">The units, as written, that the reply gave or cancelled a standing order for.</param>
        private static bool KeptByReply(OperationAction action, IReadOnlySet<string> keptOrders) =>
            action.Kind is OperationActionKind.CancelOrder or OperationActionKind.March or OperationActionKind.Defend && keptOrders.Contains(action.Unit.ToString());

        /// <summary>Resolves a launch that names an offered option letter.</summary>
        /// <remarks>
        /// <para>Purpose: The letter picks a row of the table the prompt showed. A land row sets the campaign target, and any other row must still be free to launch.</para>
        /// <para>When to use: By <c>Run</c> for a launch command with an option.</para>
        /// <para>Expected outcome: A launch with a step, or a refusal that says the option is not listed or no longer available.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="letter">The option letter, upper case.</param>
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

        /// <summary>Resolves a launch that names an objective hex and a method.</summary>
        /// <remarks>
        /// <para>Purpose: Checks the code is on the map and, for sea or air, that it is a known enemy city, that a slot is free, and that an air drop target is empty and unfortified. It then looks for a candidate with the units still free.</para>
        /// <para>When to use: By <c>Run</c> for a launch command with an objective.</para>
        /// <para>Expected outcome: A launch with a step, or a refusal that gives the reason the model reads next turn.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="command">The launch as read.</param>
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

        /// <summary>Turns an offered candidate into a new operation and its first step.</summary>
        /// <remarks>
        /// <para>Purpose: Refuses when another operation of this reply already holds one of the candidate's units or carriers. Otherwise it builds the operation in its muster phase with the next ID and lets it take its first step.</para>
        /// <para>When to use: By <c>ResolveOption</c> and <c>ResolveNamed</c> for a sea or air candidate.</para>
        /// <para>Expected outcome: A launch holding the first step, or a refusal with the given text.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="candidate">The candidate to launch.</param>
        /// <param name="unavailable">The reason to give when a unit is already busy.</param>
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

        /// <summary>Handles a land launch by giving the campaign a new target.</summary>
        /// <remarks>
        /// <para>Purpose: A land objective is no operation. It goes through the same rule as the <c>campaignTarget</c> field, and its refusals are reworded as launch refusals.</para>
        /// <para>When to use: By <c>ResolveOption</c> and <c>ResolveNamed</c> for the land method.</para>
        /// <para>Expected outcome: The workspace takes the new target at once. The result has no step, so nothing counts as applied, and holds the reasons.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="objective">The objective hex.</param>
        /// <param name="label">The code of the objective as the model should read it.</param>
        private Launch LandLaunch(HexCell objective, string label)
        {
            ReplyChoiceResult result = CampaignTargetOverride.ApplyTarget(_workspace.Map, _workspace.State, _workspace.Seat, objective, label, false);
            _workspace.TryApply(_ => result.State);
            const string prefix = "campaignTarget dropped: ";
            return new Launch(null, [.. result.DropReasons.Select(reason => reason.StartsWith(prefix, StringComparison.Ordinal) ? $"operations launch dropped: {reason[prefix.Length..]}" : reason)]);
        }
    }

    /// <summary>The result of resolving one launch command.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the first step of a new operation, or only reasons when the launch was refused or was a land launch.</para>
    /// <para>When to use: Returned by the launch resolution steps of <see cref="Resolution"/>.</para>
    /// <para>Expected outcome: A record with the step, which is null when nothing launched, and the reasons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Step">The first step of the new operation, or null.</param>
    /// <param name="Reasons">The reasons to show the model, empty when none.</param>
    private sealed record Launch(OperationStep? Step, ImmutableArray<string> Reasons)
    {
        /// <summary>Makes a launch result that refuses with one reason.</summary>
        /// <remarks>
        /// <para>Purpose: Saves each refusal site from spelling out an empty step and a one-item list.</para>
        /// <para>When to use: Whenever a launch command cannot be carried out.</para>
        /// <para>Expected outcome: A result with no step and the reason.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="reason">The reason the model reads next turn.</param>
        public static Launch Refused(string reason) => new(null, [reason]);
    }
}
