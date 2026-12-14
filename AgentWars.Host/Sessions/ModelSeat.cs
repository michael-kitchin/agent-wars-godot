using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;

namespace AgentWars.Host.Sessions;

/// <summary>A seat that a model leads.</summary>
/// <remarks>
/// <para>Purpose: Pairs the seat's commander with the rule that says when it is consulted.</para>
/// <para>When to use: Pass one for each model-led seat to the session. Seats without one stay scripted.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Commander">The seat's commander.</param>
/// <param name="Mode">Whether events or every turn call for a consultation.</param>
internal sealed record ModelSeat(ModelCommander Commander, ConsultMode Mode);
