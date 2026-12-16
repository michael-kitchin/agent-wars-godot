using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Fire;

/// <summary>The attacks that the sweep adds for sub-units that were not ordered to fire.</summary>
/// <remarks>
/// <para>Purpose: The reference's result of <c>collectTacticalTempoAttacks</c>: air goes to the strikes, which pass the anti-air phase, and everything else to ranged attacks.</para>
/// <para>When to use: When a beat's orders are completed for a side.</para>
/// <para>Expected outcome: Rows in the order of the battle's sub-units, at most one for each.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Ranged">The ranged attacks of the sweep.</param>
/// <param name="AirStrikes">The strikes of the sweep, all at units.</param>
public sealed record TempoAttacks(ImmutableArray<BeatFire> Ranged, ImmutableArray<BeatStrike> AirStrikes)
{
    /// <summary>Tells whether the sweep found nothing to add.</summary>
    /// <remarks>
    /// <para>Purpose: A beat with nothing to add keeps its orders as they were.</para>
    /// <para>When to use: After the sweep.</para>
    /// <para>Expected outcome: True when both lists are empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEmpty => Ranged.IsEmpty && AirStrikes.IsEmpty;
}

/// <summary>The inputs of the sweep, named at the call site.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalTempoAttackArgs</c>. The battle must be the one at the start of the beat, because fire resolves before movement.</para>
/// <para>When to use: When the opposing side's orders are assembled.</para>
/// <para>Expected outcome: A value; every set may be empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record TempoAttackArgs
{
    /// <summary>The battle with its terrain, at the start of the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Targets are picked from where the sub-units stand before they march.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: The context.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BattleContext Battle { get; init; }

    /// <summary>The side whose idle sub-units are swept.</summary>
    /// <remarks>
    /// <para>Purpose: Selects the sub-units.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: The owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner Player { get; init; }

    /// <summary>The sub-units that already have an attack or a strike this beat.</summary>
    /// <remarks>
    /// <para>Purpose: A sub-unit named by the model gains no second attack.</para>
    /// <para>When to use: Set from the draft's rows; empty sweeps the whole force.</para>
    /// <para>Expected outcome: The set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<SubUnitId> AlreadyAttacking { get; init; } = new HashSet<SubUnitId>();

    /// <summary>The parent units under a hold fire standing order.</summary>
    /// <remarks>
    /// <para>Purpose: Their sub-units are left alone.</para>
    /// <para>When to use: Set from the side's standing orders.</para>
    /// <para>Expected outcome: The set of parents.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<UnitId> HoldFireParents { get; init; } = new HashSet<UnitId>();

    /// <summary>The sides that the sweep never aims at.</summary>
    /// <remarks>
    /// <para>Purpose: The side's hold automatic fire list.</para>
    /// <para>When to use: Set from the commander's memory.</para>
    /// <para>Expected outcome: The set of seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<SeatId> SparedSides { get; init; } = new HashSet<SeatId>();
}
