using AgentWars.Core.Consultations;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;

namespace AgentWars.Core.Commanders;

/// <summary>The commander that a real or scripted model leads.</summary>
/// <remarks>
/// <para>Purpose: Runs a <see cref="Consultation"/> for one seat with its model, and turns the result into a plan. A finished consultation gives its orders. One that ran out of rounds or time gives an empty set of orders, as the reference counts it a success. A failed or canceled one gives none.</para>
/// <para>When to use: One for each model-led seat.</para>
/// <para>Expected outcome: The seat's part of the workspace is in the plan, whatever happened.</para>
/// <para>Exceptions: None for a failed call. A canceled token throws an operation canceled exception.</para>
/// </remarks>
/// <param name="calls">The model service.</param>
/// <param name="model">The seat's key, model and choices.</param>
/// <param name="settings">Which tool groups are on.</param>
/// <param name="time">The clock of the consultation's budget.</param>
public sealed class ModelCommander(IModelCalls calls, SeatModel model, ConsultSettings settings, TimeProvider? time = null) : IModelCommander
{
    /// <summary>The tool groups this commander's consultations use.</summary>
    /// <remarks>
    /// <para>Purpose: The host needs them to prepare a workspace the same way the consultation reads it.</para>
    /// <para>When to use: Read before a workspace is made.</para>
    /// <para>Expected outcome: The settings given at construction.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsultSettings Settings => settings;

    /// <summary>Plans one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Runs one consultation on the request's workspace.</para>
    /// <para>When to use: Once for each consulted seat and each turn.</para>
    /// <para>Expected outcome: The plan.</para>
    /// <para>Exceptions: An operation canceled exception when the token is canceled.</para>
    /// </remarks>
    /// <param name="request">The workspace and the decision.</param>
    /// <param name="cancellationToken">Cancels the consultation.</param>
    public async Task<ModelPlan> PlanAsync(ConsultRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        GameLog.Debug("Planning for {0}", request.Workspace.Seat);
        ConsultResult result = await new Consultation(calls, time).RunAsync(request.Workspace, model, settings, cancellationToken).ConfigureAwait(false);
        if (result.Kind == ConsultOutcomeKind.Cancelled)
        {
            cancellationToken.ThrowIfCancellationRequested();
        }

        OrderSet? orders = result.Kind switch
        {
            ConsultOutcomeKind.Finished => result.Outcome?.Orders,
            ConsultOutcomeKind.BudgetExceeded => OrderSet.Empty,
            _ => null,
        };
        request.Workspace.Close();
        return new ModelPlan(orders, SeatPlanning.Take(request.Workspace));
    }
}
