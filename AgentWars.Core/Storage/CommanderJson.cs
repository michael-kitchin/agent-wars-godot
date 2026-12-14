using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage;

/// <summary>Converts the commander values that live in the game configuration to JSON and back.</summary>
/// <remarks>
/// <para>Purpose: The reference keeps its campaign, posture, operation and spared-side values as JSON in <c>game_config</c>, with its own field names and rules for what to drop.</para>
/// <para>When to use: By <see cref="CommanderConfig"/>.</para>
/// <para>Expected outcome: Nodes with the reference's field names in the reference's order, and readers that drop an invalid entry as the reference does.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class CommanderJson
{
    /// <summary>Writes a campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the field order of the reference.</para>
    /// <para>When to use: When the campaigns are written.</para>
    /// <para>Expected outcome: An object with the optional fields left out when unset.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="campaign">The campaign.</param>
    public static JsonObject Write(Campaign campaign)
    {
        var node = new JsonObject
        {
            ["targetH3"] = campaign.Target.ToString(),
            ["stagingH3"] = campaign.Staging?.ToString(),
            ["phase"] = MemoryText.Lower(campaign.Phase),
            ["source"] = MemoryText.Lower(campaign.Source),
            ["chosenTurn"] = campaign.ChosenTurn,
        };
        Add(node, "approach", campaign.Approach is { } approach ? MemoryText.Lower(approach) : null);
        Add(node, "liftLaunchedTurn", campaign.LiftLaunchedTurn);
        Add(node, "liftCancelledTurn", campaign.LiftCancelledTurn);
        if (campaign.Skipped is { } skipped)
        {
            node["skippedTargetH3"] = skipped.Target.ToString();
            node["skippedTurn"] = skipped.Turn;
        }

        if (campaign.NearestUnitReach)
        {
            node["nearestUnitReach"] = true;
        }

        return node;
    }

    /// <summary>Reads a campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Drops an entry that breaks any rule of the reference's parser, so one bad row never costs the rest.</para>
    /// <para>When to use: When the campaigns are read.</para>
    /// <para>Expected outcome: The campaign, or null for an invalid entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The stored value.</param>
    public static Campaign? ReadCampaign(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object || Cell(value, "targetH3") is not { } target || !Staging(value, out HexCell? staging))
        {
            return null;
        }

        CampaignPhase? phase = MemoryText.TryParseLower<CampaignPhase>(Text(value, "phase"));
        CampaignSource? source = MemoryText.TryParseLower<CampaignSource>(Text(value, "source"));
        if (phase is null || source is null || Whole(value, "chosenTurn") is not { } chosen)
        {
            return null;
        }

        bool hasApproach = value.TryGetProperty("approach", out JsonElement approachValue);
        CampaignApproach? approach = hasApproach ? MemoryText.TryParseLower<CampaignApproach>(approachValue.ValueKind == JsonValueKind.String ? approachValue.GetString() : null) : null;
        if (hasApproach && approach is null)
        {
            return null;
        }

        if (!Optional(value, "liftLaunchedTurn", out int? launched) || !Optional(value, "liftCancelledTurn", out int? cancelled))
        {
            return null;
        }

        bool hasSkippedCell = value.TryGetProperty("skippedTargetH3", out _);
        bool hasSkippedTurn = value.TryGetProperty("skippedTurn", out _);
        if (hasSkippedCell != hasSkippedTurn)
        {
            return null;
        }

        CampaignSkip? skipped = null;
        if (hasSkippedCell)
        {
            if (Cell(value, "skippedTargetH3") is not { } skippedCell || Whole(value, "skippedTurn") is not { } skippedTurn)
            {
                return null;
            }

            skipped = new CampaignSkip(skippedCell, skippedTurn);
        }

        return new Campaign
        {
            Target = target,
            Staging = staging,
            Phase = phase.Value,
            Source = source.Value,
            ChosenTurn = chosen,
            Approach = approach,
            LiftLaunchedTurn = launched,
            LiftCancelledTurn = cancelled,
            Skipped = skipped,
            NearestUnitReach = value.TryGetProperty("nearestUnitReach", out JsonElement reach) && reach.ValueKind == JsonValueKind.True,
        };
    }

    /// <summary>Writes a stored posture.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the reference's field names.</para>
    /// <para>When to use: When the postures are written.</para>
    /// <para>Expected outcome: An object with the name and the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stored">The posture.</param>
    public static JsonObject Write(StoredPosture stored) => new() { ["posture"] = Postures.Name(stored.Posture), ["sinceTurn"] = stored.SinceTurn };

    /// <summary>Reads a stored posture.</summary>
    /// <remarks>
    /// <para>Purpose: Drops an entry whose name is not a posture or whose turn is not a whole number.</para>
    /// <para>When to use: When the postures are read.</para>
    /// <para>Expected outcome: The posture, or null for an invalid entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The stored value.</param>
    public static StoredPosture? ReadPosture(JsonElement value) =>
        value.ValueKind == JsonValueKind.Object && Postures.TryParse(Text(value, "posture")) is { } posture && Whole(value, "sinceTurn") is { } since ? new StoredPosture(posture, since) : null;

    /// <summary>Writes an operation.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the field order of the reference.</para>
    /// <para>When to use: When the operations are written.</para>
    /// <para>Expected outcome: An object with the optional fields left out when unset.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    public static JsonObject Write(Operation operation)
    {
        var node = new JsonObject
        {
            ["id"] = operation.Id,
            ["method"] = MemoryText.Lower(operation.Method),
            ["objectiveH3"] = operation.Objective.ToString(),
            ["musterH3"] = operation.Muster.ToString(),
            ["landingH3"] = operation.Landing?.ToString(),
            ["unitIds"] = new JsonArray([.. operation.Units.Select(unit => (JsonNode?)unit.ToString())]),
            ["carrierIds"] = new JsonArray([.. operation.Carriers.Select(unit => (JsonNode?)unit.ToString())]),
            ["phase"] = MemoryText.Lower(operation.Phase),
            ["source"] = MemoryText.Lower(operation.Source),
            ["launchedTurn"] = operation.LaunchedTurn,
            ["phaseTurn"] = operation.PhaseTurn,
        };
        Add(node, "purpose", operation.Purpose is { } purpose ? MemoryText.Lower(purpose) : null);
        Add(node, "minGroundUnits", operation.MinGroundUnits);
        if (operation.SailWatch is { } watch)
        {
            node["sailWatch"] = new JsonObject { ["shipHexKey"] = watch.ShipHexKey, ["sinceTurn"] = watch.SinceTurn };
        }

        if (operation.LandingRepicked)
        {
            node["landingRepicked"] = true;
        }

        return node;
    }

    /// <summary>Reads an operation.</summary>
    /// <remarks>
    /// <para>Purpose: Drops an operation that breaks a rule of the reference's parser, and leaves out a bad sail watch while keeping the operation.</para>
    /// <para>When to use: When the operations are read.</para>
    /// <para>Expected outcome: The operation, or null for an invalid entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The stored value.</param>
    public static Operation? ReadOperation(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object || Text(value, "id") is not { Length: > 0 } id || Cell(value, "objectiveH3") is not { } objective || Cell(value, "musterH3") is not { } muster)
        {
            return null;
        }

        bool hasLanding = value.TryGetProperty("landingH3", out JsonElement landingValue) && landingValue.ValueKind != JsonValueKind.Null;
        HexCell? landing = hasLanding ? Cell(value, "landingH3") : null;
        if ((hasLanding && landing is null) || !value.TryGetProperty("landingH3", out _) || Units(value, "unitIds") is not { } units || Units(value, "carrierIds") is not { } carriers)
        {
            return null;
        }

        OperationMethod? method = MemoryText.TryParseLower<OperationMethod>(Text(value, "method"));
        OperationPhase? phase = MemoryText.TryParseLower<OperationPhase>(Text(value, "phase"));
        OperationSource? source = MemoryText.TryParseLower<OperationSource>(Text(value, "source"));
        if (method is null || phase is null || source is null || Whole(value, "launchedTurn") is not { } launched || Whole(value, "phaseTurn") is not { } phaseTurn)
        {
            return null;
        }

        bool hasPurpose = value.TryGetProperty("purpose", out JsonElement purposeValue);
        OperationPurpose? purpose = hasPurpose ? MemoryText.TryParseLower<OperationPurpose>(purposeValue.ValueKind == JsonValueKind.String ? purposeValue.GetString() : null) : null;
        bool hasMinimum = value.TryGetProperty("minGroundUnits", out JsonElement minimumValue);
        int? minimum = hasMinimum && minimumValue.ValueKind == JsonValueKind.Number && minimumValue.TryGetInt32(out int count) ? count : null;
        if ((hasPurpose && purpose is null) || (hasMinimum && minimum is not > 0))
        {
            return null;
        }

        return new Operation
        {
            Id = id,
            Method = method.Value,
            Objective = objective,
            Muster = muster,
            Landing = landing,
            Units = units,
            Carriers = carriers,
            Phase = phase.Value,
            Source = source.Value,
            LaunchedTurn = launched,
            PhaseTurn = phaseTurn,
            Purpose = purpose,
            MinGroundUnits = minimum,
            SailWatch = value.TryGetProperty("sailWatch", out JsonElement watch) ? ReadWatch(watch) : null,
            LandingRepicked = value.TryGetProperty("landingRepicked", out JsonElement repicked) && repicked.ValueKind == JsonValueKind.True,
        };
    }

    /// <summary>Reads a whole number property.</summary>
    /// <remarks>
    /// <para>Purpose: The reference accepts only integers for a turn, and its parser rejects anything else.</para>
    /// <para>When to use: By the readers of this class.</para>
    /// <para>Expected outcome: The number, or null when the property is missing or not a whole number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The object.</param>
    /// <param name="name">The property name.</param>
    public static int? Whole(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out JsonElement number) && number.ValueKind == JsonValueKind.Number && number.TryGetInt32(out int whole) ? whole : null;

    /// <summary>Reads a text property.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the text properties of the stored objects.</para>
    /// <para>When to use: By the readers of this class.</para>
    /// <para>Expected outcome: The text, or null when the property is missing or not text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The object.</param>
    /// <param name="name">The property name.</param>
    public static string? Text(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out JsonElement text) && text.ValueKind == JsonValueKind.String ? text.GetString() : null;

    /// <summary>Reads a hex property.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the H3 properties of the stored objects.</para>
    /// <para>When to use: By the readers of this class.</para>
    /// <para>Expected outcome: The cell, or null when the property is missing, empty or not a cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The object.</param>
    /// <param name="name">The property name.</param>
    private static HexCell? Cell(JsonElement value, string name) => Text(value, name) is { Length: > 0 } text ? HexCell.TryParse(text) : null;

    /// <summary>Reads a staging hex.</summary>
    /// <remarks>
    /// <para>Purpose: A staging hex is null or a non-empty cell, and anything else invalidates the entry.</para>
    /// <para>When to use: By <see cref="ReadCampaign"/>.</para>
    /// <para>Expected outcome: True when the property is valid, with the cell or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The object.</param>
    /// <param name="staging">The cell, or null.</param>
    private static bool Staging(JsonElement value, out HexCell? staging)
    {
        staging = null;
        if (!value.TryGetProperty("stagingH3", out JsonElement cell))
        {
            return false;
        }

        if (cell.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        staging = Cell(value, "stagingH3");
        return staging is not null;
    }

    /// <summary>Reads an optional whole number.</summary>
    /// <remarks>
    /// <para>Purpose: A property that is present must be a whole number, and an absent one is fine.</para>
    /// <para>When to use: By <see cref="ReadCampaign"/>.</para>
    /// <para>Expected outcome: True when the property is absent or valid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The object.</param>
    /// <param name="name">The property name.</param>
    /// <param name="number">The number, or null.</param>
    private static bool Optional(JsonElement value, string name, out int? number)
    {
        number = Whole(value, name);
        return number is not null || !value.TryGetProperty(name, out _);
    }

    /// <summary>Reads a list of unit IDs.</summary>
    /// <remarks>
    /// <para>Purpose: The reference accepts a list of non-empty texts, and the port requires them to be unit IDs.</para>
    /// <para>When to use: By <see cref="ReadOperation"/>.</para>
    /// <para>Expected outcome: The units, or null when the property is not a list of unit IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The object.</param>
    /// <param name="name">The property name.</param>
    private static ImmutableArray<UnitId>? Units(JsonElement value, string name)
    {
        if (!value.TryGetProperty(name, out JsonElement list) || list.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        List<UnitId> units = [];
        foreach (JsonElement entry in list.EnumerateArray())
        {
            if (entry.ValueKind != JsonValueKind.String || UnitId.TryParse(entry.GetString()) is not { } unit)
            {
                return null;
            }

            units.Add(unit);
        }

        return [.. units];
    }

    /// <summary>Reads a sail watch.</summary>
    /// <remarks>
    /// <para>Purpose: A bad sail watch is left out while the operation stays.</para>
    /// <para>When to use: By <see cref="ReadOperation"/>.</para>
    /// <para>Expected outcome: The watch, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The stored value.</param>
    private static SailWatch? ReadWatch(JsonElement value) =>
        Text(value, "shipHexKey") is { Length: > 0 } key && Whole(value, "sinceTurn") is { } since ? new SailWatch(key, since) : null;

    /// <summary>Adds a property that may be unset.</summary>
    /// <remarks>
    /// <para>Purpose: The reference leaves an undefined field out of its JSON.</para>
    /// <para>When to use: By the writers of this class.</para>
    /// <para>Expected outcome: The property, only when the value is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The object.</param>
    /// <param name="name">The property name.</param>
    /// <param name="value">The value, or null.</param>
    private static void Add(JsonObject node, string name, JsonNode? value)
    {
        if (value is not null)
        {
            node[name] = value;
        }
    }

    /// <summary>Adds a whole number that may be unset.</summary>
    /// <remarks>
    /// <para>Purpose: The reference leaves an undefined field out of its JSON.</para>
    /// <para>When to use: By the writers of this class.</para>
    /// <para>Expected outcome: The property, only when the value is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The object.</param>
    /// <param name="name">The property name.</param>
    /// <param name="value">The value, or null.</param>
    private static void Add(JsonObject node, string name, int? value)
    {
        if (value is { } number)
        {
            node[name] = number;
        }
    }
}
