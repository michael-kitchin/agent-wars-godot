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
    public CombatDice Dice { get; } = new(draws);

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
    /// <para>Purpose: The playback draws each flight out and, when the unit lives, back.</para>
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
}
