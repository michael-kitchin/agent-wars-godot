using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>A missile strike, as far as a seat may know it.</summary>
/// <remarks>
/// <para>Purpose: Only the launching seat gets the missile's ID and origin. Others get the owner and the target.</para>
/// <para>When to use: In <see cref="CombatReport.MissileStrikes"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Owner">The owner who launched it.</param>
/// <param name="Target">The target hex.</param>
/// <param name="Urban">The urban cells destroyed.</param>
/// <param name="Airports">The airports destroyed.</param>
/// <param name="Seaports">The seaports destroyed.</param>
/// <param name="Fortifications">The fortified cells destroyed.</param>
/// <param name="Missile">The missile, for the launching seat only.</param>
/// <param name="From">The hex it was launched from, for the launching seat only.</param>
public sealed record MissileStrikeReport(Owner Owner, HexCell Target, int Urban, int Airports, int Seaports, int Fortifications, UnitId? Missile = null, HexCell? From = null);

/// <summary>A ferry flight of the seat's own air unit.</summary>
/// <remarks>
/// <para>Purpose: Tells the seat where the unit went.</para>
/// <para>When to use: In <see cref="CombatReport.Ferries"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The air unit.</param>
/// <param name="From">The hex it left.</param>
/// <param name="To">The hex it reached.</param>
/// <param name="Path">The hexes it flew over.</param>
public sealed record FerryReport(UnitId Unit, HexCell From, HexCell To, ImmutableArray<HexCell> Path);

/// <summary>An air drop of the seat's own air unit.</summary>
/// <remarks>
/// <para>Purpose: Tells the seat where the infantry landed and whether the air unit went home.</para>
/// <para>When to use: In <see cref="CombatReport.AirDrops"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The air unit.</param>
/// <param name="From">The hex it left.</param>
/// <param name="Target">The hex it dropped on.</param>
/// <param name="ReturnsToBase">Whether it flew back.</param>
/// <param name="Infantry">The infantry it carried.</param>
public sealed record AirDropReport(UnitId Unit, HexCell From, HexCell Target, bool ReturnsToBase, ImmutableArray<UnitId> Infantry);

/// <summary>What one seat may know about the fights of a turn.</summary>
/// <remarks>
/// <para>Purpose: Holds only what the rules of <see cref="CombatReports"/> let the seat know, so a report never names a hidden attacker's unit or hex.</para>
/// <para>When to use: As <see cref="TurnReport.Combat"/>.</para>
/// <para>Expected outcome: An immutable value, empty when nothing was fought.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record CombatReport
{
    /// <summary>Gets a report with nothing in it.</summary>
    /// <remarks>
    /// <para>Purpose: The default of a turn report.</para>
    /// <para>When to use: When nothing was fought.</para>
    /// <para>Expected outcome: A report with empty lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static CombatReport Empty { get; } = new();

    /// <summary>Gets the seat's own lost units, with the cause and the owner responsible.</summary>
    /// <remarks>
    /// <para>Purpose: The reference tells its commanders who was responsible, whatever fog hides.</para>
    /// <para>When to use: By the seat's briefing.</para>
    /// <para>Expected outcome: Rows in the order the losses happened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitLoss> OwnLosses { get; init; } = [];

    /// <summary>Gets the lost units of other owners that the seat may know.</summary>
    /// <remarks>
    /// <para>Purpose: A seat knows an enemy loss when it had a unit in the hex, sees the hex, or destroyed the unit with its own missile. Causing the loss in another way is not enough.</para>
    /// <para>When to use: By the seat's briefing.</para>
    /// <para>Expected outcome: Rows in the order the losses happened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitLoss> EnemyLosses { get; init; } = [];

    /// <summary>Gets the steps the seat's own units lost to hits.</summary>
    /// <remarks>
    /// <para>Purpose: With step losses on, a hit that did not destroy a unit.</para>
    /// <para>When to use: By the seat's report.</para>
    /// <para>Expected outcome: One row for each step, in the order they happened. Empty with step losses off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitDamage> OwnDamage { get; init; } = [];

    /// <summary>Gets the steps of other owners' units that the seat may know.</summary>
    /// <remarks>
    /// <para>Purpose: The same rule as <see cref="EnemyLosses"/>.</para>
    /// <para>When to use: By the seat's report.</para>
    /// <para>Expected outcome: One row for each step, in the order they happened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitDamage> EnemyDamage { get; init; } = [];

    /// <summary>Gets the infrastructure losses that the seat may know.</summary>
    /// <remarks>
    /// <para>Purpose: A seat knows one when it caused it, controlled the hex before the turn, or sees the hex.</para>
    /// <para>When to use: By the seat's briefing.</para>
    /// <para>Expected outcome: Rows in the order the losses happened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<InfrastructureLoss> Infrastructure { get; init; } = [];

    /// <summary>Gets the missile strikes that the seat may know.</summary>
    /// <remarks>
    /// <para>Purpose: A seat knows one when it launched it, controlled the target, or sees the target.</para>
    /// <para>When to use: By the seat's briefing.</para>
    /// <para>Expected outcome: Rows in launch order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<MissileStrikeReport> MissileStrikes { get; init; } = [];

    /// <summary>Gets the fortification losses in hexes that the seat owns or has explored.</summary>
    /// <remarks>
    /// <para>Purpose: Tells what a fight took from the hex and what is left.</para>
    /// <para>When to use: By the seat's briefing.</para>
    /// <para>Expected outcome: Rows in hex order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<FortificationReport> Fortifications { get; init; } = [];

    /// <summary>Gets the seat's own ferry flights.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's own flights only.</para>
    /// <para>When to use: By the seat's briefing.</para>
    /// <para>Expected outcome: Rows in flight order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<FerryReport> Ferries { get; init; } = [];

    /// <summary>Gets the seat's own air drops.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's own drops only.</para>
    /// <para>When to use: By the seat's briefing.</para>
    /// <para>Expected outcome: Rows in drop order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AirDropReport> AirDrops { get; init; } = [];

    /// <summary>Gets the seat's own units whose move a head-on contact cancelled.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the seat why a unit did not move.</para>
    /// <para>When to use: By the seat's briefing.</para>
    /// <para>Expected outcome: Units in text order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitId> HeadOnHeld { get; init; } = [];
}
