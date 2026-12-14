namespace AgentWars.Core.Commanders;

/// <summary>A commander that a model leads.</summary>
/// <remarks>
/// <para>Purpose: A second seam beside <see cref="ICommander"/>, so scripted seats and their tests stay as they are.</para>
/// <para>When to use: Implemented by <see cref="ModelCommander"/>. The pool calls it with a deadline.</para>
/// <para>Expected outcome: A plan that holds the seat's changes, with orders or without.</para>
/// <para>Exceptions: An operation canceled exception when the token is canceled.</para>
/// </remarks>
public interface IModelCommander
{
    /// <summary>Plans one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Runs one consultation on the request's workspace.</para>
    /// <para>When to use: Once for each consulted seat and each turn.</para>
    /// <para>Expected outcome: The plan.</para>
    /// <para>Exceptions: An operation canceled exception when the token is canceled.</para>
    /// </remarks>
    /// <param name="request">The workspace and the decision.</param>
    /// <param name="cancellationToken">Cancels the consultation.</param>
    Task<ModelPlan> PlanAsync(ConsultRequest request, CancellationToken cancellationToken);
}
