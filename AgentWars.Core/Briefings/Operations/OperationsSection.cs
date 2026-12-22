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
    /// <summary>The warning that follows the operation bullets.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander not to give orders to units and ships that an operation already moves, since a standing order would take them out of it.</para>
    /// <para>When to use: By <see cref="Build"/>, when at least one operation bullet is listed.</para>
    /// <para>Expected outcome: A fixed paragraph of text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Gives a noun its singular or plural form for a count.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the bullets and table cells grammatical by adding an s to every count except one.</para>
    /// <para>When to use: Wherever a count sits beside a noun in the section.</para>
    /// <para>Expected outcome: The singular word for a count of one, otherwise the word with an s.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The number of things.</param>
    /// <param name="singular">The noun in its singular form.</param>
    private static string Noun(int count, string singular) => count == 1 ? singular : singular + "s";

    /// <summary>Writes a number as text that does not depend on the machine's culture.</summary>
    /// <remarks>
    /// <para>Purpose: The text goes to a model, so the digits must be the same on every machine.</para>
    /// <para>When to use: For every count and turn estimate placed in a bullet or table cell.</para>
    /// <para>Expected outcome: The number in invariant culture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The number to write.</param>
    private static string Format(int number) => number.ToString(CultureInfo.InvariantCulture);

    /// <summary>Joins unit IDs into one text.</summary>
    /// <remarks>
    /// <para>Purpose: Names the units and ships of an operation in the order the operation lists them.</para>
    /// <para>When to use: When a bullet lists units, ships or cargo.</para>
    /// <para>Expected outcome: The stored text of each ID, joined by the separator.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ids">The unit IDs to name.</param>
    /// <param name="separator">The text between two IDs.</param>
    private static string Ids(IEnumerable<UnitId> ids, string separator) => string.Join(separator, ids.Select(Storage.StoredText.Of));

    /// <summary>Describes the objective as an enemy city of a known size.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every operation bullet the same phrase for what the objective is worth.</para>
    /// <para>When to use: By the operation, air and campaign bullets.</para>
    /// <para>Expected outcome: A phrase such as "an enemy city with 2 city cells", using the city cell count of the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="objective">The objective hex.</param>
    private static string CityText(CommanderView view, HexCell objective)
    {
        int urban = view.State.Infrastructure.GetValueOrDefault(objective).UrbanCells;
        return $"an enemy city with {Format(urban)} {Noun(urban, "city cell")}";
    }

    /// <summary>Finds the units of an operation that sit on one of its carriers.</summary>
    /// <remarks>
    /// <para>Purpose: A bullet in transit or turned back has to say who is aboard, which the operation itself does not record.</para>
    /// <para>When to use: By <see cref="OperationBullet"/> for the transit and turned back phases.</para>
    /// <para>Expected outcome: The operation's units whose carrier is one of the operation's carriers, in the operation's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="operation">The operation to check.</param>
    private static ImmutableArray<UnitId> CargoAboard(CommanderView view, Operation operation)
    {
        Dictionary<UnitId, UnitId?> carrierByUnit = view.State.Units.ToDictionary(unit => unit.Id, unit => unit.Carrier);
        return [.. operation.Units.Where(unit => carrierByUnit.GetValueOrDefault(unit) is { } carrier && operation.Carriers.Contains(carrier))];
    }

    /// <summary>Writes the bullet for one operation.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander where an operation stands: how many units and ships have mustered, what is aboard at sea, who is marching after the landing, or what is coming back.</para>
    /// <para>When to use: By <see cref="Build"/> for each operation, sorted by ID. Air operations go to <see cref="AirBullet"/>.</para>
    /// <para>Expected outcome: One line that starts with a dash and the operation ID, worded for the operation's phase and for a campaign lift or a plain sea operation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="operation">The operation to describe.</param>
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

    /// <summary>Writes the bullet for one air operation.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander how infantry reach an objective by air: marching to board, aboard and about to ferry or drop, holding the hex after landing, or turned back.</para>
    /// <para>When to use: By <see cref="OperationBullet"/> when the operation's method is air.</para>
    /// <para>Expected outcome: One line that starts with a dash and the operation ID, worded for the operation's phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="operation">The air operation to describe.</param>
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

    /// <summary>Writes the bullet for the seat's campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the campaign objective and how it is being pursued: waiting for or using a lift by sea, assembling by land, or assaulting.</para>
    /// <para>When to use: By <see cref="Build"/> when the seat has a campaign plan.</para>
    /// <para>Expected outcome: One line that starts with a dash and the campaign ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="plan">The campaign plan.</param>
    /// <param name="liftId">The ID of the operation that carries the campaign by sea, or null when there is none.</param>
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

    /// <summary>Writes how many of the seat's units an option uses.</summary>
    /// <remarks>
    /// <para>Purpose: The cost cell compares the force an option commits with everything of that kind that the seat owns.</para>
    /// <para>When to use: By <see cref="OptionRow"/> for the ground, ship and air parts of the cost.</para>
    /// <para>Expected outcome: "1 unit" when both numbers are one, otherwise "count of total" with the noun in its plural for the total.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The units the option uses.</param>
    /// <param name="total">The units of that kind that the seat owns.</param>
    /// <param name="singular">The noun in its singular form.</param>
    private static string OfTotal(int count, int total, string singular) => count == 1 && total == 1 ? $"1 {singular}" : $"{Format(count)} of {Format(total)} {Noun(total, singular)}";

    /// <summary>Builds one row of the Operation Options table.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a candidate into the cells a commander reads: the lettered option, objective, method, plan, impact, cost and risk, with a different plan and cost for land, air and sea options.</para>
    /// <para>When to use: By <see cref="OptionsSection"/> for each listed candidate.</para>
    /// <para>Expected outcome: Seven cells in table order, the last one carrying the fortified cell note when the objective has known fortifications.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="candidate">The operation the seat may launch.</param>
    /// <param name="letter">The letter that names the option.</param>
    /// <param name="groundTotal">The ground units the seat owns.</param>
    /// <param name="navalTotal">The ships the seat owns.</param>
    /// <param name="airTotal">The air units the seat owns.</param>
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
        string risk = $"{Format(candidate.Defenders)} {Noun(candidate.Defenders, "enemy unit")} in sight within {Format(LiftRules.ObjectiveClearRadius)} hexes; {Format(candidate.Reinforcers)} more can reach it in {Format(candidate.EtaTurns)} {Noun(candidate.EtaTurns, "turn")}";
        string fortified = candidate.KnownFortifiedCount > 0 ? $"; {Format(candidate.KnownFortifiedCount)} {Noun(candidate.KnownFortifiedCount, "fortified cell")}" : string.Empty;
        return [letter, objective, candidate.Method.ToString().ToLowerInvariant(), plan, impact, cost, risk + fortified];
    }
}
