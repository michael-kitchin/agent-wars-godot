using System.Text.Json.Nodes;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Briefings.Units;
using AgentWars.Core.Combat;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Prompts;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Strength;
using AgentWars.Core.Tests.Combat;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Strength;

/// <summary>Tests what an AI commander is told and estimates with step losses on.</summary>
/// <remarks>
/// <para>Purpose: Holds the numbers of the rule texts, the Strength column and odds that count hits left.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Odds that follow the rule of who takes a hit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StrengthAiTests
{
    /// <summary>A workspace with step losses on or off.</summary>
    /// <param name="stepLosses">The option.</param>
    private static ConsultWorkspace Workspace(bool stepLosses)
    {
        ConsultWorkspace first = ExportedWorkspace.First("europe");
        MatchState state = first.State with { Settings = first.State.Settings with { StepLosses = stepLosses } };
        return new ConsultWorkspace(first.Map, ConsultPreparation.Prepare(first.Map, state, first.Seat, true), first.Seat);
    }

    /// <summary>Estimates a fight between assumed units on a hex of the seat.</summary>
    /// <param name="workspace">The workspace.</param>
    /// <param name="engagement">Ranged or melee.</param>
    /// <param name="attackers">The attackers' entry.</param>
    /// <param name="defenders">The defenders' entry.</param>
    private static JsonObject Estimate(ConsultWorkspace workspace, string engagement, string attackers, string defenders)
    {
        string target = workspace.View.Codes.Code(workspace.View.Units.First(unit => unit.Owner.Seat == workspace.Seat).Cell);
        string arguments = $$"""{"engagementType":"{{engagement}}","attackers":{"assumed":[{{attackers}}]},"defenders":{"assumed":[{{defenders}}]},"targetHex":"{{target}}"}""";
        return EstimateCombatTool.Run(JsonNode.Parse(arguments), workspace)["prediction"]!.AsObject();
    }

    /// <summary>A whole armor unit is harder to remove.</summary>
    [Fact]
    public void AWholeArmorUnitIsLessLikelyToFall()
    {
        const string Attackers = """{"type":"armor","count":4}""";
        const string Armor = """{"type":"armor","count":1}""";
        double Chance(bool stepLosses) => Estimate(Workspace(stepLosses), "melee", Attackers, Armor)["probabilityDefenderEliminated"]!.GetValue<double>();

        Assert.True(Chance(true) < Chance(false));
    }

    /// <summary>Three whole infantry lose nobody to three hits.</summary>
    [Fact]
    public void ThreeWholeInfantryLoseNobodyToThreeHits()
    {
        const string Three = """{"type":"infantry","count":3}""";

        Assert.True(Estimate(Workspace(false), "melee", Three, Three)["probabilityAttackerLosesUnit"]!.GetValue<double>() > 0);
        JsonObject on = Estimate(Workspace(true), "melee", Three, Three);
        Assert.Equal(0, on["probabilityAttackerLosesUnit"]!.GetValue<double>());
        Assert.Equal(0, on["attackerLossesExpected"]!.GetValue<double>());
    }

    /// <summary>The ladder agrees with what combat destroys, hit by hit.</summary>
    [Fact]
    public void TheLadderAgreesWithCombatHits()
    {
        (GameMap map, MatchState opening) = MercenaryFixture.Start(false, AgentWars.Core.Seats.SeatKind.Ai, AgentWars.Core.Seats.SeatKind.Ai);
        HexCell cell = opening.Seats[0].Home.Hexes.Min();
        Owner owner = Owner.Of(opening.Seats[0].Id);
        UnitType[] types = [UnitType.Armor, UnitType.Infantry, UnitType.Air, UnitType.Infantry, UnitType.Naval, UnitType.Missile];
        MatchUnit[] units = [.. types.Select((type, index) => MercenaryFixture.Unit(opening, owner, opening.Seats[0].Code, type, cell, 80 + index) with { StepsLost = index == 3 ? 1 : 0 })];
        MatchState state = opening with { Units = [.. units], Settings = opening.Settings with { StepLosses = true } };
        var ledger = new CombatLedger(map, state, new ScriptedRandomSource());
        var ladder = UnitStrength.DestroyedByHits([.. units.Select(unit => (0, unit.Type, UnitStrength.HitsLeft(state.Settings, unit)))]);

        for (int hits = 1; ledger.State.Units.Length > 0; hits++)
        {
            MatchUnit victim = CombatHits.NextVictim(ledger, ledger.State.Units)!;
            CombatHits.Apply(ledger, victim, new HitSource(cell, LossCause.Melee, null));
            Assert.Equal(units.Length - ledger.State.Units.Length, ladder[hits]);
        }

        Assert.Equal(units.Sum(unit => UnitStrength.HitsLeft(state.Settings, unit)), ladder.Length - 1);
    }

    /// <summary>The estimate's ladder, with attackers grouped by hex, destroys as many as return fire does in ranged combat.</summary>
    /// <param name="returnHits">The defenders that hit back.</param>
    [Theory]
    [InlineData(3)]
    [InlineData(7)]
    [InlineData(9)]
    [InlineData(11)]
    public void TheLadderByHexAgreesWithReturnFire(int returnHits)
    {
        var scene = new CombatScene(2);
        scene.Change(state => state with { Settings = state.Settings with { StepLosses = true } });
        HexCell target = scene.Land(0);
        HexCell[] from = [.. HexGrid.Disk(target, 1).Where(cell => cell != target && scene.Map.Hexes.ContainsKey(cell)).Order().Take(2)];
        MatchUnit[] attackers = [scene.Place(1, UnitType.Armor, from[0]), scene.Place(1, UnitType.Armor, from[1]), scene.Place(1, UnitType.Armor, from[1]), scene.Place(1, UnitType.Armor, from[1])];
        for (int defender = 0; defender < returnHits; defender++)
        {
            scene.Place(2, UnitType.Armor, target);
        }

        // The attackers miss and every defender hits back.
        (CombatLedger ledger, _) = scene.Ledger([.. Enumerable.Repeat(0.99, attackers.Length), .. Enumerable.Repeat(0.0, returnHits)]);
        RangedFire.Resolve(ledger, [.. attackers.Select(unit => new RangedAttack(unit.Id, target))]);

        var ladder = UnitStrength.DestroyedByHits([.. attackers.Select(unit => (Array.IndexOf(from, unit.Cell), unit.Type, UnitStrength.HitsLeft(scene.State.Settings, unit)))]);
        Assert.Equal(ladder[returnHits], ledger.Losses.Count);
        Assert.Equal(returnHits - ledger.Losses.Count, ledger.Damage.Count);
    }

    /// <summary>The rule texts carry the numbers of the map, and say nothing with the option off.</summary>
    /// <param name="mapId">The map.</param>
    /// <param name="threshold">The attrition threshold at High.</param>
    [Theory]
    [InlineData("global", 20)]
    [InlineData("western_europe", 5)]
    public void TheRuleTextsCarryTheMapsNumbers(string mapId, int threshold)
    {
        MapRules rules = GameMapLoader.ReadSummary(PackFolder.Root(), mapId).Rules!;
        MatchSettings on = PlainSettings.On with { Bonuses = PlainSettings.On.Bonuses with { Weather = BonusLevel.High } };
        var gates = new RuleTextGates(rules, on.Bonuses) { Settings = on, MapId = mapId };

        string losses = StrengthRuleText.StepLosses(gates)!;
        Assert.Contains($"infantry {StrengthPrices.RepairPrice(rules, on, UnitType.Infantry)}, armor {StrengthPrices.RepairPrice(rules, on, UnitType.Armor)}", losses, StringComparison.Ordinal);
        Assert.Contains("A damaged unit brings all its sub-units into a tactical battle, each with the hits the unit has left.", losses, StringComparison.Ordinal);
        Assert.Contains("brought all its sub-units, each with the hits the unit had left.", StrengthRuleText.BattleStepLosses(gates)!, StringComparison.Ordinal);
        string attrition = StrengthRuleText.Attrition(gates)!;
        Assert.Contains($"on {threshold} or lower", attrition, StringComparison.Ordinal);
        Assert.Contains($"at least {rules.NavalMinUrbanCells} intact city cells", attrition, StringComparison.Ordinal);

        string rank = StrengthRuleText.Rank(gates)!;
        Assert.Contains("Seasoned at 2, Veteran at 5, Old Guard at 10", rank, StringComparison.Ordinal);

        RuleTextGates off = gates with { Settings = PlainSettings.Off };
        Assert.Null(StrengthRuleText.StepLosses(off));
        Assert.Null(StrengthRuleText.BattleStepLosses(off));
        Assert.Null(StrengthRuleText.Attrition(off));
        Assert.Null(StrengthRuleText.Rank(off));
    }

    /// <summary>A commander reads the rank of its own units only, and only with step losses on.</summary>
    [Fact]
    public void RankReachesOnlyTheCommandersOwnUnits()
    {
        ConsultWorkspace workspace = Workspace(true);
        MatchUnit mine = workspace.State.Units.First(unit => unit.Owner == Owner.Of(workspace.Seat) && unit.Type != UnitType.Missile);
        MatchUnit enemy = workspace.State.Units.First(unit => unit.Owner.Seat is not null && unit.Owner != mine.Owner && unit.Type != UnitType.Missile);
        var records = workspace.State.ServiceRecords
            .SetItem(mine.Id, new ServiceRecord { FightsUnderFire = 5 })
            .SetItem(enemy.Id, new ServiceRecord { FightsUnderFire = 10 });
        var ranked = new ConsultWorkspace(workspace.Map, ConsultPreparation.Prepare(workspace.Map, workspace.State with { ServiceRecords = records, Settings = workspace.State.Settings with { FogOfWar = false } }, workspace.Seat, true), workspace.Seat);
        string Assess(ConsultWorkspace from, MatchUnit unit) => AssessUnitTool.Run(JsonNode.Parse($$"""{"unitId":"{{StoredText.Of(unit.Id)}}"}"""), from).ToJsonString();
        string Table(ConsultWorkspace from) => UnitStatusTable.Build(UnitAssessments.For(from), false, from.State.Settings.Bonuses, null, new HashSet<string>());

        Assert.Contains("\"rank\":\"Veteran\"", Assess(ranked, mine), StringComparison.Ordinal);
        Assert.DoesNotContain("\"rank\"", Assess(ranked, enemy), StringComparison.Ordinal);
        Assert.Contains("| Rank |", Table(ranked), StringComparison.Ordinal);
        Assert.Contains("| Veteran |", Table(ranked), StringComparison.Ordinal);
        Assert.DoesNotContain("Old Guard", Table(ranked), StringComparison.Ordinal);
        Assert.DoesNotContain("Rank", Table(Workspace(false)), StringComparison.Ordinal);
    }

    /// <summary>Unit Status has a Strength column only with the option on.</summary>
    [Fact]
    public void UnitStatusShowsStrengthOnlyWithTheOption()
    {
        string Table(bool stepLosses)
        {
            ConsultWorkspace workspace = Workspace(stepLosses);
            return UnitStatusTable.Build(UnitAssessments.For(workspace), false, workspace.State.Settings.Bonuses, null, new HashSet<string>());
        }

        Assert.Contains("Strength", Table(true), StringComparison.Ordinal);
        Assert.Contains("| 2/2 |", Table(true), StringComparison.Ordinal);
        Assert.DoesNotContain("Strength", Table(false), StringComparison.Ordinal);
    }
}
