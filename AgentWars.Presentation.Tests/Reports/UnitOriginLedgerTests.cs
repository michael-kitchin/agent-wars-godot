using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Reports;

namespace AgentWars.Presentation.Tests.Reports;

/// <summary>Checks that a unit in a report has its flag even when no view of this client showed it.</summary>
/// <remarks>
/// <para>Purpose: After a load the client has not watched the units of the turns before, but the host's birth records still name each casualty.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: A casualty named only by a birth record has its code, and an unnamed unit has none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnitOriginLedgerTests
{
    /// <summary>The unit the tests ask about.</summary>
    private static readonly UnitId Lost = new(new SideCode(SeatKind.Ai, 2), UnitType.Infantry, 4);

    /// <summary>A birth record names the origin of a unit that no view showed.</summary>
    /// <remarks>
    /// <para>Purpose: The loaded match's first toast needs the casualty's flag.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The ledger gives the record's code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BirthRecordGivesTheFlagOfAUnitNoViewShowed()
    {
        var ledger = new UnitOriginLedger();
        ledger.Note(ImmutableArray.Create(new UnitBirth(Lost, default(HexCell), TerrainKind.Plains, null, 1) { OriginCode = "FR-IDF" }));
        Assert.Equal("FR-IDF", ledger.OriginOf(Lost));
    }

    /// <summary>A record without a code and an unnamed unit leave no flag.</summary>
    /// <remarks>
    /// <para>Purpose: A missing code must not become an empty flag.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null for both.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoCodeLeavesNoFlag()
    {
        var ledger = new UnitOriginLedger();
        ledger.Note(default(ImmutableArray<UnitBirth>));
        ledger.Note(ImmutableArray.Create(new UnitBirth(Lost, default(HexCell), TerrainKind.Plains, null, 1)));
        Assert.Null(ledger.OriginOf(Lost));
    }
}
