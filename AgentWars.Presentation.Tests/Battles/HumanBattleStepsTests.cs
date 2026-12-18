using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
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

    /// <summary>A new beat starts from the carried marches of the units that are left, and the same beat keeps the drafts.</summary>
    /// <remarks>
    /// <para>Purpose: A march of a unit that the beat destroyed would make the planner refuse every order of the next beat.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewBeatCarriesTheMarchesOfLivingUnitsAndTheSameBeatKeepsDrafts()
    {
        BattleView view = View();
        HexCell goal = view.Hex;
        var living = new BeatMove(SubUnitId.TryParse(view.Units[0].Id)!.Value, goal);
        var destroyed = new BeatMove(SubUnitId.TryParse(view.Units[1].Id)!.Value, goal);
        BattleView after = view with { Units = view.Units.RemoveAt(1) };
        BattleDrafts held = BattleDrafts.Empty.With(new BeatFire(living.Unit, goal));

        BattleDrafts sameBeat = HumanBattleSteps.NextDrafts(held, [living], after.Beat, after);
        BattleDrafts newBeat = HumanBattleSteps.NextDrafts(held, [living, destroyed], after.Beat - 1, after);

        Assert.Equal(living.Unit, Assert.Single(sameBeat.Ranged).Unit);
        Assert.Empty(sameBeat.Moves);
        Assert.Equal(living, Assert.Single(newBeat.Moves));
        Assert.Empty(newBeat.Ranged);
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
