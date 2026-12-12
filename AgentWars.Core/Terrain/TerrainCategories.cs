using AgentWars.Core.Logging;

namespace AgentWars.Core.Terrain;

/// <summary>Maps stored terrain kinds to movement categories.</summary>
/// <remarks>
/// <para>Purpose: Counterpart of the reference's <c>normalizeDbTerrainKindToTacticalCategory</c>.</para>
/// <para>When to use: Wherever a stored kind from a pack or a database row decides a rule.</para>
/// <para>Expected outcome: A category for any text, never an exception.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TerrainCategories
{
    /// <summary>Finds the category of a stored terrain kind.</summary>
    /// <remarks>
    /// <para>Purpose: Compares in lower case with <c>ToLowerInvariant</c>, and does not trim, because the reference does not. <c>water</c>, <c>coastal</c>, <c>desert</c> and <c>arctic</c> map to themselves, and <c>forest</c>, <c>mountain</c> and <c>wetland</c> map to their plural category, singular or plural. Any other text is plains. Empty or null text is water when the parent terrain is <c>water</c>, <c>sea</c> or <c>ocean</c>, and plains otherwise.</para>
    /// <para>When to use: When a rule needs the category of a cell.</para>
    /// <para>Expected outcome: The category.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The cell's own stored kind, which may be null or empty.</param>
    /// <param name="parentTerrain">The terrain of the parent hex, used only when the kind is empty.</param>
    public static TacticalMovementCategory FromTerrainKind(string? kind, string? parentTerrain)
    {
        GameLog.Trace("Terrain kind {0} on parent {1}", kind, parentTerrain);
        string lowerKind = (kind ?? string.Empty).ToLowerInvariant();
        return lowerKind switch
        {
            "water" => TacticalMovementCategory.Water,
            "coastal" => TacticalMovementCategory.Coastal,
            "forest" or "forests" => TacticalMovementCategory.Forests,
            "mountain" or "mountains" => TacticalMovementCategory.Mountains,
            "wetland" or "wetlands" => TacticalMovementCategory.Wetlands,
            "desert" => TacticalMovementCategory.Desert,
            "arctic" => TacticalMovementCategory.Arctic,
            { Length: > 0 } => TacticalMovementCategory.Plains,
            _ => IsWaterParent(parentTerrain) ? TacticalMovementCategory.Water : TacticalMovementCategory.Plains,
        };
    }

    /// <summary>Tells whether a parent terrain name means open water.</summary>
    /// <remarks>
    /// <para>Purpose: The reference treats <c>water</c>, <c>sea</c> and <c>ocean</c> alike.</para>
    /// <para>When to use: When a cell has no kind of its own.</para>
    /// <para>Expected outcome: True for those three names in any case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parentTerrain">The parent terrain, which may be null.</param>
    private static bool IsWaterParent(string? parentTerrain) =>
        (parentTerrain ?? string.Empty).ToLowerInvariant() is "water" or "sea" or "ocean";
}
