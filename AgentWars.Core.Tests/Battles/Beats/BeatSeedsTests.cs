using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Tests of the seeds of a beat and of the parent sync that follows a phase.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>tacticalCombatSeed</c>, <c>tacticalSubUnitLayoutSeed32</c> and the roster sync.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BeatSeedsTests
{
    /// <summary>Sums the match seed, the turn, the beat and the layout hash.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's seed formula.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The seed equals the formula and does not depend on the order of the sub-units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCombatSeedAddsTheTurnTheBeatAndTheLayout()
    {
        var world = BattleWorld.Start();
        SubUnit first = BattleWorld.Sub(world.Human, UnitType.Infantry, 1, world.Core[0]);
        SubUnit second = BattleWorld.Sub(world.Ai, UnitType.Armor, 2, world.Core[1]);
        Battle battle = world.With(first, second).Battle with { Beat = 3 };
        string layout = string.Join('|', new[] { $"{first.Id}:{first.Cell}", $"{second.Id}:{second.Cell}" }.Order(StringComparer.Ordinal));
        uint expected = unchecked(world.State.Seed + (7919u * (uint)battle.StrategicTurn) + (104729u * 3u) + StableHash.Of(layout));

        Assert.Equal(expected, BeatSeeds.Combat(world.State, battle));
        Assert.Equal(BeatSeeds.Combat(world.State, battle), BeatSeeds.Combat(world.State, battle with { SubUnits = [.. battle.SubUnits.Reverse()] }));
        Assert.Equal(unchecked(world.State.Seed + (7919u * (uint)battle.StrategicTurn) + (104729u * 3u)), BeatSeeds.Combat(world.State, battle, false));
    }

    /// <summary>Wraps the seed to 32 bits and hashes the layout as the reference does.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalCombatSeed</c> case with its numbers, and the empty layout the reference's comment names.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The seeds equal the reference's numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSeedWrapsTo32BitsAndTheLayoutHashesAsTheReferenceDoes()
    {
        var world = BattleWorld.Start();
        Battle empty = world.With().Battle;
        Assert.Equal(330026u, BeatSeeds.Combat(world.State with { Seed = 1 }, empty with { StrategicTurn = 2, Beat = 3 }, false));
        Assert.Equal(7918u, BeatSeeds.Combat(world.State with { Seed = uint.MaxValue }, empty with { StrategicTurn = 1, Beat = 0 }, false));
        Assert.Equal(6957787u, 330026u + StableHash.Of("a:x|b:y"));
        Assert.Equal(2166136261u, BeatSeeds.Layout([]));
    }

    /// <summary>Deletes a carrier's parent and the cargo parent with it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's transport outcome for a lost carrier.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Both parents are destroyed, the carrier first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALostCarrierParentTakesItsCargoParentWithIt()
    {
        var world = BattleWorld.Start();
        MatchUnit template = world.State.Units.First(unit => unit.Owner == world.Human);
        UnitId shipId = BattleWorld.Id(UnitType.Naval, 90).Parent;
        UnitId landId = BattleWorld.Id(UnitType.Infantry, 91).Parent;
        MatchUnit ship = template with { Id = shipId };
        MatchUnit land = template with { Id = landId, Carrier = shipId };
        MatchState state = world.State with { Units = [.. world.State.Units, ship, land] };
        SubUnit sub = new(new SubUnitId(shipId, 1), world.Human, UnitType.Naval, world.Center);

        (MatchState after, ImmutableArray<MatchUnit> destroyed) = ParentLoss.Sync(state, [sub], []);

        Assert.Equal([shipId, landId], destroyed.Select(unit => unit.Id));
        Assert.DoesNotContain(after.Units, unit => unit.Id == shipId || unit.Id == landId);
    }
}
