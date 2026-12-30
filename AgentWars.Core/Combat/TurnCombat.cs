using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>Resolves the combat of one turn, step by step in the reference's order.</summary>
/// <remarks>
/// <para>Purpose: Opens the turn's one combat stream and calls each step in order: missiles, air strikes, then air drops, ranged fire, the moves, melee and sieges.</para>
/// <para>When to use: By the strategic turn, after the moves are chosen. Tests call it with recorded orders.</para>
/// <para>Expected outcome: The same ledger for the same state, orders and stream.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TurnCombat
{
    /// <summary>Gives the seed of a turn's combat stream.</summary>
    /// <remarks>
    /// <para>Purpose: The game seed plus the turn number times 7919, taken modulo 2 to the 32nd power, as the reference does.</para>
    /// <para>When to use: When the stream is opened.</para>
    /// <para>Expected outcome: A 32-bit seed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state at the start of the turn.</param>
    public static uint CombatSeed(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return unchecked((uint)(state.Seed + (state.TurnNumber * 7919L)));
    }

    /// <summary>Resolves the combat of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the steps in order on one ledger. Boardings come first, before missiles, in the order of the owners and of each owner's rows, and a row that is no longer legal does nothing.</para>
    /// <para>When to use: Once per turn.</para>
    /// <para>Expected outcome: The ledger with the state after the combat and the records.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state after the moves were chosen, before anything moved.</param>
    /// <param name="orders">The orders of each owner, in the order they are resolved in.</param>
    /// <param name="random">The random sources.</param>
    /// <param name="hexesLeftToBattle">The hexes whose melee and siege are left to a tactical battle, or null for none.</param>
    public static CombatLedger Resolve(GameMap map, MatchState state, IReadOnlyList<(Owner Owner, OrderSet Orders)> orders, IRandomSources random, IReadOnlySet<HexCell>? hexesLeftToBattle = null)
    {
        CombatLedger ledger = ResolveToMelee(map, state, orders, random);
        ResolveMelee(ledger, hexesLeftToBattle ?? new HashSet<HexCell>());
        return ledger;
    }

    /// <summary>Resolves the combat of a turn up to the moment before melee.</summary>
    /// <remarks>
    /// <para>Purpose: Boardings, missiles, air strikes and drops, ranged fire and the moves, on the turn's one combat stream, which the ledger keeps so that <see cref="ResolveMelee"/> can go on with it, or the turn can pause and resume the stream elsewhere.</para>
    /// <para>When to use: By <see cref="Resolve"/> and by the turn that may pause before melee.</para>
    /// <para>Expected outcome: The ledger with the state after the moves, and the draws made so far in its dice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state after the moves were chosen, before anything moved.</param>
    /// <param name="orders">The orders of each owner, in the order they are resolved in.</param>
    /// <param name="random">The random sources.</param>
    public static CombatLedger ResolveToMelee(GameMap map, MatchState state, IReadOnlyList<(Owner Owner, OrderSet Orders)> orders, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Resolving the combat of turn {0}", state.TurnNumber);
        IRandomSource draws = random.Open(new RandomSequence(RandomPurpose.Combat, CombatSeed(state)));
        MatchState boarded = orders.Aggregate(state, (current, row) => row.Owner.Seat is { } seat ? BoardingRules.Apply(map, current, seat, row.Orders.Normalized().Boardings) : current);
        var ledger = new CombatLedger(map, boarded, draws);
        MissileStrikes.Resolve(ledger, orders.SelectMany(row => row.Orders.Normalized().MissileLaunches));
        ledger.EndStage(PlaybackStage.Missiles);
        AirStrikes.Resolve(ledger, orders.SelectMany(row => row.Orders.Normalized().AirStrikes));
        AirDrops.Resolve(ledger, orders.SelectMany(row => row.Orders.Normalized().AirDrops));
        ledger.EndStage(PlaybackStage.Air);
        RangedFire.Resolve(ledger, orders.SelectMany(row => row.Orders.Normalized().RangedAttacks));
        ledger.EndStage(PlaybackStage.Ranged);
        TurnMovement.Resolve(ledger, [.. orders.SelectMany(row => row.Orders.Normalized().Moves)], [.. orders.SelectMany(row => row.Orders.Normalized().Ferries)], random);
        ledger.UnitsAfterMovement = ledger.State.Units;
        ledger.EndStage(PlaybackStage.Movement);
        return ledger;
    }

    /// <summary>Goes on with a paused turn on the combat stream opened again, and resolves melee and sieges.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's resolve step opens the combat stream again with the same seed and as many draws skipped as were made before the pause. This does the same for the ledger of a paused turn.</para>
    /// <para>When to use: By <see cref="StrategicTurn.Finish"/>, and by the tests that replay a recorded turn's combat with a battle hex.</para>
    /// <para>Expected outcome: The ledger holds the state after the combat, and its dice draw on from where the first stream stopped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger from <see cref="ResolveToMelee"/>.</param>
    /// <param name="seed">The turn's combat seed.</param>
    /// <param name="drawn">The draws made before the pause.</param>
    /// <param name="battles">The hexes whose melee and siege are left to a tactical battle.</param>
    /// <param name="random">The random sources.</param>
    public static void ResumeMelee(CombatLedger ledger, uint seed, int drawn, IReadOnlySet<HexCell> battles, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(random);
        ledger.Dice = new CombatDice(random.Open(new RandomSequence(RandomPurpose.Combat, seed, drawn)));
        ResolveMelee(ledger, battles);
    }

    /// <summary>Resolves melee and sieges, the last steps of the turn's combat.</summary>
    /// <remarks>
    /// <para>Purpose: Runs melee on the ledger's present dice, skipping the hexes left to a battle, then the sieges and the loss of stranded cargo.</para>
    /// <para>When to use: After <see cref="ResolveToMelee"/>, on the same stream or on a stream opened again.</para>
    /// <para>Expected outcome: The ledger holds the state after the combat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger from <see cref="ResolveToMelee"/>.</param>
    /// <param name="battles">The hexes whose melee and siege are left to a tactical battle.</param>
    public static void ResolveMelee(CombatLedger ledger, IReadOnlySet<HexCell> battles)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(battles);
        ledger.LeftToBattle.UnionWith(battles);
        (HashSet<HexCell> fought, HashSet<UnitId> fighters) = Melee.Resolve(ledger, battles);
        List<HexCell> besieged = Sieges.Resolve(ledger, fought, battles, fighters);
        ledger.FoughtHexes = new HashSet<HexCell>([.. fought, .. besieged]);
        CombatLosses.RemoveStrandedCargo(ledger);
        ledger.EndStage(PlaybackStage.Melee);
    }
}
