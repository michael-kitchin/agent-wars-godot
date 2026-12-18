using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Tests.Board;

namespace AgentWars.Presentation.Tests.Battles.Planning;

/// <summary>Builds real battles for the tests of the planning code.</summary>
/// <remarks>
/// <para>Purpose: A rebuilt battle is only right when it answers as the host's does, so the tests start battles with the core and compare.</para>
/// <para>When to use: By the planning tests.</para>
/// <para>Expected outcome: A match state with a battle on a hex where seats 1 and 2 stand.</para>
/// <para>Exceptions: Fails the test when no battle can be placed.</para>
/// </remarks>
internal static class PlanningBattles
{
    /// <summary>The first seat, whose view the tests use.</summary>
    public static readonly SeatId One = new(1);

    /// <summary>Starts a battle between seat 1 and seat 2.</summary>
    /// <remarks>
    /// <para>Purpose: A scene with infantry, armor and a mercenary on each side, optionally with aircraft and ships on a port hex, and weather on or off.</para>
    /// <para>When to use: By the planning tests.</para>
    /// <para>Expected outcome: The state, with the battle active.</para>
    /// <para>Exceptions: Fails when the battle cannot be placed.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="weather">Whether weather is on.</param>
    /// <param name="port">Whether to fight on a hex with a seaport and an airport.</param>
    public static MatchState Start(GameMap map, bool weather, bool port)
    {
        MatchState opening = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai);
        opening = opening with { Settings = opening.Settings with { Bonuses = new MatchBonuses(BonusLevel.High, BonusLevel.High, weather ? BonusLevel.High : BonusLevel.Off, BonusLevel.Low, 3) } };
        foreach (HexCell cell in Candidates(map, port))
        {
            MatchState state = Stand(opening, cell, port);
            BattlePlacement placed = BattleStart.Place(map, state, cell, new BattleId("test-battle"), new SeededRandomSources());
            if (placed.Battle is { } battle && (!port || (battle.SubUnits.Any(unit => unit.Type == UnitType.Naval) && battle.SubUnits.Any(unit => unit.Type == UnitType.Air))))
            {
                return state with { Battle = battle };
            }
        }

        throw new InvalidOperationException("No battle could be placed.");
    }

    /// <summary>Makes the planning object of seat 1 for a state with a battle.</summary>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    public static BattlePlanning Rebuild(GameMap map, MatchState state)
    {
        BattleView view = BattleViews.For(map, state, One)!.View!;
        ImmutableArray<UnitBirth> births = [.. state.Units.Where(unit => unit.Owner == Owner.Of(One)).Select(unit => new UnitBirth(unit.Id, unit.Origin.StrategicCell, unit.Origin.Terrain, null, unit.FormedTurn))];
        return BattlePlanning.From(map, MatchViewProjection.For(map, state, One), view, births, One);
    }

    /// <summary>Lists the hexes to try for a battle.</summary>
    /// <param name="map">The map.</param>
    /// <param name="port">Whether the hex needs sea access.</param>
    private static IEnumerable<HexCell> Candidates(GameMap map, bool port) =>
        map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Plains && (!port || hex.HasSeaAccess)).Select(hex => hex.Cell).Order().Skip(port ? 0 : 40);

    /// <summary>Puts both sides' units on a hex.</summary>
    /// <param name="opening">The opening state.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="port">Whether aircraft and ships stand there too.</param>
    private static MatchState Stand(MatchState opening, HexCell cell, bool port)
    {
        int next = opening.Units.Length + 100;
        List<MatchUnit> added = [];
        foreach (int seat in new[] { 1, 2 })
        {
            Owner owner = Owner.Of(opening.Seats[seat - 1].Id);
            SideCode side = opening.Seats[seat - 1].Code;
            UnitType[] types = port ? [UnitType.Infantry, UnitType.Armor, UnitType.Infantry, UnitType.Air, UnitType.Naval] : [UnitType.Infantry, UnitType.Armor, UnitType.Infantry];
            foreach (UnitType type in types)
            {
                next++;
                added.Add(new MatchUnit(new UnitId(side, type, next), owner, cell, new UnitOrigin(cell, null, TerrainKind.Plains, false), next) { IsMercenary = added.Count % 3 == 2 });
            }
        }

        return opening with { Units = [.. opening.Units, .. added] };
    }
}
