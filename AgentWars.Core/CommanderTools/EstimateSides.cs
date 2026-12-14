using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.CommanderTools;

/// <summary>The units a call names for one side.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>CombatSideArgs</c>: unit IDs, assumed units, or both.</para>
/// <para>When to use: By the combat estimate.</para>
/// <para>Expected outcome: An immutable value. An empty list means the call named none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Units">The unit IDs.</param>
/// <param name="Assumed">The assumed units, each a type name and a count.</param>
internal sealed record SideArgs(ImmutableArray<string> Units, ImmutableArray<(string Type, int Count)> Assumed)
{
    /// <summary>Reads one side of a call.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>normalizeCombatSideArgs</c>. Entries of the wrong shape are dropped, and a count is cut down to a whole number of at least 0.</para>
    /// <para>When to use: For the <c>attackers</c> and <c>defenders</c> arguments.</para>
    /// <para>Expected outcome: The side, or null when the argument is not an object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The argument.</param>
    public static SideArgs? Read(JsonNode? raw)
    {
        if (raw is not JsonObject side)
        {
            return null;
        }

        ImmutableArray<string> units = side["units"] is JsonArray ids ? [.. ids.OfType<JsonValue>().Where(value => value.GetValueKind() == JsonValueKind.String).Select(value => value.GetValue<string>())] : [];
        ImmutableArray<(string Type, int Count)> assumed = side["assumed"] is JsonArray entries ? [.. entries.SelectMany(AssumedEntry)] : [];
        return new SideArgs(units, assumed);
    }

    /// <summary>Reads one assumed entry.</summary>
    /// <remarks>
    /// <para>Purpose: An entry needs a text type and a count that is a finite number or numeric text.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: Zero or one entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The entry.</param>
    private static IEnumerable<(string Type, int Count)> AssumedEntry(JsonNode? entry)
    {
        if (entry is not JsonObject fields || fields["type"] is not JsonValue { } type || type.GetValueKind() != JsonValueKind.String)
        {
            yield break;
        }

        double count = fields["count"] is JsonValue { } value
            ? value.GetValueKind() switch
            {
                JsonValueKind.Number => value.GetValue<double>(),
                JsonValueKind.String => ParseText(value.GetValue<string>()),
                _ => double.NaN,
            }
            : double.NaN;
        if (double.IsFinite(count))
        {
            yield return (type.GetValue<string>(), (int)Math.Min(int.MaxValue, Math.Max(0, Math.Floor(count))));
        }
    }

    /// <summary>Reads numeric text the way JavaScript's <c>Number</c> does.</summary>
    /// <remarks>
    /// <para>Purpose: Blank text is 0, and text that is not a number is NaN.</para>
    /// <para>When to use: For a count given as text.</para>
    /// <para>Expected outcome: The number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static double ParseText(string text)
    {
        string trimmed = text.Trim();
        return trimmed.Length == 0 ? 0 : double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? number : double.NaN;
    }
}

/// <summary>One built side of an estimate.</summary>
/// <remarks>
/// <para>Purpose: Holds the units that fight, the rows of the summary, or an error.</para>
/// <para>When to use: By the combat estimate.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Combat">The units that roll.</param>
/// <param name="Summary">The rows of the answer's summary.</param>
/// <param name="Error">The error text, or null.</param>
/// <param name="Automatic">True when the call named no defenders and the hex's own units defend.</param>
internal sealed record EstimateSide(ImmutableArray<EstimateUnit> Combat, JsonArray Summary, string? Error, bool Automatic)
{
    /// <summary>Makes a side that failed.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the reference's error text.</para>
    /// <para>When to use: When a unit cannot be found or reach.</para>
    /// <para>Expected outcome: A side with no units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The error text.</param>
    public static EstimateSide Failed(string message) => new([], [], message, false);
}

/// <summary>Builds the two sides of a combat estimate.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>combatEstimationSides.ts</c>.</para>
/// <para>When to use: By the combat estimate.</para>
/// <para>Expected outcome: Units with their bonuses, penalties and cover, and the summary rows.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class EstimateSides
{
    /// <summary>The ID prefix of a defender that the call names by type and count instead of by unit.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each assumed defender a distinct ID that cannot clash with a real unit's.</para>
    /// <para>When to use: When assumed defenders are built; a running index is added to the prefix.</para>
    /// <para>Expected outcome: The text <c>assumed-defender-</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string AssumedDefenderPrefix = "assumed-defender-";

    /// <summary>Builds the attackers.</summary>
    /// <remarks>
    /// <para>Purpose: Real attackers must exist, and in a ranged call must reach the target. Assumed attackers stand on the target hex.</para>
    /// <para>When to use: Once for each call.</para>
    /// <para>Expected outcome: The side, or an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The attackers of the call.</param>
    /// <param name="field">The field of the call.</param>
    public static EstimateSide Attackers(SideArgs raw, EstimateField field)
    {
        ArgumentNullException.ThrowIfNull(raw);
        ArgumentNullException.ThrowIfNull(field);
        GameLog.Debug("Building the attackers of an estimate");
        if (!raw.Units.IsEmpty)
        {
            return RealAttackers(raw.Units, field);
        }

        int index = 0;
        ImmutableArray<EstimateUnit> combat = [.. raw.Assumed.SelectMany(entry => Enumerable.Range(0, entry.Count).Select(_ => Assumed($"assumed-attacker-{index++}", entry.Type, field)))
            .Select(unit => unit with { WeatherPenalty = field.AttackPenalty(unit) }).Select(unit => unit with { Cover = field.CoverAgainst(unit) })];
        return new EstimateSide(combat, new JsonArray([.. combat.Select(unit => (JsonNode)new JsonObject { ["unitId"] = unit.Id, ["type"] = unit.TypeName, ["attackValue"] = unit.AttackThreshold() })]), null, false);
    }

    /// <summary>Builds the defenders.</summary>
    /// <remarks>
    /// <para>Purpose: Named defenders and assumed ones stand on the target hex. With none named, the units on the hex that the seat does not own defend.</para>
    /// <para>When to use: Once for each call.</para>
    /// <para>Expected outcome: The side, or an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The defenders of the call, or null.</param>
    /// <param name="field">The field of the call.</param>
    public static EstimateSide Defenders(SideArgs? raw, EstimateField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        GameLog.Debug("Building the defenders of an estimate");
        if (raw is { Units.IsEmpty: false })
        {
            List<EstimateUnit> named = [];
            foreach (string id in raw.Units)
            {
                (EstimateUnit? unit, string? error) = field.Find(id);
                if (unit is null)
                {
                    return EstimateSide.Failed(error ?? string.Empty);
                }

                named.Add(AtTarget(unit with { Cell = field.Target }, field));
            }

            return DefenderSide([.. named], false);
        }

        if (raw is { Assumed.IsEmpty: false })
        {
            int index = 0;
            return DefenderSide([.. raw.Assumed.SelectMany(entry => Enumerable.Range(0, entry.Count).Select(_ => Assumed(AssumedDefenderPrefix + index++.ToString(CultureInfo.InvariantCulture), entry.Type, field)))], false);
        }

        (ImmutableArray<EstimateUnit> fighting, ImmutableArray<EstimateUnit> sittingOut) = field.UnitsAtTarget();
        ImmutableArray<EstimateUnit> defending = [.. fighting.Where(unit => unit.Owner?.Seat != field.Workspace.Seat).Select(unit => AtTarget(unit, field))];
        string[] excluded = [.. sittingOut.Where(unit => unit.Owner?.Seat != field.Workspace.Seat).Select(unit => unit.Id)];
        if (excluded.Length > 0)
        {
            field.Warnings.Add($"Excluded units that sit out {field.EngagementName} combat: {string.Join(", ", excluded)}");
        }

        return DefenderSide(defending, true);
    }

    /// <summary>Builds attackers that the call names by ID.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildRealAttackers</c>. A ranged call drops attackers out of reach and warns, and fails when none can reach.</para>
    /// <para>When to use: By <see cref="Attackers"/>.</para>
    /// <para>Expected outcome: The side, or an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ids">The unit IDs.</param>
    /// <param name="field">The field of the call.</param>
    private static EstimateSide RealAttackers(ImmutableArray<string> ids, EstimateField field)
    {
        List<EstimateUnit> combat = [];
        foreach (string id in ids)
        {
            (EstimateUnit? unit, string? error) = field.Find(id);
            if (unit is null)
            {
                return EstimateSide.Failed(error ?? string.Empty);
            }

            combat.Add(unit);
        }

        ImmutableArray<EstimateUnit> usable = [.. (field.Ranged ? combat.Where(unit => field.CanFire(unit.Type, unit.Cell)) : combat)
            .Select(unit => field.WithBonuses(unit, field.Ranged ? unit.Cell : field.Target))
            .Select(unit => unit with { WeatherPenalty = field.AttackPenalty(unit) })
            .Select(unit => unit with { Cover = field.CoverAgainst(unit) })];
        if (usable.IsEmpty)
        {
            EstimateUnit first = combat[0];
            int? distance = HexRange.Distance(first.Cell, field.Target);
            string reach = distance is { } hops ? $"distance {hops}" : "an unmeasurable distance";
            return EstimateSide.Failed($"Attacker {first.Id} ({EstimateField.DescribeReach(first.Type)}) cannot reach target hex at {reach}");
        }

        HashSet<string> usableIds = [.. usable.Select(unit => unit.Id)];
        string[] excluded = [.. combat.Where(unit => !usableIds.Contains(unit.Id)).Select(unit => unit.Id)];
        if (excluded.Length > 0)
        {
            field.Warnings.Add($"Excluded out-of-range attackers: {string.Join(", ", excluded)}");
        }

        return new EstimateSide(usable, new JsonArray([.. usable.Select(unit => (JsonNode)AttackerRow(unit, field))]), null, false);
    }

    /// <summary>Writes the summary row of a real attacker.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the field order of the reference: ID, type, value, bonuses and position.</para>
    /// <para>When to use: By <see cref="RealAttackers"/>.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The attacker.</param>
    /// <param name="field">The field of the call.</param>
    private static JsonObject AttackerRow(EstimateUnit unit, EstimateField field)
    {
        var row = new JsonObject { ["unitId"] = unit.Id, ["type"] = unit.TypeName, ["attackValue"] = unit.AttackThreshold() };
        AddBonuses(row, unit);
        row["position"] = field.Workspace.View.Codes.Code(unit.Cell);
        return row;
    }

    /// <summary>Writes the origin and tech fields of a summary row.</summary>
    /// <remarks>
    /// <para>Purpose: A row shows a bonus only when it is above 0.</para>
    /// <para>When to use: For attacker and defender rows.</para>
    /// <para>Expected outcome: <c>originBonus</c> and <c>techBonus</c> when they apply.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="unit">The unit.</param>
    private static void AddBonuses(JsonObject row, EstimateUnit unit)
    {
        if (unit.OriginBonus > 0)
        {
            row["originBonus"] = unit.OriginBonus;
        }

        if (unit.TechAttack != 0 || unit.TechDefense != 0)
        {
            row["techBonus"] = new JsonObject { ["attack"] = unit.TechAttack, ["defense"] = unit.TechDefense };
        }
    }

    /// <summary>Makes an assumed unit.</summary>
    /// <remarks>
    /// <para>Purpose: An assumed unit stands on the target hex, has no owner and no birth place.</para>
    /// <para>When to use: For assumed attackers and defenders.</para>
    /// <para>Expected outcome: The unit. An unknown type name rolls as infantry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The assumed ID.</param>
    /// <param name="typeName">The type as the call names it.</param>
    /// <param name="field">The field of the call.</param>
    private static EstimateUnit Assumed(string id, string typeName, EstimateField field)
    {
        UnitType? known = Enum.GetValues<UnitType>().Cast<UnitType?>().FirstOrDefault(candidate => candidate is { } named && string.Equals(named.ToString().ToLowerInvariant(), typeName, StringComparison.Ordinal));
        return new EstimateUnit(id, typeName, known ?? UnitType.Infantry, null, field.Target, []);
    }

    /// <summary>Puts a defender's bonuses on it for the target hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>atTarget</c>: the origin bonus is read for the target hex.</para>
    /// <para>When to use: For real defenders.</para>
    /// <para>Expected outcome: The unit with its bonuses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The defender.</param>
    /// <param name="field">The field of the call.</param>
    private static EstimateUnit AtTarget(EstimateUnit unit, EstimateField field) => field.WithBonuses(unit, field.Target);

    /// <summary>Writes the summary of a defending side.</summary>
    /// <remarks>
    /// <para>Purpose: One row for each defender, with its defense value.</para>
    /// <para>When to use: By <see cref="Defenders"/>.</para>
    /// <para>Expected outcome: The side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="combat">The defenders.</param>
    /// <param name="automatic">True when the hex's own units defend.</param>
    private static EstimateSide DefenderSide(ImmutableArray<EstimateUnit> combat, bool automatic)
    {
        JsonArray summary = new([.. combat.Select(unit =>
        {
            var row = new JsonObject { ["unitId"] = unit.Id, ["type"] = unit.TypeName, ["defenseValue"] = unit.DefenseThreshold() };
            AddBonuses(row, unit);
            return (JsonNode)row;
        })]);
        return new EstimateSide(combat, summary, null, automatic);
    }
}
