using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Operations;

/// <summary>Writes the Active Operations section and its Operation Options table.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>briefingSectionsOperations.ts</c>: the campaign bullet, one bullet for each operation of the seat by method and phase, the note about last turn's refusal and the table of the operations the seat may launch.</para>
/// <para>When to use: Once for each briefing of a seat with orders on.</para>
/// <para>Expected outcome: The section text with a first level heading, or an empty text when there is nothing to say.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OperationsSection
{
    private const string LeaveAlone = "Give the units and ships named in these operations no orders unless you mean to take them out. A standing order takes out a unit that is not aboard, or a ship. A unit aboard one of their ships or air units takes no order.";

    /// <summary>Writes the table of operations that the seat may launch.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildOperationOptionsSection</c>: one lettered row for each of up to five candidates.</para>
    /// <para>When to use: By the briefing, with the candidates that the seat is offered.</para>
    /// <para>Expected outcome: The sub-section, or an empty text when there is no candidate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="candidates">The candidates in the order offered.</param>
    public static string OptionsSection(CommanderView view, IReadOnlyList<OperationCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(candidates);
        List<OperationCandidate> listed = [.. candidates.Take(OperationRules.OptionLetters.Length)];
        if (listed.Count == 0)
        {
            return string.Empty;
        }

        Owner own = Owner.Of(view.Seat);
        MatchUnit[] mine = [.. view.State.Units.Where(unit => unit.Owner == own)];
        int ground = mine.Count(unit => LiftRules.IsGround(unit.Type));
        int naval = mine.Count(unit => unit.Type == UnitType.Naval);
        int air = mine.Count(unit => unit.Type == UnitType.Air);
        IEnumerable<IReadOnlyList<object?>> rows = listed.Select((candidate, index) => OptionRow(view, candidate, OperationRules.OptionLetters[index], ground, naval, air));
        return $"{HeadingText.Sub(SectionHeadings.OperationOptions)}\n\n{string.Join('\n', MarkdownTables.Lines(["Option", "Objective", "Method", "Plan", "Impact", "Cost", "Risk"], [.. rows], ["—", "—", "—", "—", "—", "—", "—"]))}";
    }

    /// <summary>Writes the section.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the reference's order: the heading, last turn's note, the bullets, the warning about ordering involved units and the options table.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The section text, or an empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="operations">The operations of the seat.</param>
    /// <param name="options">The Operation Options sub-section, or an empty text.</param>
    /// <param name="note">The note about last turn, or an empty text.</param>
    /// <param name="plan">The campaign plan, or null.</param>
    public static string Build(CommanderView view, ImmutableArray<Operation> operations, string options, string note, CampaignPlan? plan)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(note);
        string? liftId = plan is null ? null : operations
            .Where(operation => operation.PurposeOrRaid == OperationPurpose.Campaign && operation.Objective == plan.Objective.Target)
            .Select(operation => operation.Id)
            .Order(StringComparer.Ordinal)
            .FirstOrDefault();
        string? campaign = plan is null ? null : CampaignBullet(view, plan, liftId);
        if (operations.IsEmpty && options.Length == 0 && note.Length == 0 && campaign is null)
        {
            return string.Empty;
        }

        List<Operation> ordered = [.. operations.OrderBy(operation => operation.Id, StringComparer.Ordinal)];
        List<string> bullets = [];
        if (campaign is not null)
        {
            bullets.Add(campaign);
        }

        bullets.AddRange(ordered.Select(operation => OperationBullet(view, operation)));
        string text = HeadingText.TopLevel(SectionHeadings.Operations);
        if (note.Length > 0)
        {
            text += $"\n\n- Last turn: {note}";
        }

        if (bullets.Count > 0)
        {
            text += $"\n\n{string.Join('\n', bullets)}";
        }

        if (ordered.Count > 0)
        {
            text += $"\n\n{LeaveAlone}";
        }

        return options.Length > 0 ? $"{text}\n\n{options}" : text;
    }

    private static string Noun(int count, string singular) => count == 1 ? singular : singular + "s";

    private static string Format(int number) => number.ToString(CultureInfo.InvariantCulture);

    private static string Ids(IEnumerable<UnitId> ids, string separator) => string.Join(separator, ids.Select(Storage.StoredText.Of));

    private static string CityText(CommanderView view, HexCell objective)
    {
        int urban = view.State.Infrastructure.GetValueOrDefault(objective).UrbanCells;
        return $"an enemy city with {Format(urban)} {Noun(urban, "city cell")}";
    }

    private static ImmutableArray<UnitId> CargoAboard(CommanderView view, Operation operation)
    {
        Dictionary<UnitId, UnitId?> carrierByUnit = view.State.Units.ToDictionary(unit => unit.Id, unit => unit.Carrier);
        return [.. operation.Units.Where(unit => carrierByUnit.GetValueOrDefault(unit) is { } carrier && operation.Carriers.Contains(carrier))];
    }

    private static string OperationBullet(CommanderView view, Operation operation)
    {
        if (operation.Method == OperationMethod.Air)
        {
            return AirBullet(view, operation);
        }

        string objective = view.Codes.Code(operation.Objective);
        string muster = view.Codes.Code(operation.Muster);
        string city = CityText(view, operation.Objective);
        string units = Ids(operation.Units, ", ");
        string ships = Ids(operation.Carriers, ", ");
        bool lift = operation.PurposeOrRaid == OperationPurpose.Campaign;
        string bySea = lift ? "campaign lift by sea" : "by sea";
        string id = operation.Id;
        switch (operation.Phase)
        {
            case OperationPhase.Muster:
                int ground = view.State.Units.Count(unit => unit.Cell == operation.Muster && operation.Units.Contains(unit.Id));
                int shipCount = view.State.Units.Count(unit => unit.Cell == operation.Muster && operation.Carriers.Contains(unit.Id));
                return $"- {id}: {bySea} to {objective}, {city}. Mustering at {muster}: {Format(ground)} of {Format(operation.Units.Length)} {Noun(operation.Units.Length, "ground unit")} and {Format(shipCount)} of {Format(operation.Carriers.Length)} {Noun(operation.Carriers.Length, "ship")} are there. Units: {units}. Ships: {ships}.";
            case OperationPhase.Transit:
                string landing = operation.Landing is { } cell ? view.Codes.Code(cell) : "an unknown landing";
                ImmutableArray<UnitId> cargo = CargoAboard(view, operation);
                string aboard = cargo.IsEmpty ? "with 0 ground units aboard" : $"with {Format(cargo.Length)} {Noun(cargo.Length, "ground unit")} aboard: {Ids(cargo, ", ")}";
                return $"- {id}: {bySea} to {objective}, {city}. At sea, heading for {landing}, {aboard}. Ships: {ships}.";
            case OperationPhase.Assault:
                return $"- {id}: {bySea} to {objective}, {city}. Landed. {Format(operation.Units.Length)} {Noun(operation.Units.Length, "ground unit")} {(operation.Units.Length == 1 ? "is" : "are")} marching on it: {units}.";
            default:
                ImmutableArray<UnitId> back = CargoAboard(view, operation);
                string withCargo = back.IsEmpty ? string.Empty : $" with {Ids(back, ", ")} aboard";
                return $"- {id}: {(lift ? "campaign lift turned back" : "turned back")} from {objective}. Returning to {muster}{withCargo}. Units: {units}. Ships: {ships}.";
        }
    }

    private static string AirBullet(CommanderView view, Operation operation)
    {
        string objective = view.Codes.Code(operation.Objective);
        string muster = view.Codes.Code(operation.Muster);
        string city = CityText(view, operation.Objective);
        string infantry = Ids(operation.Units, " and ");
        bool several = operation.Units.Length > 1;
        string carrierId = operation.Carriers.IsEmpty ? string.Empty : Storage.StoredText.Of(operation.Carriers[0]);
        string id = operation.Id;
        switch (operation.Phase)
        {
            case OperationPhase.Muster:
                return $"- {id}: by air to {objective}, {city}. {infantry} {(several ? "are" : "is")} marching to {muster} to board {carrierId}.";
            case OperationPhase.Transit:
                MatchUnit? carrier = view.State.Units.FirstOrDefault(unit => !operation.Carriers.IsEmpty && unit.Id == operation.Carriers[0]);
                string landing = operation.Landing is { } cell ? view.Codes.Code(cell) : "an unknown landing";
                bool onLanding = carrier is not null && operation.Landing is { } landingCell && carrier.Cell == landingCell;
                string step = onLanding ? $"drops {(several ? "them" : "it")} this turn" : $"ferries to {landing} this turn";
                return $"- {id}: by air to {objective}, {city}. {infantry} {(several ? "are" : "is")} aboard {carrierId}, which {step}.";
            case OperationPhase.Assault:
                return $"- {id}: by air to {objective}. {infantry} {(several ? "have landed and hold" : "has landed and holds")} it until control passes to you.";
            default:
                return $"- {id}: by air, turned back from {objective}. {infantry} {(several ? "are" : "is")} with {carrierId}.";
        }
    }

    private static string? CampaignBullet(CommanderView view, CampaignPlan plan, string? liftId)
    {
        Campaigns.Campaign objective = plan.Objective;
        string target = view.Codes.Code(objective.Target);
        string city = CityText(view, objective.Target);
        if (objective.ApproachOrLand == CampaignApproach.Sea)
        {
            string lift = liftId is null ? "Waiting for a campaign lift: enough ground units at a port and ships to carry them." : $"Campaign lift {liftId} is carrying the force.";
            return $"- {OperationIds.Campaign}: by sea to {target}, {city}. {lift}";
        }

        if (objective is { Phase: CampaignPhase.Assemble, Staging: { } staging })
        {
            return string.Create(CultureInfo.InvariantCulture, $"- {OperationIds.Campaign}: by land to {target}, {city}. Assembling at {view.Codes.Code(staging)}: {plan.MassedCount} of {plan.Threshold} ground units {(plan.MassedCount == 1 ? "is" : "are")} within {CampaignRules.MassRadius} hexes.");
        }

        return $"- {OperationIds.Campaign}: by land to {target}, {city}. Assaulting.";
    }

    private static string OfTotal(int count, int total, string singular) => count == 1 && total == 1 ? $"1 {singular}" : $"{Format(count)} of {Format(total)} {Noun(total, singular)}";

    private static IReadOnlyList<object?> OptionRow(CommanderView view, OperationCandidate candidate, string letter, int groundTotal, int navalTotal, int airTotal)
    {
        int units = candidate.Units.Length;
        int ships = candidate.Carriers.Length;
        string objective = view.Codes.Code(candidate.Objective);
        string muster = view.Codes.Code(candidate.Muster);
        string landing = view.Codes.Code(candidate.Landing);
        bool isLand = candidate.Method == OperationChoiceMethod.Land;
        string plan;
        string cost;
        if (isLand)
        {
            plan = candidate.Muster == candidate.Objective ? $"the campaign turns to {objective}; ground units march on it directly" : $"the campaign turns to {objective}; ground units assemble at {muster} and march on it";
            cost = $"your campaign units, about {Format(candidate.EtaTurns)} turns' march";
        }
        else if (candidate.Method == OperationChoiceMethod.Air)
        {
            string carrier = ships == 0 ? string.Empty : Storage.StoredText.Of(candidate.Carriers[0]);
            string them = units == 1 ? "it" : "them";
            string carries = candidate.Landing == candidate.Muster ? $"carries {them}" : $"ferries {them} to {landing}";
            plan = $"{Format(units)} infantry {Noun(units, "unit")} {(units == 1 ? "musters" : "muster")} at {muster}; {carrier} {carries}; drops on {objective}";
            cost = $"{OfTotal(units, groundTotal, "ground unit")}, {OfTotal(ships, airTotal, "air unit")}, about {Format(candidate.EtaTurns)} {Noun(candidate.EtaTurns, "turn")}";
        }
        else
        {
            plan = $"{Format(units)} {Noun(units, "ground unit")} muster at {muster}; {Format(ships)} {Noun(ships, "ship")} sail to {landing}; assault {objective}";
            cost = $"{OfTotal(units, groundTotal, "ground unit")}, {OfTotal(ships, navalTotal, "ship")}, about {Format(candidate.EtaTurns)} {Noun(candidate.EtaTurns, "turn")}";
        }

        string impact = $"{Format(candidate.UrbanCells)} {Noun(candidate.UrbanCells, "city cell")}{(candidate.InEnemyHome ? ", in an enemy home region" : string.Empty)}";
        string risk = $"{Format(candidate.Defenders)} {Noun(candidate.Defenders, "enemy unit")} within {Format(LiftRules.ObjectiveClearRadius)} hexes; {Format(candidate.Reinforcers)} more can reach it in {Format(candidate.EtaTurns)} {Noun(candidate.EtaTurns, "turn")}";
        string fortified = candidate.KnownFortifiedCount > 0 ? $"; {Format(candidate.KnownFortifiedCount)} {Noun(candidate.KnownFortifiedCount, "fortified cell")}" : string.Empty;
        return [letter, objective, candidate.Method.ToString().ToLowerInvariant(), plan, impact, cost, risk + fortified];
    }
}
