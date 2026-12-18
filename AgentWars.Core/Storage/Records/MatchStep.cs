using System.Collections.Immutable;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Records;

/// <summary>A state and the events that led to it, written as one transaction.</summary>
/// <remarks>
/// <para>Purpose: Lets the file keep every turn and beat, where <see cref="IMatchStore.Store"/> keeps only the newest state.</para>
/// <para>When to use: By <see cref="IMatchStore.Append"/>, for a resolved turn, a beat or a battle's start.</para>
/// <para>Expected outcome: The state tables, the events and the frame (when asked) are all in the file, or none is.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state after the step.</param>
/// <param name="Records">The events, in order.</param>
/// <param name="WithFrame">Whether a frame of the state is written too.</param>
public sealed record MatchStep(MatchState State, ImmutableArray<MatchRecord> Records, bool WithFrame);
