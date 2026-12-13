using System.Collections.Immutable;
using AgentWars.Core.Movement;

namespace AgentWars.Core.Orders;

/// <summary>All the orders that one seat gives for one turn.</summary>
/// <remarks>
/// <para>Purpose: Every seat, human or AI, gives all its orders in one set that is checked and carried out as a whole.</para>
/// <para>When to use: When a seat commits its turn.</para>
/// <para>Expected outcome: Seven lists. A set that came from outside must be passed through <see cref="Normalized"/> before anything reads it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record OrderSet
{
    /// <summary>The set with no order.</summary>
    /// <remarks>
    /// <para>Purpose: What a seat that gives no order commits.</para>
    /// <para>When to use: As a default.</para>
    /// <para>Expected outcome: Seven empty lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static OrderSet Empty { get; } = new();

    /// <summary>The boarding orders.</summary>
    /// <remarks>
    /// <para>Purpose: Land units that board a ship or an air unit on their own hex when the turn opens. Their order matters: the last free slot goes to the first row.</para>
    /// <para>When to use: Read after <see cref="Normalized"/>.</para>
    /// <para>Expected outcome: Empty by default, and for a set that left it out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<BoardingOrder> Boardings { get; init; } = [];

    /// <summary>The move orders.</summary>
    /// <remarks>
    /// <para>Purpose: One hex for each unit that moves.</para>
    /// <para>When to use: Read after <see cref="Normalized"/>.</para>
    /// <para>Expected outcome: Empty by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitMove> Moves { get; init; } = [];

    /// <summary>The ranged attacks.</summary>
    /// <remarks>
    /// <para>Purpose: One target hex for each unit that fires.</para>
    /// <para>When to use: Read after <see cref="Normalized"/>.</para>
    /// <para>Expected outcome: Empty by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<RangedAttack> RangedAttacks { get; init; } = [];

    /// <summary>The air strikes.</summary>
    /// <remarks>
    /// <para>Purpose: One strike for each air unit that strikes.</para>
    /// <para>When to use: Read after <see cref="Normalized"/>.</para>
    /// <para>Expected outcome: Empty by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AirStrike> AirStrikes { get; init; } = [];

    /// <summary>The ferry orders.</summary>
    /// <remarks>
    /// <para>Purpose: One destination airport for each air unit that ferries.</para>
    /// <para>When to use: Read after <see cref="Normalized"/>.</para>
    /// <para>Expected outcome: Empty by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<FerryOrder> Ferries { get; init; } = [];

    /// <summary>The air drops.</summary>
    /// <remarks>
    /// <para>Purpose: One target hex for each air unit that drops its infantry.</para>
    /// <para>When to use: Read after <see cref="Normalized"/>.</para>
    /// <para>Expected outcome: Empty by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AirDropOrder> AirDrops { get; init; } = [];

    /// <summary>The missile launches.</summary>
    /// <remarks>
    /// <para>Purpose: One target hex for each missile that is launched.</para>
    /// <para>When to use: Read after <see cref="Normalized"/>.</para>
    /// <para>Expected outcome: Empty by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<MissileLaunch> MissileLaunches { get; init; } = [];

    /// <summary>Replaces every default array with an empty one.</summary>
    /// <remarks>
    /// <para>Purpose: A message from outside may hold an array that was never set, and nothing else may read the lists of an untrusted set.</para>
    /// <para>When to use: Once, where a set enters the host.</para>
    /// <para>Expected outcome: A set whose six lists can be read safely.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OrderSet Normalized() => this with
    {
        Boardings = Boardings.IsDefault ? [] : Boardings,
        Moves = Moves.IsDefault ? [] : Moves,
        RangedAttacks = RangedAttacks.IsDefault ? [] : RangedAttacks,
        AirStrikes = AirStrikes.IsDefault ? [] : AirStrikes,
        Ferries = Ferries.IsDefault ? [] : Ferries,
        AirDrops = AirDrops.IsDefault ? [] : AirDrops,
        MissileLaunches = MissileLaunches.IsDefault ? [] : MissileLaunches,
    };
}
