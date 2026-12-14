using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using System.Globalization;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks the reading and writing of zone codes.</summary>
/// <remarks>
/// <para>Purpose: Checks the reading and writing of zone codes.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The cases of <c>sideAgreementZoneCodes.test.ts</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AgreementZoneCodesTests
{
    /// <summary>A translator that knows two hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The translation rules are checked without the map.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: <c>DO</c> and <c>D4</c> translate. Everything else is unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ZoneCodeTranslator Fake { get; } = new(
        code => code switch { "DO" => HexCell.Parse("8140fffffffffff"), "D4" => HexCell.Parse("813d7ffffffffff"), _ => null },
        cell => cell == HexCell.Parse("8140fffffffffff") ? "DO" : cell == HexCell.Parse("813d7ffffffffff") ? "D4" : null);

    /// <summary>Codes are trimmed, upper-cased, deduplicated and counted when skipped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of <c>sideAgreementZoneCodes.test.ts</c>. The reference's case with a number among the codes has no counterpart, because a code here is always text.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two cells in order, and two skipped, the unknown one and the repeat.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void CodesAreTrimmedUppercasedDeduplicatedAndCountedWhenSkipped()
    {
        (ImmutableArray<HexCell> cells, int dropped) = AgreementZoneCodes.ToCells(["DO", " d4 ", "ZZ", "DO"], Fake);

        Assert.Equal([HexCell.Parse("8140fffffffffff"), HexCell.Parse("813d7ffffffffff")], cells);
        Assert.Equal(2, dropped);
    }

    /// <summary>A zone keeps at most the limit and counts the rest as dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Six cells and one dropped from seven codes.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AZoneKeepsAtMostTheLimitAndCountsTheRestAsDropped()
    {
        HexCell[] many = [.. Enumerable.Range(0, 7).Select(index => HexGrid.Disk(HexCell.Parse("8140fffffffffff"), 1).Order().ElementAt(index))];
        var translator = new ZoneCodeTranslator(code => many[int.Parse(code[1..], CultureInfo.InvariantCulture)], _ => null);

        (ImmutableArray<HexCell> cells, int dropped) = AgreementZoneCodes.ToCells(["A0", "A1", "A2", "A3", "A4", "A5", "A6"], translator);

        Assert.Equal(AgreementLimits.ZoneMaxHexes, cells.Length);
        Assert.Equal(1, dropped);
    }

    /// <summary>Stored cells translate back and an unknown one is skipped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The codes of the two known cells in order.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void StoredCellsTranslateBackAndAnUnknownOneIsSkipped()
    {
        HexCell none = HexGrid.Disk(HexCell.Parse("8140fffffffffff"), 1).First(cell => cell != HexCell.Parse("8140fffffffffff") && cell != HexCell.Parse("813d7ffffffffff"));

        Assert.Equal(["D4", "DO"], AgreementZoneCodes.ToCodes([HexCell.Parse("813d7ffffffffff"), none, HexCell.Parse("8140fffffffffff")], Fake));
    }

    /// <summary>The translator of a map answers null for unknown input without throwing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A malformed code and a cell that is not on the map give null.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheMapTranslatorAnswersNullForUnknownInputWithoutThrowing()
    {
        ZoneCodeTranslator translator = ZoneCodeTranslator.For(MapCodes.For(StoredStates.Map("western_europe")));

        Assert.Null(translator.CodeToCell("!!"));
        Assert.Null(translator.CellToCode(HexCell.Parse("8001fffffffffff")));
        HexCell real = StoredStates.Map("western_europe").Hexes.Keys.Order().First();
        Assert.Equal(real, translator.CodeToCell(" " + MapCodes.For(StoredStates.Map("western_europe")).Code(real).ToLowerInvariant() + " "));
    }

}
