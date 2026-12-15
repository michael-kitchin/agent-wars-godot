using System.Collections.Immutable;
using AgentWars.Core.Relations;

namespace AgentWars.Host.Protocol;

/// <summary>The agreements, stances and postures of the AI commanders, for a human client.</summary>
/// <remarks>
/// <para>Purpose: Tells every human client the whole record of what the AI commanders agreed, felt and did: each agreement with its terms, intent, reasons and decisions, each stance (without its written reason) and each posture, turn by turn. It is a message of its own, because no AI side may get another side's records, and no view holds them.</para>
/// <para>When to use: Sent by the host to every client that holds a seat or observes, after each settled commander and each turn, and as a whole history to a client that has not had one.</para>
/// <para>Expected outcome: At most 200 records of all kinds in one update, about 140 KB. A record replaces an earlier one with the same key, so the order of updates does not matter. The first part of a whole history has the restart flag. Nothing in it is a prompt, a reply or a memory.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsRestart">True on the first part of a whole history: the client empties its store first.</param>
public sealed record RelationsUpdate(bool IsRestart) : HostMessage
{
    /// <summary>The stances of the AI sides toward each other.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the stance chart.</para>
    /// <para>When to use: Merged into the client's store.</para>
    /// <para>Expected outcome: Entries keyed by seat, toward and turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<StanceEntry> Stances { get; init; } = [];

    /// <summary>The fixed facts of agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Names the agreements.</para>
    /// <para>When to use: Merged into the client's store.</para>
    /// <para>Expected outcome: Entries keyed by id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AgreementEntry> Agreements { get; init; } = [];

    /// <summary>The states of agreements, with terms, intent and reasons.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the agreement strip.</para>
    /// <para>When to use: Merged into the client's store.</para>
    /// <para>Expected outcome: Versions keyed by id and turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AgreementVersion> Versions { get; init; } = [];

    /// <summary>The decisions to keep or break an agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the agreement strip.</para>
    /// <para>When to use: Merged into the client's store.</para>
    /// <para>Expected outcome: Verdicts keyed by id and turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AgreementVerdict> Verdicts { get; init; } = [];

    /// <summary>The attacks on a counterpart under an active agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Marks breaches on the strip.</para>
    /// <para>When to use: Merged into the client's store.</para>
    /// <para>Expected outcome: Attacks keyed by id and turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AgreementAttack> Attacks { get; init; } = [];

    /// <summary>The postures of the AI sides.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the posture strip.</para>
    /// <para>When to use: Merged into the client's store.</para>
    /// <para>Expected outcome: Entries keyed by seat and turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PostureEntry> Postures { get; init; } = [];

    /// <summary>Reads the six lists as one history.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a client merge the update into its store.</para>
    /// <para>When to use: When a client reads the update.</para>
    /// <para>Expected outcome: A history that holds the same records.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The records.</returns>
    public RelationsHistory Records() => new() { Stances = Stances, Agreements = Agreements, Versions = Versions, Verdicts = Verdicts, Attacks = Attacks, Postures = Postures };
}
