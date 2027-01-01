using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Briefings.Options;
using AgentWars.Core.Briefings.Units;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.CommanderTools;
using AgentWars.Core.Units;
using System.Collections.Immutable;

namespace AgentWars.Core.Tests.Battles.Briefing;

/// <summary>Tests the parts of the battle briefing one at a time.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's battle assessment, Best Options and Recent Beat Notes cases; the recorded consultations are compared as a whole in <see cref="ExportedBattleBriefingTests"/>.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleBriefingTests
{
    /// <summary>Builds a view with an own unit on the near cell, an own armor on the middle one and an enemy armor on the far one.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the assessment cases the same line of three cells the tool cases use.</para>
    /// <para>When to use: By the assessment cases.</para>
    /// <para>Expected outcome: The view, the world and the line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (BattleView View, BattleWorld World, ToolLine Line) Line()
    {
        BattleWorld world = BattleWorld.Start();
        ToolLine line = ToolLine.In(world);
        BattleView view = BattleToolFixtures.ViewOf(world, [BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, line.Near), BattleWorld.Sub(world.Ai, UnitType.Armor, 1, line.Mid), BattleWorld.Sub(world.Human, UnitType.Armor, 2, line.Far)]);
        return (view, world, line);
    }

    /// <summary>Gets the codes the consultation's prompts use.</summary>
    /// <remarks>
    /// <para>Purpose: The assessments name cells by their codes.</para>
    /// <para>When to use: By the assessment cases.</para>
    /// <para>Expected outcome: The codes of the world's map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The world.</param>
    private static AgentWars.Core.Briefings.MapCodes CodesOf(BattleWorld world) =>
        new ConsultWorkspace(world.Map, world.State, world.Ai.Seat ?? throw new InvalidOperationException("The AI has no seat.")).View.Codes;

    /// <summary>Checks that only the consulted seat's units are assessed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that an AI-only briefing assesses the consulted seat rather than the other party.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: One assessment for each own unit and a narrative that counts them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AssessesTheConsultedSeatOnly()
    {
        (BattleView view, BattleWorld world, _) = Line();

        ImmutableArray<UnitAssessment> assessments = BattleAssessments.For(view, CodesOf(world));

        Assert.Equal(2, assessments.Length);
        Assert.All(assessments, row => Assert.Equal(world.Ai, view.Find(row.UnitId)?.Owner));
        Assert.Contains("you command 2 sub-unit", BattleAssessments.Narrative(view, assessments), StringComparison.Ordinal);
    }

    /// <summary>Checks the distance, the range flag and the threat of a close enemy.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases that Unit Status reports the real distance to the enemy and that a close enemy raises a threat.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The nearest enemy is two cells away and inside the ranged range, and the threat is moderate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReportsTheDistanceAndTheThreatOfTheNearestEnemy()
    {
        (BattleView view, BattleWorld world, _) = Line();

        UnitAssessment infantry = BattleAssessments.For(view, CodesOf(world)).First(row => row.UnitId.Contains("-i", StringComparison.Ordinal));

        Assert.Equal(2, infantry.NearestEnemy?["hexDistance"]?.GetValue<int>());
        Assert.True(infantry.NearestEnemy?["inRangedRange"]?.GetValue<bool>());
        Assert.Equal("moderate", infantry.Severities[0]);
    }

    /// <summary>With step losses each sub-unit of one stack reads its own strength in Unit Status and in the enemy roster, and with them off none does.</summary>
    /// <param name="stepLosses">Whether step losses are on.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void StrengthShowsForEachSubUnit(bool stepLosses)
    {
        BattleWorld world = BattleWorld.Start();
        world = world with { State = world.State with { Settings = world.State.Settings with { StepLosses = stepLosses } } };
        ToolLine line = ToolLine.In(world);
        SubUnit whole = BattleWorld.Sub(world.Ai, UnitType.Armor, 1, line.Near);
        SubUnit worn = whole with { Id = whole.Id with { Slot = 2 }, StepsLost = 1 };
        SubUnit foe = BattleWorld.Sub(world.Human, UnitType.Armor, 2, line.Far) with { StepsLost = 2 };
        BattleView view = BattleToolFixtures.ViewOf(world, [whole, worn, foe]);

        ImmutableArray<UnitAssessment> assessments = BattleAssessments.For(view, CodesOf(world));
        string table = AgentWars.Core.Briefings.Units.UnitStatusTable.Build(assessments, false, view.Context.State.Settings.Bonuses, null, ImmutableHashSet<string>.Empty, battle: true);
        string roster = BattleSituationSections.EnemyRoster(view);

        Assert.Equal(stepLosses, table.Contains("Strength", StringComparison.Ordinal));
        Assert.Equal(stepLosses, table.Contains("| 3/3 |", StringComparison.Ordinal));
        Assert.Equal(stepLosses, table.Contains("| 2/3 |", StringComparison.Ordinal));
        Assert.Equal(stepLosses, table.Contains("strength 1/3", StringComparison.Ordinal));
        Assert.Equal(stepLosses, roster.Contains("(armor, 1/3) at", StringComparison.Ordinal));
        Assert.Equal(!stepLosses, roster.Contains("(armor) at", StringComparison.Ordinal));
    }

    /// <summary>Makes a view of two armor units, the consulted side's on the first cell, with the given terrain.</summary>
    /// <remarks>
    /// <para>Purpose: The range cases need armor, which has a ranged range, on cells with chosen terrain and urban flags.</para>
    /// <para>When to use: By the range cases.</para>
    /// <para>Expected outcome: A view whose own armor stands on <paramref name="origin"/> and the enemy armor on <paramref name="far"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The world.</param>
    /// <param name="origin">The own cell.</param>
    /// <param name="far">The enemy's cell.</param>
    /// <param name="terrain">The terrain of single cells.</param>
    /// <param name="urban">The urban cells.</param>
    private static BattleView ArmorsOn(BattleWorld world, HexCell origin, HexCell far, Dictionary<HexCell, AgentWars.Core.Terrain.TerrainKind> terrain, HexCell[] urban)
    {
        BattleContext context = world.With(BattleWorld.Sub(world.Ai, UnitType.Armor, 1, origin), BattleWorld.Sub(world.Human, UnitType.Armor, 2, far));
        context = context with
        {
            Terrain = AgentWars.Core.Tests.Battles.Movement.PlannerFixtures.Ground(AgentWars.Core.Terrain.TerrainKind.Plains, context.Area.Cells.Select(cell => (cell, terrain.TryGetValue(cell, out AgentWars.Core.Terrain.TerrainKind kind) ? kind : AgentWars.Core.Terrain.TerrainKind.Plains)), flags: AgentWars.Core.Tests.Battles.Movement.PlannerFixtures.Flags(urban)),
        };
        return new BattleView(context, world.Ai.Seat ?? throw new InvalidOperationException("The AI has no seat."));
    }

    /// <summary>Checks that urban armor does not reach an enemy three cells away, and plain armor does.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that Unit Status does not treat urban armor as in range of an enemy three hops away.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The distance is 3 in both views, and only the view with no urban cell has the enemy in range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UrbanArmorDoesNotReachAnEnemyThreeCellsAway()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell origin = world.Core[0];
        HexCell far = world.Core.First(cell => HexRange.Distance(origin, cell) == 3);

        UnitAssessment urban = BattleAssessments.For(ArmorsOn(world, origin, far, [], [origin]), CodesOf(world)).Single();
        UnitAssessment open = BattleAssessments.For(ArmorsOn(world, origin, far, [], []), CodesOf(world)).Single();

        Assert.Equal(3, urban.NearestEnemy?["hexDistance"]?.GetValue<int>());
        Assert.False(urban.NearestEnemy?["inRangedRange"]?.GetValue<bool>());
        Assert.True(open.NearestEnemy?["inRangedRange"]?.GetValue<bool>());
    }

    /// <summary>Checks that a mountain between two armor units blocks the ranged range.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that Unit Status does not treat mountain-blocked armor as in ranged range.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The enemy two cells away is in range over plains and out of range once the cell between is a mountain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMountainBetweenArmorBlocksTheRangedRange()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell origin = world.Core[0];
        HexCell far = world.Core.First(cell => HexRange.Distance(origin, cell) == 2 && HexLines.StraightPath(origin, cell) is { Length: >= 3 });
        ImmutableArray<HexCell> path = HexLines.StraightPath(origin, far)!.Value;
        Dictionary<HexCell, AgentWars.Core.Terrain.TerrainKind> mountains = path.Skip(1).SkipLast(1).ToDictionary(cell => cell, _ => AgentWars.Core.Terrain.TerrainKind.Mountain);

        UnitAssessment blocked = BattleAssessments.For(ArmorsOn(world, origin, far, mountains, []), CodesOf(world)).Single();
        UnitAssessment open = BattleAssessments.For(ArmorsOn(world, origin, far, [], []), CodesOf(world)).Single();

        Assert.Equal(2, blocked.NearestEnemy?["hexDistance"]?.GetValue<int>());
        Assert.False(blocked.NearestEnemy?["inRangedRange"]?.GetValue<bool>());
        Assert.True(open.NearestEnemy?["inRangedRange"]?.GetValue<bool>());
    }

    /// <summary>Checks that a far enemy gives approach rows.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that Best Options prefers approaching a far enemy over moving to an empty cell.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Approach rows exist, each closes on the enemy, and each names it in Target Units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABestOptionsRowApproachesAFarEnemy()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell near = world.Core[0];
        HexCell far = world.Core.OrderByDescending(cell => HexRange.Distance(near, cell)).First();
        Assert.True(HexRange.Distance(near, far) >= 4);
        SubUnit armor = BattleWorld.Sub(world.Ai, UnitType.Armor, 1, near);
        SubUnit enemy = BattleWorld.Sub(world.Human, UnitType.Infantry, 2, far);
        BattleView view = BattleToolFixtures.ViewOf(world, [armor, enemy]);

        List<OptionTableRow> rows = [.. BattleOptionRows.Collect(view).Where(row => row.UnitId == armor.Id.ToString())];

        List<OptionTableRow> approaches = [.. rows.Where(row => row.Actions.Contains("approach", StringComparison.Ordinal))];
        Assert.NotEmpty(approaches);
        Assert.All(approaches, row => Assert.True(HexRange.Distance(row.Target, far) < HexRange.Distance(near, far)));
        Assert.All(approaches, row => Assert.Contains(enemy.Id.ToString(), row.EnemySummary, StringComparison.Ordinal));
    }

    /// <summary>Checks the Recent Beat Notes section.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case that a battle's notes are labeled by beat and print no legend without a loss line.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The heading, the beat block and the strategy appear, and no legend.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NotesAreLabeledByBeatAndPrintNoLegendWithoutLosses()
    {
        (BattleView first, BattleWorld world, ToolLine line) = Line();
        BattleView view = BattleToolFixtures.ViewOf(world, first.Battle.SubUnits, null, battle => battle with { Beat = 2 });
        PlayerLossSummary none = PlayerLossSummary.Empty;

        string text = BattleRecentNotes.Build(view, [new BattleBeatNote(1, "Hold the line", none, none)]);

        Assert.Contains("## Recent Beat Notes", text, StringComparison.Ordinal);
        Assert.Contains("Beat 1:", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Turn 1:", text, StringComparison.Ordinal);
        Assert.Contains("Strategy: Hold the line", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Loss lines are game records", text, StringComparison.Ordinal);
    }

    /// <summary>Checks that no beat gives no section.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's first beat has no earlier note, so the section is left out.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoNotesGiveNoSection()
    {
        (BattleView view, _, _) = Line();

        Assert.Equal(string.Empty, BattleRecentNotes.Build(view, []));
    }
}
