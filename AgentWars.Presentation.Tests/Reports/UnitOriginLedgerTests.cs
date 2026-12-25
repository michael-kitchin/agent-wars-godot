using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Turns;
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

    /// <summary>The first summary of a loaded match flags a casualty that the client never saw.</summary>
    /// <remarks>
    /// <para>Purpose: After a load the client has shown no earlier view, so only the host's birth record can give the lost unit its flag in the summary of the turn before.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The unit's run holds the record's code once the record is noted, and holds none when it is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALoadedMatchesFirstSummaryFlagsACasualtyTheClientNeverSaw()
    {
        var here = default(HexCell);
        var viewer = new SeatId(1);
        TurnReport report = new(viewer, new ProductionReport(viewer, ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], [], [])
        {
            Combat = new CombatReport { EnemyLosses = [new UnitLoss(Lost, Owner.Of(new SeatId(2)), here, LossCause.Melee, null)] },
        };
        var context = new TurnSummaryContext(viewer, [viewer, new SeatId(2)], owner => owner.Seat is { } seat ? "Side " + seat.Number : "Neutral", id => "Unit " + id, new Dictionary<HexCell, string> { [here] = "AA" }, _ => Owner.Of(new SeatId(2)));
        var unseen = new UnitOriginLedger();
        var withRecord = new UnitOriginLedger();
        withRecord.Note(ImmutableArray.Create(new UnitBirth(Lost, here, TerrainKind.Plains, null, 1) { OriginCode = "FR-IDF" }));

        ReportText flagged = TurnSummary.Build(report, context)!.WithOrigins(withRecord.OriginOf);
        ReportText bare = TurnSummary.Build(report, context)!.WithOrigins(unseen.OriginOf);

        IEnumerable<ReportRun> Runs(ReportText text) => text.Sections.SelectMany(section => section.Lines).SelectMany(line => line.Runs).Where(run => run.Unit == Lost);
        Assert.Equal("FR-IDF", Assert.Single(Runs(flagged)).OriginCode);
        Assert.Null(Assert.Single(Runs(bare)).OriginCode);
    }

    /// <summary>A sub-unit lost in a battle takes the flag of the world unit it was split from.</summary>
    /// <remarks>
    /// <para>Purpose: A beat report names its casualties by encoded sub-unit ids, which no birth record names.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The parent's code for the sub-unit, the sub-unit's own code when one is known, and none for a sub-unit of an unknown parent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALostSubUnitTakesItsParentsFlag()
    {
        var ledger = new UnitOriginLedger();
        ledger.Note(ImmutableArray.Create(new UnitBirth(Lost, default(HexCell), TerrainKind.Plains, null, 1) { OriginCode = "NL" }));
        UnitId sub = AgentWars.Core.Losses.TacticalLossIds.Encode(new AgentWars.Core.Battles.SubUnitId(Lost, 2));
        UnitId stranger = AgentWars.Core.Losses.TacticalLossIds.Encode(new AgentWars.Core.Battles.SubUnitId(new UnitId(new SideCode(SeatKind.Ai, 3), UnitType.Armor, 1), 1));

        Assert.Equal("NL", ledger.OriginOf(sub));
        Assert.Null(ledger.OriginOf(stranger));
    }
}
