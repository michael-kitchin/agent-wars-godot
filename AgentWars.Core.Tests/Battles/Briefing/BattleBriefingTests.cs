using AgentWars.Core.Battles;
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
