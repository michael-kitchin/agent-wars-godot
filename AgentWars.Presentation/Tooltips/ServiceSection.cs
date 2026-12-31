using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Service;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Tooltips;

/// <summary>Writes the Service section of a unit tip.</summary>
/// <remarks>
/// <para>Purpose: Shows what a unit has done, with no row that says zero.</para>
/// <para>When to use: For a unit whose record the viewer may read.</para>
/// <para>Expected outcome: The heading and the rows, or nothing for a missile.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for null facts.</para>
/// </remarks>
public static class ServiceSection
{
    // A no-break space: the tip wraps between parts, never inside "34 city cells destroyed" or a city's name.
    private const char Joint = '\u00A0';

    /// <summary>The honors a row names before it counts the rest.</summary>
    private const int HonorsShown = 3;

    /// <summary>Writes the section.</summary>
    /// <param name="facts">The unit's facts.</param>
    /// <returns>The lines, heading first, or empty.</returns>
    public static ImmutableArray<ImmutableArray<TipRun>> Lines(ServiceFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (facts.Type == UnitType.Missile)
        {
            return [];
        }

        ImmutableArray<ImmutableArray<TipRun>>.Builder lines = ImmutableArray.CreateBuilder<ImmutableArray<TipRun>>();
        lines.Add([new TipRun("Service:", TipRunStyle.Bold)]);
        lines.Add(Rank(facts));
        Add(lines, "Benefit", Benefits(facts));
        ServiceRecord record = facts.Record;
        Add(lines, "Record", List([
            Count(record.Fights, "fight", "fights"),
            Count(record.Kills, "kill", "kills"),
            facts.Settings.StepLosses ? Count(record.HitsTaken, "hit taken", "hits taken") : null]));
        if (facts.Type is UnitType.Infantry or UnitType.Armor && record.Farthest > 0)
        {
            string place = CityHexNames.NameOf(facts.Map, facts.BirthCell) ?? "home";
            Add(lines, "Farthest", Part($"{Count(record.Farthest, "hex", "hexes")} from {place}"));
        }

        if (facts.Type == UnitType.Infantry && record.Drops > 0)
        {
            Add(lines, "Drops", record.Drops.ToString(CultureInfo.InvariantCulture));
        }

        if (facts.Type == UnitType.Naval)
        {
            Add(lines, "Sealift", Count(record.UnitsLanded, "unit landed", "units landed"));
        }

        if (facts.Type == UnitType.Air && record.Sorties > 0)
        {
            Add(lines, "Sorties", List([record.Sorties.ToString(CultureInfo.InvariantCulture), Count(record.CityCellsDestroyed, "city cell destroyed", "city cells destroyed")]));
        }

        Add(lines, "Hired", Hired(facts));
        if (facts.Type is UnitType.Infantry or UnitType.Armor or UnitType.Air)
        {
            Add(lines, "Honors", Honors(facts));
        }

        return lines.ToImmutable();
    }

    /// <summary>Adds a row when it has something to say.</summary>
    private static void Add(ImmutableArray<ImmutableArray<TipRun>>.Builder lines, string label, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            lines.Add(HexTooltipLine.Labeled(label, value));
        }
    }

    /// <summary>Holds the words of one part together.</summary>
    private static string Part(string text) => text.Replace(' ', Joint);

    /// <summary>Writes a count with its noun, or nothing for zero.</summary>
    private static string? Count(int count, string one, string many) =>
        count <= 0 ? null : Part(string.Create(CultureInfo.InvariantCulture, $"{count} {(count == 1 ? one : many)}"));

    /// <summary>Joins the parts that say something with commas.</summary>
    private static string List(IEnumerable<string?> parts) => string.Join(", ", parts.Where(part => part is not null));

    /// <summary>Writes the rank and the time served.</summary>
    private static ImmutableArray<TipRun> Rank(ServiceFacts facts)
    {
        string word = Part(ServiceRanks.Word(ServiceRanks.Of(facts.Record.FightsUnderFire)));
        bool months = facts.Map.Profile.IsGlobal;
        string? time = Count(facts.TurnsServed, months ? "month" : "week", months ? "months" : "weeks");
        return HexTooltipLine.Labeled("Rank", time is null ? word : $"{word} · {time}");
    }

    /// <summary>Writes what the rank gives in this match.</summary>
    private static string Benefits(ServiceFacts facts)
    {
        bool weather = RankBenefits.IgnoresWeather(facts.Settings, facts.Type, facts.Record) && RankBenefits.WeatherCanTakeSteps(facts.Settings);
        bool repair = RankBenefits.HalvesRepair(facts.Settings, facts.Type, facts.Record);
        return List([
            weather ? Part("No weather losses") : null,
            repair ? Part(weather ? "half-price repair" : "Half-price repair") : null]);
    }

    /// <summary>Writes how the unit was hired and how many sides it has served.</summary>
    private static string? Hired(ServiceFacts facts)
    {
        ServiceRecord record = facts.Record;
        if (!facts.IsMercenary && record.Hire == HireOrigin.None)
        {
            return null;
        }

        string? place = CityHexNames.NameOf(facts.Map, facts.BirthCell);
        string how = record.Hire switch
        {
            HireOrigin.Raised => place is null ? "Raised" : $"Raised at {place}",
            HireOrigin.HiredFromNeutral => "Hired from Neutral",

            // A mercenary from a match file written before records were kept: how it was hired is unknown, and "Hired: Hired" would say nothing.
            _ => "Mercenary",
        };
        int sides = record.SidesServed(facts.Owner);
        return List([Part(how), sides > 1 ? Part(string.Create(CultureInfo.InvariantCulture, $"served {sides} sides")) : null]);
    }

    /// <summary>Names the newest honors and counts the rest.</summary>
    private static string Honors(ServiceFacts facts)
    {
        string[] names = [.. facts.Record.Honors.Select(cell => CityHexNames.NameOf(facts.Map, cell)).OfType<string>().Select(Part)];
        string shown = string.Join(", ", names.Take(HonorsShown));
        return names.Length > HonorsShown ? string.Create(CultureInfo.InvariantCulture, $"{shown}{Joint}+{names.Length - HonorsShown}") : shown;
    }
}
