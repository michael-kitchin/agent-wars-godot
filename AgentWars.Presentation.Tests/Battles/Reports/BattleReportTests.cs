using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Battles.Reports;
using AgentWars.Presentation.Reports;
using AgentWars.Presentation.Tests.Battles.Planning;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Battles.Reports;

/// <summary>Tests the beat report, the tally, the end summary and the result sentence of a battle that a player fights.</summary>
/// <remarks>
/// <para>Purpose: Each text must say only what happened, and the tally must say when it missed something. The scene is a real battle that the core plays until sub-units are lost, so no loss is made up.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BattleReportTests(MapFixture maps)
{
    private static readonly Owner Player = Owner.Of(PlanningBattles.One);

    private static string SideName(Owner owner) => owner == Owner.Neutral ? "Neutral" : owner == Player ? "Gaul" : "Rome";

    /// <summary>Plays beats in which every unit fires at what it can, until something is lost.</summary>
    /// <param name="beats">Receives the view before each beat, the view after it and the playback.</param>
    private void Fight(List<(BattleView Before, BattleView After, BeatPlayback Playback)> beats)
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, false);
        var random = new SeededRandomSources();
        SeatId other = state.Battle!.Parties.Opposing.Seat!.Value;
        for (int index = 0; index < 30 && state.Battle is { } battle; index++)
        {
            BattleContext context = BattleContext.Of(map, state, battle);
            BeatOrders Fire(Owner owner) => BeatOrders.None with
            {
                Ranged = [.. battle.SubUnits.Where(unit => unit.Owner == owner).SelectMany(unit => RangedTargets.Legal(context, unit.Id).Where(cell => battle.SubUnits.Any(foe => foe.Cell == cell && foe.Owner != owner)).Take(1).Select(cell => new BeatFire(unit.Id, cell)))],
            };
            BattleView before = BattleViews.For(map, state, PlanningBattles.One)!.View!;
            BeatAttempt attempt = BattleBeat.Resolve(map, state, [(PlanningBattles.One, Fire(Player)), (other, Fire(Owner.Of(other)))], random);
            BeatResult result = attempt.Result ?? throw new InvalidOperationException(attempt.Failure);
            BeatPlayback playback = BeatPlayback.Build(context, attempt);
            state = result.State with { Battle = result.Battle };
            BattleView after = BattleViews.For(map, state, PlanningBattles.One)?.View ?? before;
            beats.Add((before, after, playback));
            if (playback.RangedRemoved.Length + playback.MeleeRemoved.Length + playback.AirRemoved.Length > 0)
            {
                return;
            }
        }

        throw new InvalidOperationException("No sub-unit was lost in thirty beats.");
    }

    /// <summary>The beat report has the loss sections with the turn report's cause words and no stand-in ID.</summary>
    [Fact]
    public void TheBeatReportHasTheLossSectionsAndNoStandInId()
    {
        List<(BattleView Before, BattleView After, BeatPlayback Playback)> beats = [];
        Fight(beats);
        (BattleView before, BattleView after, BeatPlayback playback) = beats[^1];

        ReportText? report = BeatReport.Build(new BeatReportInput(before, after, playback, PlanningBattles.One, [new SeatId(1), new SeatId(2)], SideName));

        Assert.NotNull(report);
        Assert.Contains(report.Sections, section => section.Title is "Your Losses" or "Rome Losses");
        string text = string.Concat(report.Sections.SelectMany(section => section.Lines).Select(line => line.Text));
        Assert.DoesNotContain("-i", text, StringComparison.Ordinal);
        Assert.Null(BeatReport.Build(new BeatReportInput(before, after, new BeatPlayback(), PlanningBattles.One, [new SeatId(1)], SideName)));
    }

    /// <summary>With no viewer, as for an observer, every loss section names its side.</summary>
    [Fact]
    public void AnObserversReportNamesEverySide()
    {
        List<(BattleView Before, BattleView After, BeatPlayback Playback)> beats = [];
        Fight(beats);
        (BattleView before, BattleView after, BeatPlayback playback) = beats[^1];

        ReportText report = BeatReport.Build(new BeatReportInput(before, after, playback, null, [new SeatId(1), new SeatId(2)], SideName))!;

        Assert.DoesNotContain(report.Sections, section => section.Title == "Your Losses");
        Assert.All(report.Sections, section => Assert.Contains(section.Title, (string[])["Gaul Losses", "Rome Losses", "Neutral Losses", "Updates"]));
    }

    /// <summary>A beat that only damaged sub-units has a report, which names each once under its side and groups more than three of a type.</summary>
    [Fact]
    public void ABeatWithDamageOnlyNamesEachSubUnitOnceUnderItsSide()
    {
        BattleView view = Viewed();
        SubUnitDamage[] hits = [Hit(1, Player), Hit(1, Player), .. Enumerable.Range(2, 4).Select(slot => Hit(slot, Player)), Hit(6, Owner.Of(new SeatId(2)))];
        var playback = new BeatPlayback { Damaged = [.. hits] };

        ReportText report = BeatReport.Build(new BeatReportInput(view, view, playback, PlanningBattles.One, [new SeatId(1), new SeatId(2)], SideName))!;
        ReportText observed = BeatReport.Build(new BeatReportInput(view, view, playback, null, [new SeatId(1), new SeatId(2)], SideName))!;

        Assert.Equal("Your Losses, Rome Losses", string.Join(", ", report.Sections.Select(section => section.Title)));
        Assert.Equal("Damaged: 5x Infantry", Assert.Single(report.Sections[0].Lines).Text);
        Assert.StartsWith("Damaged: ", Assert.Single(report.Sections[1].Lines).Text, StringComparison.Ordinal);
        Assert.Equal("Gaul Losses, Rome Losses", string.Join(", ", observed.Sections.Select(section => section.Title)));
    }

    /// <summary>A sub-unit damaged and destroyed in one beat is told of only as destroyed.</summary>
    [Fact]
    public void ASubUnitDestroyedInTheSameBeatIsNotListedAsDamaged()
    {
        BattleView view = Viewed();
        SubUnitDamage hit = Hit(1, Player);
        var gone = new SubUnit(hit.Unit, hit.Owner, UnitType.Infantry, hit.Cell);
        var playback = new BeatPlayback { Damaged = [hit], RangedRemoved = [gone] };

        ReportText? report = BeatReport.Build(new BeatReportInput(view, view, playback, PlanningBattles.One, [new SeatId(1)], SideName));

        Assert.DoesNotContain(
            report?.Sections.SelectMany(section => section.Lines).Select(line => line.Text) ?? [],
            text => text.StartsWith("Damaged", StringComparison.Ordinal));
    }

    /// <summary>A view of a fresh battle.</summary>
    private BattleView Viewed()
    {
        GameMap map = maps.Map("western_europe");
        return BattleViews.For(map, PlanningBattles.Start(map, false, false), PlanningBattles.One)!.View!;
    }

    /// <summary>A damage row of one infantry sub-unit.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="owner">The owner.</param>
    private static SubUnitDamage Hit(int slot, Owner owner) =>
        new(new SubUnitId(new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Infantry, 1), slot), owner, default);

    /// <summary>The tally counts the lost and destroyed units once, and a repeated beat changes nothing.</summary>
    [Fact]
    public void TheTallyCountsOnceAndARepeatedBeatChangesNothing()
    {
        List<(BattleView Before, BattleView After, BeatPlayback Playback)> beats = [];
        Fight(beats);
        BattleTally tally = BattleTally.Empty;
        foreach ((BattleView before, _, BeatPlayback playback) in beats)
        {
            tally = tally.Saw(before.Beat).Fought(before, playback);
        }

        BattleTally again = tally.Fought(beats[^1].Before, beats[^1].Playback).Saw(beats[^1].Before.Beat);
        int removed = beats.SelectMany(beat => beat.Playback.AirRemoved.Concat(beat.Playback.RangedRemoved).Concat(beat.Playback.MeleeRemoved)).Select(unit => unit.Id).Distinct().Count();

        Assert.Equal(removed, tally.Lost.Values.Sum(set => set.Count));
        Assert.Equal(tally, again);
        Assert.False(tally.Incomplete);
        Assert.Equal(beats[^1].Before.Beat, tally.LastPlayed);
    }

    /// <summary>A late first view or a jump of beats marks the tally incomplete.</summary>
    [Fact]
    public void ALateViewOrAMissedBeatMarksTheTallyIncomplete()
    {
        Assert.False(BattleTally.Empty.Saw(1).Saw(2).Saw(2).Incomplete);
        Assert.True(BattleTally.Empty.Saw(3).Incomplete);
        Assert.True(BattleTally.Empty.Saw(1).Saw(3).Incomplete);
    }

    /// <summary>The summary words are exact in one case and many, and say since which beat after a missed beat.</summary>
    [Fact]
    public void TheSummaryWordsAreExactAndSayWhenTheTallyIsIncomplete()
    {
        SubUnitId Id(int number) => new(new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Infantry, number), 1);
        Owner foe = Owner.Of(new SeatId(2));
        var tally = new BattleTally
        {
            FirstSeen = 1,
            LastSeen = 6,
            LastPlayed = 6,
            Lost = ImmutableDictionary<Owner, ImmutableHashSet<SubUnitId>>.Empty.Add(Player, [Id(1)]).Add(foe, [Id(2), Id(3)]),
            Destroyed = ImmutableDictionary<Owner, ImmutableHashSet<SubUnitId>>.Empty.Add(Player, [Id(2), Id(3)]).Add(foe, [Id(1)]),
        };

        BattleSummaryText exact = BattleSummary.Build(tally, Player, SideName);
        BattleSummaryText late = BattleSummary.Build(tally with { FirstSeen = 3, Incomplete = true }, Player, SideName);

        Assert.Equal("Battle summary", exact.Title);
        Assert.Equal(["Beats fought: 6", "You: 1 sub-unit lost, 2 destroyed", "Rome: 2 sub-units lost, 1 destroyed"], exact.Lines);
        Assert.Contains("Losses since beat 3:", late.Lines);
    }

    /// <summary>A battle left before any beat says so, and one with no playback seen leaves the losses out.</summary>
    [Fact]
    public void ALeftBattleSaysNoBeatsAndAnUnseenOneLeavesTheLossesOut()
    {
        Assert.Equal(["No beats fought."], BattleSummary.Build(BattleTally.Empty.Saw(1), Player, SideName).Lines);
        BattleSummaryText unseen = BattleSummary.Build(BattleTally.Empty.Saw(4), Player, SideName);
        Assert.Equal(["Beats fought: 3"], unseen.Lines);
    }

    /// <summary>The result sentence follows the units that are left.</summary>
    [Fact]
    public void TheResultSentenceFollowsTheUnitsLeft()
    {
        Owner foe = Owner.Of(new SeatId(2));

        Assert.Equal("You win!", HumanBattleResult.Of([Player, Player], Player));
        Assert.Equal("You lose.", HumanBattleResult.Of([foe], Player));
        Assert.Equal("All units destroyed.", HumanBattleResult.Of([], Player));
        Assert.Null(HumanBattleResult.Of([Player, foe], Player));
    }
}
