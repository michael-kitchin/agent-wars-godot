using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Checks the resolution of air strikes, anti-air fire and counter-fire.</summary>
/// <remarks>
/// <para>Purpose: Ports the strike cases of the reference and adds the cases that the recordings never reach.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The strike, anti-air and counter-fire dice are drawn in the reference's order, and losses name the target hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AirStrikesTests
{
    /// <summary>The state of one strike scenario.</summary>
    /// <remarks>
    /// <para>Purpose: A target hex with a city and an airport, a base next to it for seat 2, and its air units.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Ledger">The ledger.</param>
    /// <param name="Target">The target hex.</param>
    /// <param name="Base">The base of the strikers.</param>
    /// <param name="Source">The scripted source.</param>
    private sealed record Scene(CombatLedger Ledger, HexCell Target, HexCell Base, ScriptedRandomSource Source);

    /// <summary>Builds the scene.</summary>
    /// <remarks>
    /// <para>Purpose: Removes the opening units so that only the scenario's units stand, and gives the target and the base their infrastructure counts.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: A scene with no units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="faces">The faces the dice will show, one for each draw. The last one repeats.</param>
    private static Scene Start(params double[] faces)
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell target = fixture.Map.FeatureCells.Keys.Order().First(hex => CellFeatures.Count(fixture.Map, fixture.State, hex) is { UrbanCells: > 0, Airports: > 0 });
        HexCell from = HexGrid.Disk(target, 1).First(cell => cell != target && fixture.Map.Hexes.ContainsKey(cell));
        MatchState state = fixture.State with
        {
            Units = [],
            Infrastructure = fixture.State.Infrastructure.SetItem(target, CellFeatures.Count(fixture.Map, fixture.State, target)).SetItem(from, new HexInfrastructure(1, 1, 1)),
        };
        var source = new ScriptedRandomSource([.. faces.Select(face => face is >= 1 and <= 20 ? (face - 0.5) / CombatValues.DieSides : face)]);
        return new Scene(new CombatLedger(fixture.Map, state, source), target, from, source);
    }

    /// <summary>Adds a unit of a seat to the scene.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the setup.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The unit, already in the ledger's state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The scene.</param>
    /// <param name="seat">The seat number, 1 or 2.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="cell">Where it stands.</param>
    /// <param name="number">Its number.</param>
    private static MatchUnit Add(Scene scene, int seat, UnitType type, HexCell cell, int number)
    {
        MatchState state = scene.Ledger.State;
        MatchUnit unit = MercenaryFixture.Unit(state, Owner.Of(new SeatId(seat)), state.Seats[seat - 1].Code, type, cell, number);
        scene.Ledger.State = state with { Units = [.. state.Units, unit] };
        return unit;
    }

    /// <summary>A hit on a city rubbles up to the map's number of cells, drawing one pick for each, and counter-fire that misses keeps the striker.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the picks of a strike on infrastructure and the counter-fire that always follows.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One strike die, one draw for each pick, one counter-fire die.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHitOnACityRubblesCellsAndDrawsCounterFire()
    {
        Scene scene = Start(1, 0.0, 0.0, 0.0, 0.0, 20);
        MatchUnit striker = Add(scene, 2, UnitType.Air, scene.Base, 1);
        int urban = CellFeatures.Count(scene.Ledger.Map, scene.Ledger.State, scene.Target).UrbanCells;
        int perHit = Math.Min(scene.Ledger.Map.Profile.Rules.StrategicStrikeUrbanCells, urban);
        AirStrikes.Resolve(scene.Ledger, [new AirStrike(striker.Id, scene.Target, StrikeTarget.Urban)]);
        Assert.Equal(urban - perHit, CellFeatures.Count(scene.Ledger.Map, scene.Ledger.State, scene.Target).UrbanCells);
        Assert.Equal(1 + perHit + 1, scene.Source.Draws);
        Assert.Equal([DieRollKind.AirStrike, DieRollKind.CounterFire], scene.Ledger.AirDice.Select(roll => roll.Kind));
        Assert.Equal(new InfrastructureLoss(scene.Target, StrikeTarget.Urban, perHit, 0, striker.Owner), Assert.Single(scene.Ledger.InfrastructureLosses));
        Assert.Equal((striker.Id, scene.Target, perHit), Assert.Single(scene.Ledger.StrikeCityCells));
        Assert.False(scene.Ledger.Fought[striker.Id]);
        Assert.Contains(scene.Ledger.State.Units, unit => unit.Id == striker.Id);
    }

    /// <summary>Counter-fire at or below its number removes the striker, and the loss names the target hex.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the loss row of a striker.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A miss on the strike, then a counter-fire hit of 7 on an airport strike.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CounterFireRemovesTheStrikerAtTheTargetHex()
    {
        Scene scene = Start(20, 7);
        MatchUnit striker = Add(scene, 2, UnitType.Air, scene.Base, 1);
        AirStrikes.Resolve(scene.Ledger, [new AirStrike(striker.Id, scene.Target, StrikeTarget.Airport)]);
        UnitLoss loss = Assert.Single(scene.Ledger.Losses);
        Assert.Equal((striker.Id, scene.Target), (loss.Unit, loss.Cell));
        Assert.Equal(7, scene.Ledger.AirDice[1].Threshold);
        Assert.Empty(scene.Ledger.InfrastructureLosses);
    }

    /// <summary>A strike at the striker's own airport rolls counter-fire and loses the striker once.</summary>
    /// <remarks>
    /// <para>Purpose: A destroyed airport takes every air unit there, and the counter-fire die is still rolled.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One loss row for the striker, two dice, and the airport lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrikeAtTheOwnAirportLosesTheStrikerOnce()
    {
        Scene scene = Start(1, 0.0, 1);
        scene.Ledger.State = scene.Ledger.State with { Infrastructure = scene.Ledger.State.Infrastructure.SetItem(scene.Target, new HexInfrastructure(1, 1, 1)) };
        MatchUnit striker = Add(scene, 2, UnitType.Air, scene.Target, 1);
        AirStrikes.Resolve(scene.Ledger, [new AirStrike(striker.Id, scene.Target, StrikeTarget.Airport)]);
        UnitLoss loss = Assert.Single(scene.Ledger.Losses);
        Assert.Equal((striker.Id, LossCause.AirBaseLost), (loss.Unit, loss.Cause));
        Assert.Equal([DieRollKind.AirStrike, DieRollKind.CounterFire], scene.Ledger.AirDice.Select(roll => roll.Kind));
        Assert.Equal(1, Assert.Single(scene.Ledger.InfrastructureLosses).AirUnits);
    }

    /// <summary>A strike whose airport a missile destroyed draws nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A strike is checked again, so an earlier step that makes it illegal skips it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No die is rolled and the striker stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrikeFromADestroyedAirportDrawsNothing()
    {
        Scene scene = Start(1);
        MatchUnit striker = Add(scene, 2, UnitType.Air, scene.Base, 1);
        scene.Ledger.State = scene.Ledger.State with { Infrastructure = scene.Ledger.State.Infrastructure.SetItem(scene.Base, new HexInfrastructure(0, 0, 0)) };
        AirStrikes.Resolve(scene.Ledger, [new AirStrike(striker.Id, scene.Target, StrikeTarget.Urban)]);
        Assert.Equal(0, scene.Source.Draws);
        Assert.Empty(scene.Ledger.AirDice);
    }

    /// <summary>The defender that the strike killed still rolls anti-air, and a hit takes the striker.</summary>
    /// <remarks>
    /// <para>Purpose: The defenders are listed before any casualty.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A strike die, an anti-air die from the dead armor, and the striker lost to anti-air at the target.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheKilledDefenderStillFires()
    {
        Scene scene = Start(1, 1);
        MatchUnit striker = Add(scene, 2, UnitType.Air, scene.Base, 1);
        MatchUnit armor = Add(scene, 1, UnitType.Armor, scene.Target, 1);
        AirStrikes.Resolve(scene.Ledger, [new AirStrike(striker.Id, scene.Target, StrikeTarget.Units)]);
        Assert.Equal([DieRollKind.AirStrike, DieRollKind.AntiAir], scene.Ledger.AirDice.Select(roll => roll.Kind));
        Assert.Equal([armor.Id, striker.Id], scene.Ledger.Losses.Select(loss => loss.Unit));
        Assert.Equal(striker.Id, scene.Ledger.StrikeKills[armor.Id]);
        Assert.True(scene.Ledger.Fought[striker.Id] && scene.Ledger.Fought[armor.Id]);
        Assert.Equal(scene.Target, scene.Ledger.Losses[1].Cell);
    }

    /// <summary>A defender that sits out the fight does not fire.</summary>
    /// <remarks>
    /// <para>Purpose: Armor carried by an enemy air unit neither fires nor is a victim.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the carrier rolls anti-air, and the passenger is not hit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADefenderThatSitsOutDoesNotFire()
    {
        Scene scene = Start(1, 20);
        MatchUnit striker = Add(scene, 2, UnitType.Air, scene.Base, 1);
        MatchUnit carrier = Add(scene, 1, UnitType.Air, scene.Target, 1);
        MatchUnit passenger = Add(scene, 1, UnitType.Armor, scene.Target, 1);
        scene.Ledger.State = scene.Ledger.State with { Units = [.. scene.Ledger.State.Units.Select(unit => unit.Id == passenger.Id ? unit with { Carrier = carrier.Id } : unit)] };
        AirStrikes.Resolve(scene.Ledger, [new AirStrike(striker.Id, scene.Target, StrikeTarget.Units)]);
        Assert.Equal([UnitType.Air, UnitType.Air], scene.Ledger.AirDice.Select(roll => roll.Unit ?? UnitType.Missile).Take(2));
        Assert.Equal([DieRollKind.AirStrike, DieRollKind.AntiAir], scene.Ledger.AirDice.Select(roll => roll.Kind));
        Assert.DoesNotContain(scene.Ledger.Losses, loss => loss.Unit == passenger.Id && loss.Cause == LossCause.AirStrike);
    }

    /// <summary>An armored passenger of a carrier shot down earlier in the phase rolls anti-air and can be the victim.</summary>
    /// <remarks>
    /// <para>Purpose: The cargo of a lost carrier is removed after the last strike, so it counts as an ordinary unit until then.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The second strike kills the armor, which rolls an anti-air die. The armor is lost as a victim and not as cargo.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePassengerOfALostCarrierIsAnOrdinaryUnitUntilThePhaseEnds()
    {
        Scene scene = Start(1, 20, 1, 20);
        MatchUnit first = Add(scene, 2, UnitType.Air, scene.Base, 1);
        MatchUnit second = Add(scene, 2, UnitType.Air, scene.Base, 2);
        MatchUnit carrier = Add(scene, 1, UnitType.Air, scene.Target, 1);
        MatchUnit passenger = Add(scene, 1, UnitType.Armor, scene.Target, 1);
        scene.Ledger.State = scene.Ledger.State with { Units = [.. scene.Ledger.State.Units.Select(unit => unit.Id == passenger.Id ? unit with { Carrier = carrier.Id } : unit)] };
        AirStrikes.Resolve(scene.Ledger, [new AirStrike(first.Id, scene.Target, StrikeTarget.Units), new AirStrike(second.Id, scene.Target, StrikeTarget.Units)]);
        Assert.Equal([(carrier.Id, LossCause.AirStrike), (passenger.Id, LossCause.AirStrike)], scene.Ledger.Losses.Select(loss => (loss.Unit, loss.Cause)));
        Assert.Contains(scene.Ledger.AirDice, roll => roll.Kind == DieRollKind.AntiAir && roll.Unit == UnitType.Armor);
        Assert.Empty(scene.Ledger.LostCarriers);
    }

    /// <summary>A defender that the strike destroys fires back with its own acclimation tags.</summary>
    /// <remarks>
    /// <para>Purpose: The reference looked the tags of the destroyed defender up after it had deleted the unit, so an acclimated armored unit took the snow penalty. The port gives every shot its tags.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Armor born in a snowy place, in snow, rolls the same number whether the strike destroyed it or missed. An armored unit without the tag rolls 3 less at the low level, which proves the weather counts here.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADestroyedDefenderFiresBackWithItsOwnWeatherTags()
    {
        // Low weather costs armor 3 in snow unless it has the snow tag, so a tagged unit rolls the printed number and an untagged one 3 less.
        int Threshold(bool strikeHits, bool tagged)
        {
            Scene plain = Start(strikeHits ? 1 : 20, 20);
            ImmutableArray<WeatherMonth> year = [.. Enumerable.Repeat(new WeatherMonth(WeatherState.Snow, false), 12)];
            GameMap snowy = plain.Ledger.Map with { Weather = new Dictionary<HexCell, ImmutableArray<WeatherMonth>> { [plain.Target] = year }.ToFrozenDictionary() };
            Scene scene = plain with { Ledger = new CombatLedger(snowy, plain.Ledger.State with { Settings = plain.Ledger.State.Settings with { Bonuses = MatchBonuses.Off with { Weather = BonusLevel.Low } } }, plain.Source) };
            MatchUnit striker = Add(scene, 2, UnitType.Air, scene.Base, 1);
            MatchUnit armor = Add(scene, 1, UnitType.Armor, scene.Target, 1);
            HexCell birth = tagged ? scene.Target : scene.Base;
            scene.Ledger.State = scene.Ledger.State with { Units = [.. scene.Ledger.State.Units.Select(unit => unit.Id == armor.Id ? unit with { Origin = unit.Origin with { StrategicCell = birth } } : unit)] };
            AirStrikes.Resolve(scene.Ledger, [new AirStrike(striker.Id, scene.Target, StrikeTarget.Units)]);
            Assert.Equal(strikeHits, scene.Ledger.Losses.Any(loss => loss.Unit == armor.Id));
            return scene.Ledger.AirDice.Single(roll => roll.Kind == DieRollKind.AntiAir).Threshold;
        }

        int survivor = Threshold(strikeHits: false, tagged: true);
        Assert.Equal(survivor, Threshold(strikeHits: true, tagged: true));
        Assert.Equal(survivor - 3, Threshold(strikeHits: false, tagged: false));
        Assert.Equal(survivor - 3, Threshold(strikeHits: true, tagged: false));
    }

    /// <summary>An urban strike on a fully fortified hex strips fortifications and rubbles nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's fortified strike case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The picks strip fortifications, no cell becomes rubble, and the loss is tallied for the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUrbanStrikeOnAFortifiedHexStripsFortificationsAndRubblesNothing()
    {
        Scene scene = Start(1, 0.5, 0.5, 0.5, 0.5, 20);
        HexCell[] cells = [.. CellFeatures.Of(scene.Ledger.Map, scene.Target).Where(cell => CellFeatures.Now(scene.Ledger.Map, scene.Ledger.State, cell).IsUrban)];
        scene.Ledger.State = scene.Ledger.State with { FortifiedCells = scene.Ledger.State.FortifiedCells.SetItem(scene.Target, [.. cells]) };
        MatchUnit striker = Add(scene, 2, UnitType.Air, scene.Base, 1);
        AirStrikes.Resolve(scene.Ledger, [new AirStrike(striker.Id, scene.Target, StrikeTarget.Urban)]);
        int stripped = Math.Min(scene.Ledger.Map.Profile.Rules.StrategicStrikeUrbanCells, cells.Length);
        Assert.Equal(stripped, scene.Ledger.FortificationsLost[scene.Target]);
        Assert.Equal(cells.Length - stripped, scene.Ledger.State.FortifiedCells[scene.Target].Count);
        Assert.Empty(scene.Ledger.State.Rubble);
        Assert.Empty(scene.Ledger.InfrastructureLosses);
    }
}
