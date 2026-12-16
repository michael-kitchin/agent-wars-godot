using System.Collections.Immutable;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Beats;

/// <summary>What one beat of a battle produced.</summary>
/// <remarks>
/// <para>Purpose: Holds the state and battle after the beat with each phase's own result, so playback, reports and the loss notes can be built from them.</para>
/// <para>When to use: Returned by <see cref="BattleBeat.Resolve"/>.</para>
/// <para>Expected outcome: Every phase result is set, and the draws are the ones the beat made.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record BeatResult
{
    /// <summary>The match after the beat.</summary>
    /// <remarks>
    /// <para>Purpose: The roster after the deletions of every phase.</para>
    /// <para>When to use: To carry the match on.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MatchState State { get; init; }

    /// <summary>The battle after the beat, with the beat number advanced.</summary>
    /// <remarks>
    /// <para>Purpose: The battle that the next beat starts from.</para>
    /// <para>When to use: To carry the battle on.</para>
    /// <para>Expected outcome: The survivors of the melee and the fortification owners read again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Battle Battle { get; init; }

    /// <summary>The battle after the melee, before the beat number advanced.</summary>
    /// <remarks>
    /// <para>Purpose: What the reference's melee pack holds, which the tests compare.</para>
    /// <para>When to use: By tests and reports.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Battle AfterMelee { get; init; }

    /// <summary>The battle after the marches, before the ferries.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>battleAfterMovementBeforeFerry</c>, which playback reads to see who moved.</para>
    /// <para>When to use: By playback.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Battle AfterMovement { get; init; }

    /// <summary>The air and ranged phase.</summary>
    /// <remarks>
    /// <para>Purpose: Its kills, dice, shot lines and infrastructure events.</para>
    /// <para>When to use: By playback and reports.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required AirRangedResult Fire { get; init; }

    /// <summary>The melee phase.</summary>
    /// <remarks>
    /// <para>Purpose: Its kills, dice and cells.</para>
    /// <para>When to use: By playback and reports.</para>
    /// <para>Expected outcome: Never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MeleeResult Melee { get; init; }

    /// <summary>The sub-units that the ferry phases removed.</summary>
    /// <remarks>
    /// <para>Purpose: Based air that was lost on landing.</para>
    /// <para>When to use: By the loss note.</para>
    /// <para>Expected outcome: Empty when no ferry lost a unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SubUnit> FerryRemoved { get; init; } = [];
}
