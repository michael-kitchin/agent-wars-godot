using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Briefings.Operations;
using AgentWars.Core.Logging;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Strength;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Briefing;

/// <summary>The sections of a battle's situation message that follow the briefing.</summary>
/// <remarks>
/// <para>Purpose: Ports the tactical forms of the Air Operations Status and Naval Transport Status sections and of the enemy roster line, which the reference writes from the battle's sub-units.</para>
/// <para>When to use: By <see cref="BattleConsultPrompt"/>, once for each battle consultation.</para>
/// <para>Expected outcome: Each section is the reference's text, or empty when the seat has nothing to list.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BattleSituationSections
{
    /// <summary>Writes the Air Operations Status section of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the seat's aircraft, the infantry aboard each and the count of enemy units it could target.</para>
    /// <para>When to use: When the situation message is written.</para>
    /// <para>Expected outcome: The section, or an empty text when the seat has no aircraft in the battle.</para>
    /// <para>Exceptions: An argument null exception when the view is missing.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    public static string AirOperations(BattleView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        GameLog.Debug("Writing the air operations of {0} in battle {1}", view.Seat, view.Battle.Id);
        ImmutableArray<SubUnit> mine = [.. view.Battle.SubUnits.Where(unit => unit.Owner == view.Own && unit.Type == UnitType.Air)];
        if (mine.IsEmpty)
        {
            return string.Empty;
        }

        int enemyAir = view.Battle.SubUnits.Count(unit => unit.Owner != view.Own && unit.Type == UnitType.Air);
        int targets = view.Battle.SubUnits.Count(unit => unit.Owner != view.Own);
        List<IReadOnlyList<object?>> rows = [.. mine.Select(air => (IReadOnlyList<object?>)[air.Id.ToString(), Code(view, air), Aboard(view, air), targets])];
        return string.Join('\n', [
            HeadingText.TopLevel(SectionHeadings.AirOperationsStatus),
            string.Empty,
            string.Create(CultureInfo.InvariantCulture, $"Air units: yours={mine.Length}, enemy={enemyAir}."),
            string.Empty,
            .. MarkdownTables.Lines(["Unit ID", "Hex", "Aboard", "Enemy Unit Targets"], rows, ["—", "—", "—", "—"]),
        ]);
    }

    /// <summary>Writes the Naval Transport Status section of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the seat's ships, the land sub-units aboard each and the cargo slots used.</para>
    /// <para>When to use: When the situation message is written.</para>
    /// <para>Expected outcome: The section, or an empty text when the seat has no ships in the battle.</para>
    /// <para>Exceptions: An argument null exception when the view is missing.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    public static string Sealift(BattleView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        GameLog.Debug("Writing the naval transport status of {0} in battle {1}", view.Seat, view.Battle.Id);
        ImmutableArray<SubUnit> ships = [.. view.Battle.SubUnits.Where(unit => unit.Owner == view.Own && unit.Type == UnitType.Naval)];
        if (ships.IsEmpty)
        {
            return string.Empty;
        }

        ImmutableArray<SubUnit> land = [.. view.Battle.SubUnits.Where(unit => unit.Owner == view.Own && unit.Type is UnitType.Infantry or UnitType.Armor)];
        List<IReadOnlyList<object?>> rows = [];
        foreach (SubUnit ship in ships)
        {
            ImmutableArray<SubUnit> aboard = [.. land.Where(unit => unit.EmbarkedOn == ship.Id)];
            string ids = aboard.IsEmpty ? "—" : string.Join(", ", aboard.Select(unit => unit.Id.ToString()));
            rows.Add([ship.Id.ToString(), Code(view, ship), ids, string.Create(CultureInfo.InvariantCulture, $"{CargoSlots.SlotsUsed(aboard.Select(unit => unit.Type))}/{CargoSlots.ShipSlots}")]);
        }

        return string.Join('\n', [
            HeadingText.TopLevel(SectionHeadings.NavalTransportStatus),
            string.Empty,
            .. MarkdownTables.Lines(["Unit ID", "Hex", "Aboard", "Capacity Used"], rows, ["—", "—", "—", "—"]),
        ]);
    }

    /// <summary>Writes the enemy roster line of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Names every other side's sub-units by side, then the neutral garrisons, in the order of the battle's list.</para>
    /// <para>When to use: When the situation message is written.</para>
    /// <para>Expected outcome: The reference's line, or its sentence for no enemy in view.</para>
    /// <para>Exceptions: An argument null exception when the view is missing.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    public static string EnemyRoster(BattleView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        MatchSettings settings = view.Context.State.Settings;
        string Strength(SubUnit unit) => settings.StepLosses
            ? string.Create(CultureInfo.InvariantCulture, $", {UnitStrength.HitsLeft(settings, unit.Type, unit.StepsLost)}/{UnitStrength.MaxHits(settings, unit.Type)}")
            : string.Empty;
        string Summary(SubUnit unit) => $"{unit.Id} ({StoredText.Of(unit.Type)}{Strength(unit)}) at {Code(view, unit)}";
        List<(string Name, string Roster)> groups = [];
        foreach (MatchSeat seat in view.Context.State.Seats.Where(seat => seat.Id != view.Seat && seat.IsActive))
        {
            groups.Add((seat.Home.DisplayName, string.Join("; ", view.Battle.SubUnits.Where(unit => unit.Owner == Owner.Of(seat.Id)).Select(Summary))));
        }

        string neutral = string.Join("; ", view.Battle.SubUnits.Where(unit => unit.Owner.Seat is null).Select(Summary));
        if (neutral.Length > 0)
        {
            groups.Add(("Neutral", neutral));
        }

        ImmutableArray<(string Name, string Roster)> present = [.. groups.Where(group => group.Roster.Length > 0)];
        return present.IsEmpty ? Prompts.EnemyRoster.NoneInView : $"Enemy units (currently observed): {string.Join("; ", present.Select(group => $"{group.Name}: {group.Roster}"))}";
    }

    /// <summary>Finds the code of a sub-unit's cell.</summary>
    /// <remarks>
    /// <para>Purpose: Prints the hex code the battle's map shows for the cell that the sub-unit's carrier or own cell holds.</para>
    /// <para>When to use: By the section writers.</para>
    /// <para>Expected outcome: The code, or an empty text for a cell with no code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    /// <param name="unit">The sub-unit.</param>
    private static string Code(BattleView view, SubUnit unit) => view.Area.TryCode(view.Anchor(unit)) ?? string.Empty;

    /// <summary>Lists the infantry aboard an air sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's infantryAboardLabel, sorted by code unit.</para>
    /// <para>When to use: By AirOperations.</para>
    /// <para>Expected outcome: The ids joined with a comma and a space, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the battle.</param>
    /// <param name="air">The air sub-unit.</param>
    private static string Aboard(BattleView view, SubUnit air)
    {
        string[] ids = [.. view.Battle.SubUnits.Where(unit => unit.Type == UnitType.Infantry && unit.EmbarkedOn == air.Id).Select(unit => unit.Id.ToString()).Order(StringComparer.Ordinal)];
        return ids.Length > 0 ? string.Join(", ", ids) : "none";
    }
}
