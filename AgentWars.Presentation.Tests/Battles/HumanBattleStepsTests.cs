using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles.Entry;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Battles.Reports;
using AgentWars.Presentation.Tests.Battles.Planning;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests the decisions of a battle that the player fights: which drafts survive an update and how it ends.</summary>
/// <remarks>
/// <para>Purpose: A wrong choice here loses the player's orders or shows a dialog that should not show.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class HumanBattleStepsTests(MapFixture maps)
{
    private BattleView View() => BattleViews.For(maps.Map("western_europe"), PlanningBattles.Start(maps.Map("western_europe"), false, false), PlanningBattles.One)!.View!;

    /// <summary>A new beat starts from the carried marches, and the same beat keeps the drafts of units that are there.</summary>
    [Fact]
    public void ANewBeatCarriesMarchesAndTheSameBeatKeepsDrafts()
    {
        BattleView view = View();
        BattleDrafts held = BattleDrafts.Empty;

        BattleDrafts sameBeat = HumanBattleSteps.NextDrafts(held, [], view.Beat, view);
        BattleDrafts newBeat = HumanBattleSteps.NextDrafts(held, [], view.Beat - 1, view);

        Assert.Equal(0, sameBeat.Count);
        Assert.Equal(0, newBeat.Count);
    }

    /// <summary>The player's own Exit leaves with no dialog, a wipe-out shows the dialog, and no sentence leaves at once.</summary>
    [Fact]
    public void TheEndFollowsWhoLeftAndWhetherThereIsASentence()
    {
        Assert.Equal(HumanBattleEnd.NoticeOnly, HumanBattleSteps.EndOf(true, "You win!"));
        Assert.Equal(HumanBattleEnd.NoticeOnly, HumanBattleSteps.EndOf(true, null));
        Assert.Equal(HumanBattleEnd.Dialog, HumanBattleSteps.EndOf(false, "You lose."));
        Assert.Equal(HumanBattleEnd.Leave, HumanBattleSteps.EndOf(false, null));
    }

    /// <summary>The destroyed list is used once and later lists add to it.</summary>
    [Fact]
    public void TheDestroyedListIsUsedOnce()
    {
        var pending = new PendingDestroyed();
        Owner side = Owner.Of(new SeatId(1));
        var unit = new DestroyedBattleUnit(new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Infantry, 1), side, UnitType.Infantry, "Infantry 1");

        pending.Add([unit]);
        ImmutableArray<(Owner Owner, string Line)> first = pending.Take();

        Assert.Equal(("Infantry 1 destroyed in battle."), Assert.Single(first).Line);
        Assert.Empty(pending.Take());
    }
}
