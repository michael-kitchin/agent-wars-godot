using AgentWars.Core.Terrain;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Battles.Planning;

/// <summary>Tests the movement and range effects of a battle cell's ground.</summary>
/// <remarks>
/// <para>Purpose: The cases and their expected lines are those of the reference's <c>terrainEffectsForTooltip.test.ts</c>, with its plain symbols for the icons.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleTerrainEffectsTests
{
    /// <summary>Each ground gives the reference's clauses in the reference's order.</summary>
    /// <param name="kind">The terrain kind.</param>
    /// <param name="variant">Urban, rubble or neither.</param>
    /// <param name="hasLine">Whether a road or a railway touches the cell.</param>
    /// <param name="expected">The reference's plain line, or empty for none.</param>
    [Theory]
    [InlineData(TerrainKind.Plains, "", false, "")]
    [InlineData(TerrainKind.Desert, "", false, "")]
    [InlineData(TerrainKind.Water, "", false, "")]
    [InlineData(TerrainKind.Plains, "", true, "(+) All Movement")]
    [InlineData(TerrainKind.Coastal, "", false, "(-) Armored Movement")]
    [InlineData(TerrainKind.Coastal, "", true, "(+) All Movement")]
    [InlineData(TerrainKind.Forest, "", false, "(-) All Movement, (-) All Range")]
    [InlineData(TerrainKind.Forest, "", true, "(-) All Range, (+) All Movement")]
    [InlineData(TerrainKind.Mountain, "", false, "(-) Infantry Movement, (x) Armored Movement")]
    [InlineData(TerrainKind.Mountain, "", true, "(+) All Movement")]
    [InlineData(TerrainKind.Wetlands, "", false, "(x) Armored Movement")]
    [InlineData(TerrainKind.Arctic, "", false, "(x) Armored Movement")]
    [InlineData(TerrainKind.Wetlands, "", true, "(+) All Movement")]
    [InlineData(TerrainKind.Plains, "urban", false, "(-) All Movement, (-) All Range")]
    [InlineData(TerrainKind.Mountain, "urban", false, "(-) All Movement, (-) All Range")]
    [InlineData(TerrainKind.Plains, "rubble", false, "(-) All Movement, (-) All Range")]
    [InlineData(TerrainKind.Plains, "rubble", true, "(-) All Range")]
    [InlineData(TerrainKind.Water, "", true, "(+) All Movement")]
    [InlineData(TerrainKind.Mountain, "rubble", true, "(-) All Range, (x) Armored Movement")]
    [InlineData(TerrainKind.Wetlands, "rubble", false, "(-) All Range, (-) Infantry Movement, (x) Armored Movement")]
    public void EachGroundGivesTheReferencesClauses(TerrainKind kind, string variant, bool hasLine, string expected)
    {
        var ground = new BattleGround(kind, variant == "urban", variant == "rubble", hasLine);

        string line = string.Join(", ", BattleTerrainEffects.Clauses(ground).Select(clause => $"{Symbol(clause.Icon)} {clause.Text}"));

        Assert.Equal(expected, line);
    }

    /// <summary>Writes an icon as the reference's plain symbol.</summary>
    /// <param name="icon">The icon.</param>
    private static string Symbol(TipIcon icon) => icon switch
    {
        TipIcon.Up => "(+)",
        TipIcon.Down => "(-)",
        TipIcon.Blocked => "(x)",
        _ => "(?)",
    };
}
