using System.Collections.Immutable;
using AgentWars.Core.Losses;

namespace AgentWars.Core.Consultations;

/// <summary>What a turn or a beat left behind for the subscriptions to read.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>ResolutionContext</c>. A turn names strategic unit IDs and a battle names sub-unit IDs, so the IDs are kept as the text a model writes.</para>
/// <para>When to use: By <see cref="ConsultEvents"/> and by <see cref="BattleConsults"/>.</para>
/// <para>Expected outcome: A value that never changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Combatants">The seat's units that fought.</param>
/// <param name="Removed">Every unit removed.</param>
/// <param name="RemovedOwn">The seat's units that were removed.</param>
/// <param name="Destroyed">The infrastructure destroyed.</param>
internal sealed record SubscriptionFacts(ImmutableArray<string> Combatants, ImmutableArray<string> Removed, ImmutableArray<string> RemovedOwn, ImmutableArray<InfrastructureEvent> Destroyed);
