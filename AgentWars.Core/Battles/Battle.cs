using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles;

/// <summary>The one battle that is being fought.</summary>
/// <remarks>
/// <para>Purpose: The port's <c>TacticalBattleSnapshot</c>. The reference keeps its battle in module values and a database row, and the port keeps it in the match state, so the host, the store and the views read one value. The cells of the battle, the country of each cell and the road and railway sides follow from the map and the hex, so they are not stored, and <see cref="BattleArea.For"/> gives them.</para>
/// <para>When to use: In <see cref="MatchState.Battle"/>, from the start of a battle to its end.</para>
/// <para>Expected outcome: Plain, immutable data. At most one battle exists at a time, and the strategic phase stays Planning while it runs.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The battle's id.</param>
/// <param name="Hex">The strategic hex that the battle is fought on.</param>
/// <param name="StrategicTurn">The strategic turn in which the battle is fought.</param>
/// <param name="Parties">The two sides.</param>
/// <param name="SubUnits">The sub-units, in the order the reference gives them.</param>
public sealed record Battle(BattleId Id, HexCell Hex, int StrategicTurn, BattleParties Parties, ImmutableArray<SubUnit> SubUnits)
{
    /// <summary>The beat that is being planned, from 1.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalTurnNumber</c>.</para>
    /// <para>When to use: In seeds, notes and prompts.</para>
    /// <para>Expected outcome: 1 at the start, and one more after each beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Beat { get; init; } = 1;

    /// <summary>How many beats in a row had no shot and no move.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>quietBeatStreak</c>, which ends a two-party battle at 3.</para>
    /// <para>When to use: After each beat of a two-party battle.</para>
    /// <para>Expected outcome: Null for a battle with a human, and 0 or more for a two-party battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? QuietBeatStreak { get; init; }

    /// <summary>What the last beat did.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>lastBeatActivity</c>.</para>
    /// <para>When to use: When the next beat's prompt and the quiet streak are made.</para>
    /// <para>Expected outcome: Null before the first beat of a two-party battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BeatActivity? LastBeatActivity { get; init; }

    /// <summary>Why the battle ended, once it has.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>aiOnlyEndReason</c>.</para>
    /// <para>When to use: When the end of a two-party battle is shown.</para>
    /// <para>Expected outcome: Null while the battle runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleEndReason? EndReason { get; init; }

    /// <summary>The owner of each fortified cell of the footprint.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalFortificationOwnerByH3</c>. A fortified cell soaks fire for its owner.</para>
    /// <para>When to use: In movement, fire and placement.</para>
    /// <para>Expected outcome: Empty when the footprint has no fortification.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<HexCell, Owner> FortificationOwners { get; init; } = ImmutableSortedDictionary<HexCell, Owner>.Empty;

    /// <summary>The weather of the battle, frozen at its start.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>weather</c>.</para>
    /// <para>When to use: In the weather bonus.</para>
    /// <para>Expected outcome: Null when the weather bonus is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public WeatherState? Weather { get; init; }

    /// <summary>The level of the weather bonus, frozen at the start.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>weatherBonusEnabled</c> and <c>weatherBonusLevel</c>.</para>
    /// <para>When to use: In the weather bonus.</para>
    /// <para>Expected outcome: Off when the bonus is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BonusLevel WeatherLevel { get; init; }

    /// <summary>Whether the terrain bonus is on.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>terrainBonusEnabled</c>.</para>
    /// <para>When to use: In the terrain bonus and the march.</para>
    /// <para>Expected outcome: The match's setting at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool TerrainBonus { get; init; }

    /// <summary>The level of the tech bonus, frozen at the start.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>techBonusEnabled</c> and <c>techBonusLevel</c>.</para>
    /// <para>When to use: In the tech bonus.</para>
    /// <para>Expected outcome: Off when the bonus is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BonusLevel TechLevel { get; init; }

    /// <summary>The terrain of each cell of the footprint.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalTerrainKindByH3</c>, kept in the battle because rubble and feature changes refresh it.</para>
    /// <para>When to use: In movement, cover and fire.</para>
    /// <para>Expected outcome: One kind for each cell of the area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<HexCell, TerrainKind> TerrainKinds { get; init; } = ImmutableSortedDictionary<HexCell, TerrainKind>.Empty;

    /// <summary>The seaport cells of the core.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalIsSeaportByH3</c>.</para>
    /// <para>When to use: In boarding and landing.</para>
    /// <para>Expected outcome: Cells of the core that hold a seaport now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedSet<HexCell> Seaports { get; init; } = [];

    /// <summary>The airport cells of the core.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalIsAirportByH3</c>.</para>
    /// <para>When to use: In air ferries and drops.</para>
    /// <para>Expected outcome: Cells of the core that hold an airport now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedSet<HexCell> Airports { get; init; } = [];

    /// <summary>The urban cells of the footprint.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalIsUrbanByH3</c>.</para>
    /// <para>When to use: In cover, movement and placement.</para>
    /// <para>Expected outcome: Cells that are urban and not rubble.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedSet<HexCell> Urban { get; init; } = [];

    /// <summary>The rubble cells of the footprint.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalIsRubbleByH3</c>.</para>
    /// <para>When to use: In cover and movement.</para>
    /// <para>Expected outcome: Cells whose urban features were destroyed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedSet<HexCell> Rubble { get; init; } = [];

    /// <summary>The number of sub-units that each parent started the battle with.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>initialPlacedSubUnitCountByParentId</c>. A parent that has lost more than half is destroyed when the battle ends.</para>
    /// <para>When to use: When the battle ends.</para>
    /// <para>Expected outcome: One count for each parent that was placed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableSortedDictionary<UnitId, int> InitialPlaced { get; init; } = ImmutableSortedDictionary<UnitId, int>.Empty;

    /// <summary>The strategic units this battle has removed, in the order they were recorded.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's list of destroyed battle parents: beats append to it, and ending the battle hands it back once.</para>
    /// <para>When to use: By <see cref="BattleDestroyed.Record"/> and by the end of the battle.</para>
    /// <para>Expected outcome: Empty at the start. Like the reference's list it is held in memory only, so a battle loaded from a match file reports only the parents destroyed after the load.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<DestroyedBattleParent> DestroyedParents { get; init; } = [];

    /// <summary>Tells whether a side is a party of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Every party sees the whole battle and may act in it, and a watcher may not.</para>
    /// <para>When to use: When a request, a view or a note must know who is in the battle.</para>
    /// <para>Expected outcome: True for the lead and the opposing owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The seat or Neutral.</param>
    public bool IsParty(Owner owner) => owner == Parties.Lead || owner == Parties.Opposing;
}
