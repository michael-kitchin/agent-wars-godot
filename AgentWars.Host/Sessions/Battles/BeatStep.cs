using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>What resolving one beat of the active battle gave.</summary>
/// <remarks>
/// <para>Purpose: Tells the caller whether the beat was refused, what it did and whether the battle ended with it, so that it can send the playback and the end.</para>
/// <para>When to use: Returned by <see cref="BattleRunner.ResolveBeat"/>.</para>
/// <para>Expected outcome: Either a refusal and no result, or a result and, when the battle ended, how it ended.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Refusal">Why the beat was refused, or null.</param>
/// <param name="Result">The beat, or null when it was refused.</param>
/// <param name="End">What the end of the battle gave, or null when the battle goes on.</param>
/// <param name="Playback">What the beat did, for the consult policy and the loss notes, or null when it was refused or none was played.</param>
internal sealed record BeatStep(string? Refusal, BeatResult? Result, BattleEnd? End, BeatPlayback? Playback = null)
{
    /// <summary>Tells whether the battle ended with this beat.</summary>
    /// <remarks>
    /// <para>Purpose: A shorter way to ask for the end.</para>
    /// <para>When to use: After a beat that was not refused.</para>
    /// <para>Expected outcome: True when <see cref="End"/> is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Ended => End is not null;
}
