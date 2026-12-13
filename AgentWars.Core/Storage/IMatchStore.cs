using AgentWars.Core.State;

namespace AgentWars.Core.Storage;

/// <summary>Where a session puts the state of a match.</summary>
/// <remarks>
/// <para>Contract: <see cref="Store"/> never waits for the disk and never throws for a storage problem. The state is immutable, so the store needs no copy.</para>
/// <para>Contract: The caller gives every state in turn order, the opening first and the ended state last. A store may keep only the newest.</para>
/// <para>Contract: Implementations are safe to call from any thread.</para>
/// <para>When to use: A session gets one. A program passes <see cref="MatchDatabase"/>, and a test may keep the states in memory.</para>
/// <para>Expected outcome: The newest state is kept.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public interface IMatchStore
{
    /// <summary>Gives the store the state of a turn.</summary>
    /// <remarks>
    /// <para>Contract: Returns at once. A problem is logged by the store, and not thrown.</para>
    /// <para>When to use: With the opening state, and after each resolved turn.</para>
    /// <para>Expected outcome: The state is written soon after, unless a newer one replaces it first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state to keep.</param>
    void Store(MatchState state);
}
