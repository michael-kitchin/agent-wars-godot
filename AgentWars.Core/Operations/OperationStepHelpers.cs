using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Small pieces that the step rules of every operation share.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>seaOperationStepHelpers.ts</c>: the turns a phase has run, the cancel of every unit, an ended step, and a continued operation with its sail watch and landing.</para>
/// <para>When to use: By the sea and air step rules.</para>
/// <para>Expected outcome: Static helpers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OperationStepHelpers
{
    /// <summary>Counts the turns the operation has been in its phase.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>elapsedTurns</c>.</para>
    /// <para>When to use: For every timeout.</para>
    /// <para>Expected outcome: The turn number minus the phase turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    public static int Elapsed(Operation operation, OperationFacts facts) => facts.TurnNumber - operation.PhaseTurn;

    /// <summary>Makes a cancel action for each unit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>cancelAll</c>.</para>
    /// <para>When to use: When an operation ends or loads.</para>
    /// <para>Expected outcome: The actions in the order of the units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ids">The units.</param>
    public static ImmutableArray<OperationAction> CancelAll(IEnumerable<UnitId> ids) => [.. ids.Select(OperationAction.Cancel)];

    /// <summary>Makes the step of an operation that has ended.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>ended</c>.</para>
    /// <para>When to use: When a rule ends the operation.</para>
    /// <para>Expected outcome: A step with no next operation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outcome">How it ended.</param>
    /// <param name="reason">Why.</param>
    /// <param name="actions">The actions to apply.</param>
    /// <param name="released">The units set free.</param>
    public static OperationStep Ended(OperationOutcome outcome, string reason, IEnumerable<OperationAction> actions, IEnumerable<UnitId> released) =>
        new(null, [.. actions], [.. released], outcome, reason);

    /// <summary>Makes the step of an operation that goes on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the running step literals of the reference.</para>
    /// <para>When to use: When a rule keeps the operation.</para>
    /// <para>Expected outcome: A running step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="next">The operation after the step.</param>
    /// <param name="actions">The actions to apply.</param>
    /// <param name="released">The units set free.</param>
    /// <param name="reason">Why.</param>
    public static OperationStep Running(Operation next, IEnumerable<OperationAction> actions, IEnumerable<UnitId> released, string reason) =>
        new(next, [.. actions], [.. released], OperationOutcome.Running, reason);

    /// <summary>Makes the operation that goes on with a new force and phase.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>continueOperation</c>. A phase change clears the sail watch and the landing repick unless the step gives them. A landing or muster left null keeps the stored one.</para>
    /// <para>When to use: At the end of a phase rule.</para>
    /// <para>Expected outcome: A copy of the operation with the given force, phase and phase turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="units">The ground units that remain.</param>
    /// <param name="carriers">The carriers that remain.</param>
    /// <param name="phase">The phase to be in.</param>
    /// <param name="phaseTurn">The turn the phase began.</param>
    /// <param name="landing">A new landing hex, or null to keep it.</param>
    /// <param name="muster">A new muster hex, or null to keep it.</param>
    /// <param name="sailWatch">The new sail watch when <paramref name="watchGiven"/> is true, where null clears it.</param>
    /// <param name="watchGiven">Whether the step gives a sail watch.</param>
    /// <param name="repicked">Whether the landing was repicked, or null to keep the stored value through a phase and clear it across a change.</param>
    public static Operation Continue(
        Operation operation,
        ImmutableArray<UnitId> units,
        ImmutableArray<UnitId> carriers,
        OperationPhase phase,
        int phaseTurn,
        HexCell? landing = null,
        HexCell? muster = null,
        SailWatch? sailWatch = null,
        bool watchGiven = false,
        bool? repicked = null)
    {
        ArgumentNullException.ThrowIfNull(operation);
        bool phaseChanged = phase != operation.Phase;
        SailWatch? watch = watchGiven ? sailWatch : phaseChanged ? null : operation.SailWatch;
        bool landingRepicked = repicked ?? (!phaseChanged && operation.LandingRepicked);
        return operation with
        {
            Units = units,
            Carriers = carriers,
            Phase = phase,
            PhaseTurn = phaseTurn,
            Landing = landing ?? operation.Landing,
            Muster = muster ?? operation.Muster,
            SailWatch = watch,
            LandingRepicked = landingRepicked,
        };
    }
}
