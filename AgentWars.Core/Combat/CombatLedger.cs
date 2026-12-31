using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>The record of one turn's combat while it is resolved.</summary>
/// <remarks>
/// <para>Purpose: The only mutable object of the resolution. It holds the state as it changes, the turn's one dice source, and the rolls, losses and fortification losses so far.</para>
/// <para>When to use: Created by the turn's combat step and never leaves the method that resolves the turn.</para>
/// <para>Expected outcome: Filled in order by the steps of the turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="map">The map.</param>
/// <param name="state">The state at the start of the combat.</param>
/// <param name="draws">The turn's combat stream.</param>
internal sealed class CombatLedger(GameMap map, MatchState state, IRandomSource draws)
{
    /// <summary>The map.</summary>
    /// <remarks>
    /// <para>Purpose: Rules read printed counts from it.</para>
    /// <para>When to use: By every step.</para>
    /// <para>Expected outcome: The map of the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public GameMap Map { get; } = map;

    /// <summary>The state as the combat changes it.</summary>
    /// <remarks>
    /// <para>Purpose: Each step reads it and replaces it.</para>
    /// <para>When to use: By every step.</para>
    /// <para>Expected outcome: The current state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState State { get; set; } = state;

    /// <summary>The turn's dice.</summary>
    /// <remarks>
    /// <para>Purpose: One stream for the whole turn, so the draw order matches the reference.</para>
    /// <para>When to use: By every roll and pick.</para>
    /// <para>Expected outcome: The dice over the combat stream.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CombatDice Dice { get; set; } = new(draws);

    /// <summary>The air dice rolled so far.</summary>
    /// <remarks>
    /// <para>Purpose: Strikes and anti-air.</para>
    /// <para>When to use: By the air steps.</para>
    /// <para>Expected outcome: In the order they were rolled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<DieRoll> AirDice { get; } = [];

    /// <summary>The ranged dice rolled so far.</summary>
    /// <remarks>
    /// <para>Purpose: Ranged attacks, return fire and counter-fire.</para>
    /// <para>When to use: By the ranged step.</para>
    /// <para>Expected outcome: In the order they were rolled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<DieRoll> RangedDice { get; } = [];

    /// <summary>The melee dice rolled so far.</summary>
    /// <remarks>
    /// <para>Purpose: Melee and siege rolls.</para>
    /// <para>When to use: By the melee step.</para>
    /// <para>Expected outcome: In the order they were rolled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<DieRoll> MeleeDice { get; } = [];

    /// <summary>The units lost so far.</summary>
    /// <remarks>
    /// <para>Purpose: Reports read it.</para>
    /// <para>When to use: By every step that removes a unit.</para>
    /// <para>Expected outcome: In the order of the losses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<UnitLoss> Losses { get; } = [];

    /// <summary>Hits that cost a unit a step without destroying it.</summary>
    /// <remarks>
    /// <para>Purpose: The turn report names damaged units.</para>
    /// <para>When to use: Written by <see cref="CombatHits"/>.</para>
    /// <para>Expected outcome: One row for each such hit, in the order of resolution. Empty without step losses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<UnitDamage> Damage { get; } = [];

    /// <summary>The infrastructure destroyed so far.</summary>
    /// <remarks>
    /// <para>Purpose: Reports read it.</para>
    /// <para>When to use: By every step that destroys infrastructure.</para>
    /// <para>Expected outcome: In the order of the damage.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<InfrastructureLoss> InfrastructureLosses { get; } = [];

    /// <summary>The missile launches carried out so far.</summary>
    /// <remarks>
    /// <para>Purpose: Reports read it.</para>
    /// <para>When to use: By <see cref="MissileStrikes"/>.</para>
    /// <para>Expected outcome: In the order of the launches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<MissileLaunchRecord> Launches { get; } = [];

    /// <summary>The air drops carried out so far.</summary>
    /// <remarks>
    /// <para>Purpose: Reports read it.</para>
    /// <para>When to use: By <see cref="AirDrops"/>.</para>
    /// <para>Expected outcome: In the order of the drops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<AirDropRecord> Drops { get; } = [];

    /// <summary>The carriers lost whose cargo is still in the state.</summary>
    /// <remarks>
    /// <para>Purpose: A carrier shot down by a strike takes its cargo with it only after the phase, so passengers of a carrier lost earlier still count as units for the later strikes.</para>
    /// <para>When to use: By the steps that remove a carrier and by the cleanup after them.</para>
    /// <para>Expected outcome: In the order the carriers were lost, each with the owner responsible, so the loss of the cargo names the same owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<(UnitId Carrier, Owner? By)> LostCarriers { get; } = [];

    /// <summary>The fortified cells lost in each hex.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes the fortification reports, in cell order.</para>
    /// <para>When to use: By <see cref="FortificationCombat"/>.</para>
    /// <para>Expected outcome: Counts above zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SortedDictionary<HexCell, int> FortificationsLost { get; } = [];

    /// <summary>The head-on contacts of the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Tests and reports read the hexes, the draws and the units that held.</para>
    /// <para>When to use: By <see cref="TurnMovement"/>.</para>
    /// <para>Expected outcome: In the order of the contacts' hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal ImmutableArray<HeadOnRecord> HeadOnContacts { get; set; } = [];

    /// <summary>The air flights of strikes and drops.</summary>
    /// <remarks>
    /// <para>Purpose: The playback draws each flight out and, when the unit lives, back. A commander's loss notes blame the strikers of a hex for what was lost there, and tell a strike from a drop by its attack die.</para>
    /// <para>When to use: Filled by <see cref="AirStrikes"/> and <see cref="AirDrops"/>.</para>
    /// <para>Expected outcome: In the order of the flights.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal List<FlightRecord> Flights { get; } = [];

    /// <summary>The lines of ranged fire and return fire.</summary>
    /// <remarks>
    /// <para>Purpose: The playback draws one line for each pair of hexes and owner that fired.</para>
    /// <para>When to use: Filled by <see cref="RangedFire"/>.</para>
    /// <para>Expected outcome: In the order of the fights.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal List<ShotRecord> Shots { get; } = [];

    /// <summary>The units that changed hex during the movement stage.</summary>
    /// <remarks>
    /// <para>Purpose: The playback glides each of them from its start to its end.</para>
    /// <para>When to use: Filled by <see cref="TurnMovement"/>.</para>
    /// <para>Expected outcome: In the order of the units in the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal List<UnitMoveRecord> UnitMoves { get; } = [];

    /// <summary>The number of losses at the end of each stage that has ended.</summary>
    /// <remarks>
    /// <para>Purpose: A loss belongs to the first stage whose count covers its index. A loss past the last count belongs to melee.</para>
    /// <para>When to use: Written by <see cref="EndStage"/> and read by the playback builder.</para>
    /// <para>Expected outcome: One entry for each stage that ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal SortedDictionary<PlaybackStage, int> StageEnds { get; } = [];

    /// <summary>Marks the end of a stage of the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Stores how many losses there are so far, so each loss can be placed in its stage. It changes no state and draws no random number.</para>
    /// <para>When to use: By <see cref="TurnCombat.Resolve"/> after each stage.</para>
    /// <para>Expected outcome: The stage has a count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stage">The stage that ended.</param>
    internal void EndStage(PlaybackStage stage) => StageEnds[stage] = Losses.Count;

    /// <summary>The ferries carried out.</summary>
    /// <remarks>
    /// <para>Purpose: Reports read the unit and its path.</para>
    /// <para>When to use: By <see cref="TurnMovement"/>.</para>
    /// <para>Expected outcome: In the order of the ferry orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<FerryMove> Ferries { get; } = [];

    /// <summary>The hexes that each owner's moves crossed.</summary>
    /// <remarks>
    /// <para>Purpose: Control and intel read them after the combat.</para>
    /// <para>When to use: By <see cref="TurnMovement"/>.</para>
    /// <para>Expected outcome: Empty until the moves are made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyDictionary<Owner, ImmutableSortedSet<HexCell>> Traversed { get; set; } = new Dictionary<Owner, ImmutableSortedSet<HexCell>>();

    /// <summary>The units of the hitting side in the fight that took each lost unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's kill edges, which name every unit of the hitting side in the engagement, whether or not it hit or died. A commander's loss notes say who killed what from them. They live here and not on <see cref="UnitLoss"/>, because nothing reads them after the turn and a stored report must not carry them.</para>
    /// <para>When to use: Filled by <see cref="CombatLosses"/>, read by the loss notes.</para>
    /// <para>Expected outcome: A row for each loss with a fight, none for a loss without one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<UnitId, ImmutableArray<UnitId>> KillersOf { get; } = [];

    /// <summary>The carrier that each unit lost as cargo went down with.</summary>
    /// <remarks>
    /// <para>Purpose: A commander's loss notes blame whoever killed the carrier for its cargo. Like <see cref="KillersOf"/> it is not part of a stored report.</para>
    /// <para>When to use: Filled by <see cref="CombatLosses"/>, read by the loss notes.</para>
    /// <para>Expected outcome: A row for each unit lost as <see cref="LossCause.CarrierLost"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<UnitId, UnitId> CarrierOfCargo { get; } = [];

    /// <summary>The infrastructure losses that a missile caused.</summary>
    /// <remarks>
    /// <para>Purpose: A commander's loss notes blame missiles and strikers separately for a lost airport. Rows are compared by reference, so equal rows stay apart.</para>
    /// <para>When to use: Filled by <see cref="MissileStrikes"/>, read by the loss notes.</para>
    /// <para>Expected outcome: Members of <see cref="InfrastructureLosses"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HashSet<InfrastructureLoss> MissileDamage { get; } = new(ReferenceEqualityComparer.Instance);

    /// <summary>Records infrastructure that a missile destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the row to the damage list and remembers that a missile caused it.</para>
    /// <para>When to use: By <see cref="MissileStrikes"/>.</para>
    /// <para>Expected outcome: The row is in <see cref="InfrastructureLosses"/> and <see cref="MissileDamage"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="loss">The row.</param>
    public void AddMissileDamage(InfrastructureLoss loss)
    {
        InfrastructureLosses.Add(loss);
        MissileDamage.Add(loss);
    }

    /// <summary>The units as movement left them, before the melee.</summary>
    /// <remarks>
    /// <para>Purpose: The units that stood in a fight are those that stood on its hex after they moved.</para>
    /// <para>When to use: Set after movement, read by the loss notes.</para>
    /// <para>Expected outcome: The state's units after movement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<MatchUnit> UnitsAfterMovement { get; set; } = [];

    /// <summary>The hexes where sides fought a melee or a besieger rolled against a fortification.</summary>
    /// <remarks>
    /// <para>Purpose: Whoever stood on these hexes took part in combat.</para>
    /// <para>When to use: Set after the melee, read by the loss notes.</para>
    /// <para>Expected outcome: The hexes, empty when there was no melee.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<HexCell> FoughtHexes { get; set; } = new HashSet<HexCell>();

    /// <summary>The units that fought in this resolution, true when under fire.</summary>
    /// <remarks>
    /// <para>Purpose: Bookkeeping for the service record, filled at the rule sites. It draws nothing and is not part of a stored report.</para>
    /// <para>When to use: Written through <see cref="NoteFight"/> and read once the turn resolves.</para>
    /// <para>Expected outcome: One entry for each unit that fought.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<UnitId, bool> Fought { get; } = [];

    /// <summary>The striker of each unit that an air strike destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Bookkeeping for the service record, filled at the rule sites. It draws nothing and is not part of a stored report.</para>
    /// <para>When to use: Read once the turn resolves.</para>
    /// <para>Expected outcome: Each destroyed victim maps to its striker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<UnitId, UnitId> StrikeKills { get; } = [];

    /// <summary>The city cells that each strike destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Bookkeeping for the service record, filled at the rule sites. It draws nothing and is not part of a stored report.</para>
    /// <para>When to use: Read once the turn resolves.</para>
    /// <para>Expected outcome: One row for each strike that destroyed a city cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<(UnitId Striker, HexCell Cell, int Cells)> StrikeCityCells { get; } = [];

    /// <summary>The hexes whose melee this resolution leaves to a tactical battle.</summary>
    /// <remarks>
    /// <para>Purpose: Bookkeeping for the service record. It draws nothing and is not part of a stored report.</para>
    /// <para>When to use: Filled when the melee is resolved, and empty when no hex is left to a battle.</para>
    /// <para>Expected outcome: The battle hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HashSet<HexCell> LeftToBattle { get; } = [];

    /// <summary>Notes that a unit fought.</summary>
    /// <remarks>
    /// <para>Purpose: Bookkeeping for the service record. It draws nothing.</para>
    /// <para>When to use: At each rule site where a unit fights.</para>
    /// <para>Expected outcome: The unit is in <see cref="Fought"/>. A value of true never turns back to false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="underFire">Whether it was under fire.</param>
    public void NoteFight(UnitId unit, bool underFire) => Fought[unit] = underFire || Fought.GetValueOrDefault(unit);
}
