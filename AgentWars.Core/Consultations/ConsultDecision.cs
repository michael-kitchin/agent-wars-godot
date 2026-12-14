using System.Collections.Immutable;
using AgentWars.Core.State;

namespace AgentWars.Core.Consultations;

/// <summary>What the events of a turn say about consulting a commander.</summary>
/// <remarks>
/// <para>Purpose: Carries the changed state and the reasons, so a consultation can list them.</para>
/// <para>When to use: Returned by <see cref="ConsultEvents.Evaluate"/>.</para>
/// <para>Expected outcome: A value that never changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state after the evaluation. It consumed the new contacts and added the units that fought, even when no consultation follows.</param>
/// <param name="Overrides">The mandatory reasons that fired, in the reference's order.</param>
/// <param name="Subscriptions">The subscriptions that fired, in the order they were made.</param>
/// <param name="Consult">Whether the commander is consulted.</param>
/// <param name="PolicyOnly">Whether only the policy asked, with no override and no subscription.</param>
public sealed record ConsultDecision(MatchState State, ImmutableArray<ConsultOverride> Overrides, ImmutableArray<FiredSubscription> Subscriptions, bool Consult, bool PolicyOnly);
