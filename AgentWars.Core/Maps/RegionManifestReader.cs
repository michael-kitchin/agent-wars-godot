using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Maps;

/// <summary>Reads and checks the manifest of a regional map.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>regionManifestRead</c>, so a damaged or out-of-date pack fails with a message that names the map and the field.</para>
/// <para>When to use: Call <see cref="Read"/> with a manifest zip when loading a region or listing its profile.</para>
/// <para>Expected outcome: A checked <see cref="RegionManifest"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RegionManifestReader
{
    /// <summary>The oldest manifest schema that the port reads.</summary>
    /// <remarks>
    /// <para>Purpose: Older packs lack the economy block.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: <c>1.2.0</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string MinimumSchema = "1.2.0";

    /// <summary>Armor, naval, air and missile costs as multiples of the infantry cost.</summary>
    /// <remarks>
    /// <para>Purpose: The economy block is only valid when its costs follow these ratios.</para>
    /// <para>When to use: By <see cref="CheckEconomy"/>.</para>
    /// <para>Expected outcome: Armor 2, naval 5, air 3 and missile 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly (string Field, int Multiple)[] CostRatios = [("armor_cost", 2), ("naval_cost", 5), ("air_cost", 3), ("missile_cost", 10)];

    /// <summary>Reads a manifest from its zip.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the pack, then checks the document.</para>
    /// <para>When to use: Once for each region that is loaded.</para>
    /// <para>Expected outcome: The checked manifest.</para>
    /// </remarks>
    /// <param name="zipPath">The path of <c>region_manifest.json.zip</c>.</param>
    /// <exception cref="InvalidDataException">The pack is unreadable, out of date or fails a check.</exception>
    public static RegionManifest Read(string zipPath)
    {
        string label = PackPaths.Label(zipPath);
        GameLog.Debug("Reading the region manifest {0}", label);
        return Check(PackReader.Read<RegionManifestJson>(zipPath), label);
    }

    /// <summary>Compares two schema versions number by number.</summary>
    /// <remarks>
    /// <para>Purpose: <c>1.10.0</c> is newer than <c>1.2.0</c>, and a missing part counts as 0. <see cref="Version"/> cannot read every text that the reference accepts.</para>
    /// <para>When to use: By <see cref="Check"/>, and in tests.</para>
    /// <para>Expected outcome: -1, 0 or 1.</para>
    /// </remarks>
    /// <param name="left">The first version text.</param>
    /// <param name="right">The second version text.</param>
    /// <exception cref="FormatException">A part is not a whole number.</exception>
    internal static int CompareSchemaVersions(string left, string right)
    {
        GameLog.Trace("Comparing schema versions {0} and {1}", left, right);
        long[] first = SchemaParts(left);
        long[] second = SchemaParts(right);
        for (int index = 0; index < Math.Max(first.Length, second.Length); index++)
        {
            int difference = (index < first.Length ? first[index] : 0).CompareTo(index < second.Length ? second[index] : 0);
            if (difference != 0)
            {
                return difference;
            }
        }

        return 0;
    }

    /// <summary>Checks a parsed manifest and turns it into its public form.</summary>
    /// <remarks>
    /// <para>Purpose: Applies every check of the reference, plus the port's own: roles, at least two side groups, and no repeated group ID.</para>
    /// <para>When to use: By <see cref="Read"/>, and by tests that build small manifests in code.</para>
    /// <para>Expected outcome: The checked manifest.</para>
    /// </remarks>
    /// <param name="document">The parsed JSON.</param>
    /// <param name="label">The map or file name for messages.</param>
    /// <exception cref="InvalidDataException">A check fails. The message names the label and the field.</exception>
    internal static RegionManifest Check(RegionManifestJson document, string label)
    {
        if (!SchemaIsCurrent(document.SchemaVersion, label))
        {
            throw new InvalidDataException($"{label}: regional pack is out of date (schema {document.SchemaVersion}).");
        }

        string id = Required(document.RegionId, label, "region_id");
        string displayName = Required(document.DisplayName, label, "display_name");
        MapRules rules = CheckEconomy(document.Economy, label);
        ImmutableArray<RegionHex> hexes = [.. document.Hexes.Select(hex => ReadHex(hex, label))];
        HashSet<HexCell> onMap = [.. hexes.Select(hex => hex.Cell)];
        ImmutableArray<SideGroup> groups = [.. document.SideGroups.Select(group => new SideGroup(group.Id, group.DisplayName))];
        if (groups.Length < SeatList.MinSeats)
        {
            throw new InvalidDataException($"{label}: side_groups needs at least {SeatList.MinSeats} groups, not {groups.Length}.");
        }

        if (groups.Select(group => group.Id).Distinct(StringComparer.Ordinal).Count() != groups.Length)
        {
            throw new InvalidDataException($"{label}: side_groups repeats an ID.");
        }

        return new RegionManifest
        {
            Id = id,
            DisplayName = displayName,
            Resolutions = new MapResolutions(document.ResS, document.ResT),
            Rules = rules,
            Scaleranks = new MapScaleranks(
                document.ScalerankPolicy.UrbanOverlayMax, document.ScalerankPolicy.MajorAirportMax,
                document.ScalerankPolicy.MajorSeaportMax, document.ScalerankPolicy.CityLabelMax),
            Hexes = hexes,
            SideGroups = groups,
            NavalPassages = [.. (document.NavalPassages ?? []).Select(passage => ReadPassage(passage, onMap, label))],
            OriginAreas = [.. (document.OriginUnits ?? []).Where(unit => !string.IsNullOrEmpty(unit.Id)).Select(unit => new OriginArea(
                unit.Id, string.IsNullOrEmpty(unit.Name) ? unit.Id : unit.Name,
                string.IsNullOrEmpty(unit.CountryCode) ? null : unit.CountryCode, string.IsNullOrEmpty(unit.Iso31662) ? null : unit.Iso31662))],
        };
    }

    /// <summary>Tells whether a schema version is at least the minimum.</summary>
    /// <remarks>
    /// <para>Purpose: Rejects a pack made before the economy block.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: True for 1.2.0 and later.</para>
    /// </remarks>
    /// <param name="schema">The version text.</param>
    /// <param name="label">The map or file name.</param>
    /// <exception cref="InvalidDataException">A part of the version is not a whole number.</exception>
    private static bool SchemaIsCurrent(string schema, string label)
    {
        try
        {
            return CompareSchemaVersions(schema, MinimumSchema) >= 0;
        }
        catch (FormatException exception)
        {
            // One line with no stack, as for any damaged pack, because the program reports it in one sentence.
            GameLog.Error("{0}: the schema version {1} could not be read ({2})", label, schema, exception.GetType().Name);
            throw new InvalidDataException($"{label}: schema_version {schema} is not a version.", exception);
        }
    }

    /// <summary>Splits a version into whole numbers.</summary>
    /// <remarks>
    /// <para>Purpose: Compares versions as numbers, not text.</para>
    /// <para>When to use: By <see cref="CompareSchemaVersions"/>.</para>
    /// <para>Expected outcome: One number for each dot-separated part.</para>
    /// </remarks>
    /// <param name="version">The version text.</param>
    /// <exception cref="FormatException">A part is not made of digits only.</exception>
    private static long[] SchemaParts(string version) =>
    [
        .. version.Split('.').Select(part =>
            part.Length > 0 && part.All(char.IsAsciiDigit) && long.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out long number)
                ? number
                : throw new FormatException($"A schema component is not an integer: {part}.")),
    ];

    /// <summary>Trims a required text and refuses a blank one.</summary>
    /// <remarks>
    /// <para>Purpose: The ID and display name of a region must not be empty.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: The trimmed text.</para>
    /// </remarks>
    /// <param name="value">The text.</param>
    /// <param name="label">The map or file name.</param>
    /// <param name="field">The field name.</param>
    /// <exception cref="InvalidDataException">The text is blank.</exception>
    private static string Required(string value, string label, string field) =>
        string.IsNullOrWhiteSpace(value) ? throw new InvalidDataException($"{label}: {field} must be a non-empty string.") : value.Trim();

    /// <summary>Turns one manifest hex into a <see cref="RegionHex"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Parses the cell and maps the role text to <see cref="HexRole"/>.</para>
    /// <para>When to use: By <see cref="Check"/>, for each hex.</para>
    /// <para>Expected outcome: The hex.</para>
    /// </remarks>
    /// <param name="hex">The parsed JSON row.</param>
    /// <param name="label">The map or file name.</param>
    /// <exception cref="InvalidDataException">The cell is invalid or the role is unknown.</exception>
    private static RegionHex ReadHex(HexJson hex, string label)
    {
        HexCell cell = HexCell.ParseQuietly(hex.H3Index) ?? throw new InvalidDataException($"{label}: hexes holds an invalid cell '{hex.H3Index}'.");
        HexRole role = hex.Role switch
        {
            "land" or "member_land" => HexRole.MemberLand,
            "sea" => HexRole.Sea,
            "neutral_border" => HexRole.NeutralBorder,
            _ => throw new InvalidDataException($"{label}: hexes has the unknown role '{hex.Role}'."),
        };
        return new RegionHex(cell, role, hex.SideGroupId);
    }

    /// <summary>Turns one naval passage into a <see cref="NavalPassage"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the ID, name and hexes, and that every hex is on the map.</para>
    /// <para>When to use: By <see cref="Check"/>, for each passage.</para>
    /// <para>Expected outcome: The passage, with hexes in manifest order.</para>
    /// </remarks>
    /// <param name="passage">The parsed JSON row.</param>
    /// <param name="onMap">The cells of the map.</param>
    /// <param name="label">The map or file name.</param>
    /// <exception cref="InvalidDataException">The passage needs an id, a name or hexes, or a hex is off the map.</exception>
    private static NavalPassage ReadPassage(PassageJson passage, HashSet<HexCell> onMap, string label)
    {
        if (string.IsNullOrEmpty(passage.Id))
        {
            throw new InvalidDataException($"{label}: naval_passages needs an id.");
        }

        if (string.IsNullOrEmpty(passage.DisplayName))
        {
            throw new InvalidDataException($"{label}: naval passage {passage.Id} needs a display_name.");
        }

        if (passage.Hexes.IsDefaultOrEmpty)
        {
            throw new InvalidDataException($"{label}: naval passage {passage.Id} needs a list of hexes.");
        }

        ImmutableArray<HexCell>.Builder cells = ImmutableArray.CreateBuilder<HexCell>(passage.Hexes.Length);
        foreach (string text in passage.Hexes)
        {
            HexCell? cell = HexCell.ParseQuietly(text);
            if (cell is not { } found || !onMap.Contains(found))
            {
                throw new InvalidDataException($"{label}: naval passage {passage.Id} hex {text} is not on the map.");
            }

            cells.Add(found);
        }

        return new NavalPassage(passage.Id, passage.DisplayName, cells.MoveToImmutable());
    }

    /// <summary>Checks the economy block and builds <see cref="MapRules"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Every value must be a positive integer, and the costs must follow the ratios to infantry.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: The rules.</para>
    /// </remarks>
    /// <param name="economy">The parsed block.</param>
    /// <param name="label">The map or file name.</param>
    /// <exception cref="InvalidDataException">A value is not a positive integer or a ratio is wrong.</exception>
    private static MapRules CheckEconomy(EconomyJson economy, string label)
    {
        int Positive(double value, string field) =>
            value > 0 && value == Math.Floor(value) && value <= int.MaxValue
                ? (int)value
                : throw new InvalidDataException($"{label}: economy.{field} must be a positive integer.");

        int infantry = Positive(economy.InfantryCost, "infantry_cost");
        int[] costs = [Positive(economy.ArmorCost, "armor_cost"), Positive(economy.NavalCost, "naval_cost"), Positive(economy.AirCost, "air_cost"), Positive(economy.MissileCost, "missile_cost")];
        for (int index = 0; index < costs.Length; index++)
        {
            (string field, int multiple) = CostRatios[index];
            if (costs[index] != (long)infantry * multiple)
            {
                throw new InvalidDataException($"{label}: economy.{field} must be {multiple} × infantry_cost.");
            }
        }

        return new MapRules
        {
            InfantryCost = infantry,
            ArmorCost = costs[0],
            NavalCost = costs[1],
            AirCost = costs[2],
            MissileCost = costs[3],
            MissileRangeHexes = Positive(economy.MissileRangeHexes, "missile_range_hexes"),
            ArmorMinUrbanCells = Positive(economy.ArmorMinUrbanCells, "armor_min_urban_cells"),
            AirMinUrbanCells = Positive(economy.AirMinUrbanCells, "air_min_urban_cells"),
            NavalMinUrbanCells = Positive(economy.NavalMinUrbanCells, "naval_min_urban_cells"),
            AdvancedMinUrbanCells = Positive(economy.AdvancedMinUrbanCells, "advanced_min_urban_cells"),
            StrategicStrikeUrbanCells = Positive(economy.StrategicStrikeUrbanCells, "strategic_strike_urban_cells"),
        };
    }
}
