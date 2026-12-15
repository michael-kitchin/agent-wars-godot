using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Checks the Bonuses tip of units that are not the viewer own, from the birth records of the host.</summary>
/// <remarks>
/// <para>Purpose: Electron shows the same tooltip for every unit, so a player reads an enemy formation date, hired state and birth bonuses.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: An enemy and a casualty have the Unit and DOB lines, an enemy mercenary shows its owner, and a free Neutral unit shows For Hire.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class UnitBirthTipsTests(MapFixture maps)
{
    /// <summary>Opens a match with fog off and the host records of its view.</summary>
    /// <remarks>
    /// <para>Purpose: The setup of every test here.</para>
    /// <para>When to use: As the first line of a test.</para>
    /// <para>Expected outcome: The map, the view of seat 1, and the records.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (GameMap Map, MatchView View, ImmutableArray<UnitBirth> Births) Open()
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        state = state with { Settings = state.Settings with { Bonuses = MatchBonuses.Default with { Origin = BonusLevel.Low, Terrain = BonusLevel.Low, Tech = BonusLevel.Low, StartMonth = 1 } } };
        MatchView view = OpeningMatch.ViewOf(map, state, 1);
        return (map, view, UnitBirths.Of(map, state, view, new Dictionary<UnitId, MatchUnit>(), new SeatId(1)));
    }

    /// <summary>Reads the text of a tip, line by line.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test compare what a player reads without the styles.</para>
    /// <para>When to use: By the tests here.</para>
    /// <para>Expected outcome: One string for each line, with its runs joined.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tip">The tip, or none.</param>
    private static string[] Lines(TipText? tip) => [.. tip!.Lines.Select(line => string.Concat(line.Select(run => run.Text)))];

    /// <summary>The tip of another side unit starts with Unit and DOB, like one own.</summary>
    /// <remarks>
    /// <para>Purpose: The user decided that the port shows the same tooltip for every unit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The first two lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnEnemyUnitHasANameAndDobLine()
    {
        (GameMap map, MatchView view, ImmutableArray<UnitBirth> births) = Open();
        SeenUnit enemy = view.OtherUnits.First(unit => unit.Owner != Owner.Neutral);

        string[] lines = Lines(new UnitBonusTips(map, view, births).For(enemy.Id));

        Assert.StartsWith("Unit: ", lines[0], StringComparison.Ordinal);
        Assert.StartsWith("DOB: ", lines[1], StringComparison.Ordinal);
        Assert.Contains("Bonuses:", lines);
        await Task.CompletedTask;
    }

    /// <summary>The Mercenary row of another side mercenary names its owner.</summary>
    /// <remarks>
    /// <para>Purpose: Electron writes the owner short name there.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The row reads Mercenary and the side name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnEnemyMercenaryShowsItsOwner()
    {
        (GameMap map, MatchView view, ImmutableArray<UnitBirth> births) = Open();
        SeenUnit enemy = view.OtherUnits.First(unit => unit.Owner != Owner.Neutral);
        births = [.. births.Select(birth => birth.Unit == enemy.Id ? birth with { IsMercenary = true } : birth)];

        string[] lines = Lines(new UnitBonusTips(map, view, births).For(enemy.Id));

        Assert.Contains("Mercenary: " + SideNames.Of(map, view, enemy.Owner), lines);
        await Task.CompletedTask;
    }

    /// <summary>A Neutral unit that may be hired again shows For Hire.</summary>
    /// <remarks>
    /// <para>Purpose: It is the reference sentence.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The row reads Mercenary: For Hire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFreeNeutralUnitShowsForHire()
    {
        (GameMap map, MatchView view, ImmutableArray<UnitBirth> births) = Open();
        UnitBirth any = births.First(birth => birth.Unit.Type == UnitType.Infantry);
        births = [any with { ForHire = true }];

        string[] lines = Lines(new UnitBonusTips(map, view, births).For(any.Unit));

        Assert.Contains("Mercenary: For Hire", lines);
        await Task.CompletedTask;
    }

    /// <summary>A record for a unit that is not in the view still gives a tip.</summary>
    /// <remarks>
    /// <para>Purpose: Electron shows the flag and tooltip of a casualty in the turn summary.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The Unit line names the casualty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACasualtyOutOfTheViewHasATip()
    {
        (GameMap map, MatchView view, ImmutableArray<UnitBirth> births) = Open();
        UnitBirth any = births[0];
        var ghost = new UnitId(new SideCode(SeatKind.Ai, 2), UnitType.Armor, 99);

        string[] lines = Lines(new UnitBonusTips(map, view, [any with { Unit = ghost }]).For(ghost));

        Assert.StartsWith("Unit: ", lines[0], StringComparison.Ordinal);
        await Task.CompletedTask;
    }

    /// <summary>Without a record an enemy has no tip.</summary>
    /// <remarks>
    /// <para>Purpose: A last seen marker has no tip, as in Electron.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AUnitWithoutARecordHasNoTipForAnOtherSide()
    {
        (GameMap map, MatchView view, _) = Open();
        SeenUnit enemy = view.OtherUnits.First(unit => unit.Owner != Owner.Neutral);

        Assert.Null(new UnitBonusTips(map, view).For(enemy.Id));
        await Task.CompletedTask;
    }
}
