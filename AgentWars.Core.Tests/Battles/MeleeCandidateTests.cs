using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Offers;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Combat;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests of the melee candidates, ported from the reference's own tests.</summary>
/// <remarks>
/// <para>Purpose: The hexes where melee would take place, their parties and the summary of each party's units.</para>
/// <para>When to use: Part of the targeted checks of the battle rules.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MeleeCandidateTests
{
    private static PausedTurn Pause(CombatScene scene, RememberingRandomSources random) =>
        StrategicTurn.ResolveToMelee(scene.State, scene.Map, new Dictionary<SeatId, OrderSet>(), random, ImmutableHashSet<SeatId>.Empty);

    private static RememberingRandomSources Sources() => new(new SeededRandomSources());

    private static string SummaryOf(MeleeCandidate candidate, Owner owner) => candidate.Parties.Single(party => party.Owner == owner).Summary;

    [Fact]
    public void OnlyHexesWithTwoOrMoreOwnersAreCandidates()
    {
        var scene = new CombatScene([SeatKind.Human, SeatKind.Ai]);
        scene.Place(1, UnitType.Infantry, scene.Land(5));
        scene.Place(2, UnitType.Infantry, scene.Land(5));
        scene.Place(2, UnitType.Armor, scene.Land(6));

        PausedTurn pause = Pause(scene, Sources());

        Assert.Equal([scene.Land(5)], pause.Candidates.Select(candidate => candidate.Cell));
    }

    [Fact]
    public void ALoneOwnerMakesNoCandidate()
    {
        var scene = new CombatScene([SeatKind.Human, SeatKind.Ai]);
        scene.Place(1, UnitType.Infantry, scene.Land(5));

        Assert.Empty(Pause(scene, Sources()).Candidates);
    }

    [Fact]
    public void ASummaryOmitsZerosAndKeepsAStableOrder()
    {
        var scene = new CombatScene([SeatKind.Human, SeatKind.Ai]);
        foreach (UnitType type in new[] { UnitType.Air, UnitType.Infantry, UnitType.Infantry, UnitType.Armor })
        {
            scene.Place(1, type, scene.Land(5));
        }

        scene.Place(2, UnitType.Armor, scene.Land(5));

        MeleeCandidate candidate = Pause(scene, Sources()).Candidates.Single();

        Assert.Equal("1 air, 1 armor, 2 infantry", SummaryOf(candidate, scene.OwnerOf(1)));
    }

    [Fact]
    public void EachHexCountsOnlyItsOwnUnits()
    {
        var scene = new CombatScene([SeatKind.Human, SeatKind.Ai]);
        scene.Place(1, UnitType.Infantry, scene.Land(5));
        scene.Place(2, UnitType.Armor, scene.Land(5));
        scene.Place(1, UnitType.Armor, scene.Land(6));
        scene.Place(2, UnitType.Infantry, scene.Land(6));
        scene.Place(2, UnitType.Infantry, scene.Land(6));

        ImmutableArray<MeleeCandidate> candidates = Pause(scene, Sources()).Candidates;

        Assert.Equal(2, candidates.Length);
        Assert.Equal("1 infantry", SummaryOf(candidates[0], scene.OwnerOf(1)));
        Assert.Equal("1 armor", SummaryOf(candidates[0], scene.OwnerOf(2)));
        Assert.Equal("1 armor", SummaryOf(candidates[1], scene.OwnerOf(1)));
        Assert.Equal("2 infantry", SummaryOf(candidates[1], scene.OwnerOf(2)));
    }

    [Fact]
    public void NothingIsOfferedWhenThereAreNoCandidates()
    {
        var scene = new CombatScene([SeatKind.Human, SeatKind.Ai]);
        scene.Place(1, UnitType.Infantry, scene.Land(5));
        RememberingRandomSources random = Sources();

        BattleOfferSet offers = BattleOffers.For(scene.Map, Pause(scene, random), new BattleSettings(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi), random);

        Assert.False(offers.Pauses);
        Assert.Empty(offers.Seats.Single().Rows);
    }

    [Fact]
    public void PartiesGoInSeatOrderWithNeutralLastAndOnlyAHumanAndOneOtherAreEligible()
    {
        var scene = new CombatScene([SeatKind.Human, SeatKind.Ai, SeatKind.Ai]);
        scene.Place(2, UnitType.Armor, scene.Land(5));
        scene.Place(3, UnitType.Infantry, scene.Land(5));
        scene.Place(1, UnitType.Infantry, scene.Land(5));
        scene.Place(1, UnitType.Infantry, scene.Land(6));
        scene.Place(0, UnitType.Infantry, scene.Land(6));
        scene.Place(2, UnitType.Armor, scene.Land(7));
        scene.Place(3, UnitType.Armor, scene.Land(7));
        RememberingRandomSources random = Sources();
        PausedTurn pause = Pause(scene, random);

        BattleOfferSet offers = BattleOffers.For(scene.Map, pause, new BattleSettings(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi), random);

        Owner[] three = [.. pause.Candidates[0].Parties.Select(party => party.Owner)];
        Assert.Equal([scene.OwnerOf(1), scene.OwnerOf(2), scene.OwnerOf(3)], three);
        Assert.Equal([scene.OwnerOf(1), Owner.Neutral], pause.Candidates[1].Parties.Select(party => party.Owner));
        Assert.Equal([scene.OwnerOf(2), scene.OwnerOf(3)], pause.Candidates[2].Parties.Select(party => party.Owner));
        OfferRow[] rows = [.. offers.Seats.Single().Rows];
        Assert.False(rows[0].Eligible);
        Assert.False(rows[2].Eligible);
        Assert.Equal(3, rows.Length);
    }
}
