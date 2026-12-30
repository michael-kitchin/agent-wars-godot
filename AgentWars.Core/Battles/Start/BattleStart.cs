using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Start;

/// <summary>The result of placing a battle.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>{ snapshot, skippedParentDisplayNames, failureReason }</c>.</para>
/// <para>When to use: Returned by <see cref="BattleStart.Place"/>.</para>
/// <para>Expected outcome: A battle or a failure text, never both.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Battle">The battle with its sub-units placed, or null.</param>
/// <param name="Failure">The reference's text of why no battle was made, or null.</param>
/// <param name="Skipped">The number of parents that could not place every sub-unit.</param>
public sealed record BattlePlacement(Battle? Battle, string? Failure, int Skipped);

/// <summary>Places the sub-units of a battle on the cells of a hex.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>computeTacticalBattleSnapshot</c>. The units of the two sides in a hex become sub-units, each on a core cell: the defender on fortified cells first, the others by the side they entered from, and missiles on urban or rubble cells.</para>
/// <para>When to use: When a battle starts, and when the strategic phase probes a hex for a battle.</para>
/// <para>Expected outcome: A pure function of the map, the match and the draws. The draws use the placement purpose.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleStart
{
    /// <summary>The text of the failure when no battle can be made in a hex that is not a strategic cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording.</para>
    /// <para>When to use: By tests and the host's refusals.</para>
    /// <para>Expected outcome: Fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotStrategic = "Not a res1 hex index.";

    /// <summary>The text of the failure when the match is not in planning.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording.</para>
    /// <para>When to use: By tests and the host's refusals.</para>
    /// <para>Expected outcome: Fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotPlanning = "Tactical battles can only start during strategic planning.";

    /// <summary>The text of the failure when the hex is not on the map.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording.</para>
    /// <para>When to use: By tests and the host's refusals.</para>
    /// <para>Expected outcome: Fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string UnknownHex = "Unknown strategic hex.";

    /// <summary>The text of the failure when the hex does not hold two sides.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording.</para>
    /// <para>When to use: By tests and the host's refusals.</para>
    /// <para>Expected outcome: Fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotContested = "Hex is not contested by exactly two sides.";

    /// <summary>The text of the failure when nothing could be placed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording.</para>
    /// <para>When to use: By tests and the host's refusals.</para>
    /// <para>Expected outcome: Fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NothingPlaced = "No tactical sub-units could be placed for this battle.";

    /// <summary>The text of the failure when only one side could be placed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording.</para>
    /// <para>When to use: By tests and the host's refusals.</para>
    /// <para>Expected outcome: Fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OneSidePlaced = "One side has no tactical sub-units on the map; the battle cannot start until both sides can fight.";

    /// <summary>Places a battle in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the units in the hex, finds the parties, orders the core cells and places each parent's sub-units, then freezes the weather, bonus levels and terrain of the battle.</para>
    /// <para>When to use: When a battle starts or a hex is probed.</para>
    /// <para>Expected outcome: The battle, or the reference's failure text. Draws are made in the order of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state before the battle.</param>
    /// <param name="hex">The strategic hex that is fought over.</param>
    /// <param name="id">The battle's id, which seeds the placement.</param>
    /// <param name="random">The random sources.</param>
    /// <param name="duringResolution">Whether a battle may start while the turn resolves, as the strategic probe does.</param>
    public static BattlePlacement Place(GameMap map, MatchState state, HexCell hex, BattleId id, IRandomSources random, bool duringResolution = false)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Placing battle {0} in {1}", id, hex);
        MapResolutions resolutions = map.Profile.Resolutions;
        if (!resolutions.IsStrategicCell(hex))
        {
            return Fail(NotStrategic);
        }

        if (state.Phase != MatchPhase.Planning && !(duringResolution && state.Phase == MatchPhase.Resolving))
        {
            return Fail(NotPlanning);
        }

        if (!map.Hexes.TryGetValue(hex, out StrategicHex? enclosing))
        {
            return Fail(UnknownHex);
        }

        List<MatchUnit> inHex = [.. state.Units.Where(unit => unit.Cell == hex)];
        BattleParties? parties = BattleParties.For(state, [.. inHex.Select(unit => unit.Owner).Distinct()]);
        if (parties is null)
        {
            return Fail(NotContested);
        }

        BattleArea area = BattleArea.For(map, hex);
        PlacementGround ground = PlacementGround.Of(map, state, area, enclosing.Terrain);
        (List<SubUnit> subUnits, int skipped) = PlaceParents(new PlacementInput { Map = map, State = state, Hex = hex, Id = id, Ground = ground, Parties = parties, Area = area }, inHex, random);
        bool bothSides = subUnits.Any(unit => unit.Owner == parties.Lead) && subUnits.Any(unit => unit.Owner == parties.Opposing);
        if (!bothSides)
        {
            return new BattlePlacement(null, subUnits.Count == 0 ? NothingPlaced : OneSidePlaced, skipped);
        }

        return new BattlePlacement(Freeze(map, state, area, id, parties, (subUnits, ground)), null, skipped);
    }

    /// <summary>Makes a failed placement.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the early returns.</para>
    /// <para>When to use: By <see cref="Place"/> only.</para>
    /// <para>Expected outcome: A result with the text and no battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The text.</param>
    private static BattlePlacement Fail(string reason) => new(null, reason, 0);

    /// <summary>Places every parent's sub-units, in the order of the reference.</summary>
    /// <remarks>
    /// <para>Purpose: The parent order, the per-parent cell order and the per-sub-unit loop of the reference.</para>
    /// <para>When to use: By <see cref="Place"/> only.</para>
    /// <para>Expected outcome: The sub-units in the order they were placed, and the number of parents that could not place all of theirs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The map, match, battle and ground.</param>
    /// <param name="inHex">The units in the hex.</param>
    /// <param name="random">The random sources.</param>
    private static (List<SubUnit> SubUnits, int Skipped) PlaceParents(PlacementInput input, List<MatchUnit> inHex, IRandomSources random)
    {
        PlacementGround ground = input.Ground;
        List<HexCell> ordered = PlacementOrder.Cells(input.Hex, ground.Core, null, ground.UrbanForOrder, input.Id.Value, random);
        Owner? defender = input.State.Control.TryGetValue(input.Hex, out Owner controller) && inHex.Any(unit => unit.Owner == controller) ? controller : null;
        List<HexCell> defenderFortified = defender is { } side ? FortificationPlacement.CellsOf(ordered, ground.FortificationOwners, side) : [];
        List<MatchUnit> parents = defender is { } && defenderFortified.Count > 0
            ? FortificationPlacement.OrderParents(inHex, defender.Value)
            : [.. inHex.Where(unit => unit.Id.Type == UnitType.Missile), .. inHex.Where(unit => unit.Id.Type != UnitType.Missile)];
        List<SubUnit> subUnits = [];
        Dictionary<HexCell, Owner> claims = [];
        HashSet<HexCell> defenderHeld = [];
        int skipped = 0;
        foreach (MatchUnit parent in parents)
        {
            int count = BattleStrength.SubUnits(input.State.Settings, parent);
            if (count <= 0)
            {
                continue;
            }

            HexCell? previous = input.State.PreviousHexes.TryGetValue(parent.Id, out HexCell from) ? from : null;
            List<HexCell> forParent = previous is { } back && back != input.Hex
                ? PlacementOrder.Cells(input.Hex, ground.Core, back, ground.UrbanForOrder, $"{input.Id}|{parent.Id}", random)
                : ordered;
            int placed = PlaceParent(new ParentPlacement(parent, count, forParent, defender, defenderFortified), input, (claims, defenderHeld, subUnits));
            if (placed < count)
            {
                skipped++;
            }
        }

        return (subUnits, skipped);
    }

    /// <summary>Places the sub-units of one parent.</summary>
    /// <remarks>
    /// <para>Purpose: The loop of the reference's per-sub-unit placement: the defender's fortified cells first, then the ordered cells, and for a missile the ordered cells again with the ordinary rule when it found no urban cell.</para>
    /// <para>When to use: By <see cref="PlaceParents"/> only.</para>
    /// <para>Expected outcome: The number of sub-units placed. The lists are added to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parentPlacement">The parent and its cells.</param>
    /// <param name="input">The map, match, battle and ground.</param>
    /// <param name="shared">What every parent adds to: the claims, the defender's held fortified cells and the sub-units.</param>
    private static int PlaceParent(ParentPlacement parentPlacement, PlacementInput input, (Dictionary<HexCell, Owner> Claims, HashSet<HexCell> Held, List<SubUnit> SubUnits) shared)
    {
        MatchUnit parent = parentPlacement.Parent;
        PlacementGround ground = input.Ground;
        Owner side = parent.Owner;
        bool missile = parent.Id.Type == UnitType.Missile;
        bool isDefender = parentPlacement.Defender == side;
        Func<HexCell, bool> generic = cell => FortificationPlacement.Passable(cell, side, ground.FortificationOwners, candidate => ground.Allows(parent.Id.Type, candidate));
        Func<HexCell, bool> forMissile = cell => FortificationPlacement.Passable(cell, side, ground.FortificationOwners, candidate => ground.Terrain.Flags.Urban.Contains(candidate) || ground.Terrain.Flags.Rubble.Contains(candidate));
        IReadOnlyList<HexCell> opening = missile ? MissilePlacement.CellOrder(parent.Origin.TacticalCell, ground.CoreSet, parentPlacement.Ordered) : parentPlacement.Ordered;
        int placed = 0;
        int cursor = 0;
        while (placed < parentPlacement.Count)
        {
            HexCell? cell = null;
            if (!missile && isDefender)
            {
                cell = FortificationPlacement.TakeFor(parentPlacement.DefenderFortified, shared.Held, generic, shared.Claims, side);
            }

            if (cell is null)
            {
                OpeningCell? next = OpeningCells.TakeNext(opening, cursor, opening.Count * 3, missile ? forMissile : generic, shared.Claims, side);
                if (next is null && missile)
                {
                    next = OpeningCells.TakeNext(parentPlacement.Ordered, cursor, parentPlacement.Ordered.Count * 3, generic, shared.Claims, side);
                }

                if (next is not { } taken)
                {
                    break;
                }

                cursor = taken.NextCursor;
                cell = taken.Cell;
            }

            placed++;
            if (isDefender)
            {
                shared.Held.Add(cell.Value);
            }

            shared.SubUnits.Add(new SubUnit(new SubUnitId(parent.Id, placed), side, parent.Id.Type, cell.Value) { IsMercenary = parent.IsMercenary, Origin = parent.Origin });
        }

        return placed;
    }

    /// <summary>Builds the battle with the weather, bonus levels and terrain that stay fixed for it.</summary>
    /// <remarks>
    /// <para>Purpose: The last step of the reference's snapshot: the frozen kinds of every cell of the footprint, the flags of urban, rubble, seaport and airport cells, and the counts placed for each parent.</para>
    /// <para>When to use: By <see cref="Place"/> only.</para>
    /// <para>Expected outcome: The battle at beat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="area">The area of the battle.</param>
    /// <param name="id">The battle's id.</param>
    /// <param name="parties">The parties.</param>
    /// <param name="placed">The sub-units placed and the ground they were placed on.</param>
    private static Battle Freeze(GameMap map, MatchState state, BattleArea area, BattleId id, BattleParties parties, (List<SubUnit> SubUnits, PlacementGround Ground) placed)
    {
        MatchBonuses bonuses = state.Settings.Bonuses;
        bool weatherOn = bonuses.Weather != BonusLevel.Off;
        PlacementGround ground = placed.Ground;
        Dictionary<UnitId, int> counts = [];
        foreach (SubUnit unit in placed.SubUnits)
        {
            counts[unit.Id.Parent] = counts.GetValueOrDefault(unit.Id.Parent) + 1;
        }

        return new Battle(id, area.Hex, state.TurnNumber, parties, [.. placed.SubUnits])
        {
            QuietBeatStreak = parties.Shape == BattleShape.TwoParty ? 0 : null,
            FortificationOwners = FortificationPlacement.Owners(map, state, area.Cells),
            Weather = weatherOn ? WeatherRules.StateAt(map, area.Hex, state.TurnNumber, bonuses.StartMonth) : null,
            WeatherLevel = weatherOn ? bonuses.Weather : BonusLevel.Off,
            TerrainBonus = bonuses.Terrain != BonusLevel.Off,
            TechLevel = bonuses.Tech,
            TerrainKinds = BattleTerrain.ForArea(map, area),
            Seaports = [.. ground.Terrain.Flags.Seaports],
            Airports = ground.Airports,
            Urban = PlacementGround.UrbanOf(map, state, area.Cells),
            Rubble = PlacementGround.RubbleOf(state, area.Cells),
            InitialPlaced = counts.ToImmutableSortedDictionary(),
        };
    }
}
