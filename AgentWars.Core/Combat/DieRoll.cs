using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>What a recorded die was rolled for.</summary>
/// <remarks>
/// <para>Purpose: The seven kinds of die in the reference's records.</para>
/// <para>When to use: In <see cref="DieRoll"/>.</para>
/// <para>Expected outcome: One of seven values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum DieRollKind
{
    /// <summary>An air strike attack.</summary>
    AirStrike,

    /// <summary>The defenders' fire at air units over a hex.</summary>
    AntiAir,

    /// <summary>A ranged attack.</summary>
    Ranged,

    /// <summary>The fire of a target back at a ranged attacker.</summary>
    ReturnFire,

    /// <summary>A melee attack, also the roll of a siege against a fortification.</summary>
    Melee,

    /// <summary>Counter-fire at a strike on infrastructure.</summary>
    CounterFire,

    /// <summary>A melee defense.</summary>
    MeleeDefense,
}

/// <summary>One die rolled in a turn's combat.</summary>
/// <remarks>
/// <para>Purpose: Keeps the facts of a roll for reports and for comparing with the reference.</para>
/// <para>When to use: In the combat ledger.</para>
/// <para>Expected outcome: An immutable value. Face is a double so that the exports and the match file keep reading it as before.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record DieRoll
{
    /// <summary>The kind of roll.</summary>
    /// <remarks>
    /// <para>Purpose: What the die was for.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: One of the seven kinds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required DieRollKind Kind { get; init; }

    /// <summary>Who rolled it, or null for counter-fire.</summary>
    /// <remarks>
    /// <para>Purpose: The owner of the roller.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: An owner or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner? Owner { get; init; }

    /// <summary>The roller's unit type, when the kind has one.</summary>
    /// <remarks>
    /// <para>Purpose: Shows who rolled.</para>
    /// <para>When to use: Set for rolls of units.</para>
    /// <para>Expected outcome: A type or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitType? Unit { get; init; }

    /// <summary>What a counter-fire die defended, when the kind has one.</summary>
    /// <remarks>
    /// <para>Purpose: The target type of the strike that was shot at.</para>
    /// <para>When to use: Set for counter-fire.</para>
    /// <para>Expected outcome: A target type or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required StrikeTarget? Defense { get; init; }

    /// <summary>The number the roll had to reach.</summary>
    /// <remarks>
    /// <para>Purpose: A hit is a face at or below it.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: A number from 0 to 17.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Threshold { get; init; }

    /// <summary>The face that came up.</summary>
    /// <remarks>
    /// <para>Purpose: A double so that the exports and the match file keep reading it as before. It is always a whole number.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: A face from 1 to 20.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double Face { get; init; }

    /// <summary>Where the roll was made.</summary>
    /// <remarks>
    /// <para>Purpose: Where the roller stands, except that anti-air and counter-fire use the target hex.</para>
    /// <para>When to use: Always set.</para>
    /// <para>Expected outcome: A hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Cell { get; init; }
}

/// <summary>What took a unit out of the match in a turn.</summary>
/// <remarks>
/// <para>Purpose: Names the cause of a loss for reports.</para>
/// <para>When to use: In <see cref="UnitLoss"/>.</para>
/// <para>Expected outcome: One of ten values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum LossCause
{
    /// <summary>A missile launch destroyed the airport where the unit was based.</summary>
    Missile,

    /// <summary>An air strike.</summary>
    AirStrike,

    /// <summary>Anti-air fire at an air unit.</summary>
    AntiAir,

    /// <summary>A ranged attack.</summary>
    RangedAttack,

    /// <summary>The target's fire back at a ranged attacker.</summary>
    ReturnFire,

    /// <summary>A melee fight.</summary>
    Melee,

    /// <summary>The carrier was lost, so its cargo went with it.</summary>
    CarrierLost,

    /// <summary>The air base was lost.</summary>
    AirBaseLost,

    /// <summary>The infantry aboard an air drop that was shot down.</summary>
    DropLost,

    /// <summary>A ferry that failed.</summary>
    FerryFailed,
}

/// <summary>A unit lost in a turn.</summary>
/// <remarks>
/// <para>Purpose: One row of the loss list.</para>
/// <para>When to use: In the combat ledger.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="Cell">The hex where it was lost.</param>
/// <param name="Cause">What caused the loss.</param>
/// <param name="By">The one owner responsible, or null when several owners fought.</param>
public sealed record UnitLoss(UnitId Unit, Owner Owner, HexCell Cell, LossCause Cause, Owner? By);

/// <summary>Infrastructure destroyed in a turn.</summary>
/// <remarks>
/// <para>Purpose: One row of the damage list.</para>
/// <para>When to use: In the combat ledger.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Type">What was destroyed.</param>
/// <param name="Cells">How many feature cells were lost.</param>
/// <param name="AirUnits">How many air units were lost with an airport.</param>
/// <param name="By">Who did it.</param>
public sealed record InfrastructureLoss(HexCell Cell, StrikeTarget Type, int Cells, int AirUnits, Owner By);
